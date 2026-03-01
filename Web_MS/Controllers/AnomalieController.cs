using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    public class AnomalieController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AnomalieController> _logger;
        private readonly UserManager<User> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Dictionnaire des transitions autorisées pour le workflow
        private static readonly Dictionary<int, List<int>> AllowedTransitions = new()
        {
            { 1, new List<int> { 2, 6 } },          // Nouvelle → En cours ou Rejetée
            { 2, new List<int> { 3, 4, 5 } },      // En cours → Attente, Résolue, Fermée
            { 3, new List<int> { 2, 4 } },         // En attente → En cours ou Résolue
            { 4, new List<int> { 5 } },            // Résolue → Fermée
            { 5, new List<int> { } },              // Fermée → (Terminal)
            { 6, new List<int> { 2 } }             // Rejetée → En cours
        };

        public AnomalieController(
            ApplicationDbContext context, 
            ILogger<AnomalieController> logger,
            UserManager<User> userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }

        #region Audit Logging Helpers

        private async Task LogAuditCreateAsync(string entityType, int entityId, string userId, string? description = null)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    EntityType = entityType,
                    EntityId = entityId,
                    Action = "Create",
                    Timestamp = DateTime.UtcNow,
                    UserId = userId,
                    IpAddress = GetClientIpAddress(),
                    Description = description ?? $"Création de {entityType} #{entityId}"
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de l'enregistrement audit (Create)");
            }
        }

        private async Task LogAuditDeleteAsync(string entityType, int entityId, string userId, string? description = null)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    EntityType = entityType,
                    EntityId = entityId,
                    Action = "Delete",
                    Timestamp = DateTime.UtcNow,
                    UserId = userId,
                    IpAddress = GetClientIpAddress(),
                    Description = description ?? $"Suppression de {entityType} #{entityId}"
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de l'enregistrement audit (Delete)");
            }
        }

        private async Task LogStatusChangeAsync(int anomalieId, int oldStatusId, int newStatusId, 
            string userId, string? description = null)
        {
            try
            {
                var oldStatut = await _context.Statuts.FindAsync(oldStatusId);
                var newStatut = await _context.Statuts.FindAsync(newStatusId);

                var oldStatus = oldStatut?.Libelle ?? "Inconnu";
                var newStatus = newStatut?.Libelle ?? "Inconnu";

                var auditLog = new AuditLog
                {
                    EntityType = "Anomalie",
                    EntityId = anomalieId,
                    Action = "StatusChange",
                    ChangedProperty = "Statut",
                    OldValue = oldStatus,
                    NewValue = newStatus,
                    Timestamp = DateTime.UtcNow,
                    UserId = userId,
                    IpAddress = GetClientIpAddress(),
                    Description = description ?? $"Changement de statut: {oldStatus} → {newStatus}"
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de l'enregistrement du changement de statut");
            }
        }

        private string? GetClientIpAddress()
        {
            try
            {
                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext?.Connection?.RemoteIpAddress != null)
                {
                    return httpContext.Connection.RemoteIpAddress.ToString();
                }
            }
            catch
            {
                // Ignorer les erreurs
            }
            return null;
        }

        #endregion

        #region Workflow Management Helpers

        private bool IsTransitionAllowed(int currentStatusId, int newStatusId)
        {
            if (!AllowedTransitions.ContainsKey(currentStatusId))
                return false;

            return AllowedTransitions[currentStatusId].Contains(newStatusId);
        }

        private List<Statut> GetAllowedStatuses(int currentStatusId)
        {
            if (!AllowedTransitions.ContainsKey(currentStatusId))
                return new List<Statut>();

            var allowedStatusIds = AllowedTransitions[currentStatusId];
            return _context.Statuts
                .Where(s => allowedStatusIds.Contains(s.Id))
                .ToList();
        }

        #endregion

        // GET: Anomalie
        public async Task<IActionResult> Index(string? search, int? status, int page = 1, int pageSize = 20)
        {
            _logger.LogInformation("Début de l'action Index du AnomalieController");
            _logger.LogInformation("Paramètres: search={Search}, status={Status}, page={Page}", search, status, page);
            
            try
            {
                var query = _context.Anomalies
                    .Include(a => a.Projet)
                    .Include(a => a.Priorite)
                    .Include(a => a.Type)
                    .Include(a => a.Statut)
                    .Include(a => a.UserCreateur)
                    .Include(a => a.UserAssigne)
                    .AsNoTracking();

                // Filtrer par recherche (titre ou description)
                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim().ToLower();
                    query = query.Where(a => 
                        a.Titre.ToLower().Contains(search) || 
                        a.Description.ToLower().Contains(search));
                    _logger.LogInformation("Filtre recherche appliqué: {Search}", search);
                }

                // Filtrer par statut
                if (status.HasValue && status.Value > 0)
                {
                    query = query.Where(a => a.StatutId == status.Value);
                    _logger.LogInformation("Filtre statut appliqué: {Status}", status);
                }

                // Pagination
                var totalCount = await query.CountAsync();
                var anomalies = await query
                    .OrderByDescending(a => a.DateCreation)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                _logger.LogInformation("Anomalies récupérées: {Count} sur {Total}", anomalies.Count, totalCount);
                
                // Passer les paramètres de filtrage à la vue
                ViewData["CurrentPage"] = page;
                ViewData["TotalPages"] = (int)Math.Ceiling((double)totalCount / pageSize);
                ViewData["PageSize"] = pageSize;
                ViewData["CurrentSearch"] = search ?? string.Empty;
                ViewData["CurrentStatus"] = status ?? 0;
                ViewData["TotalResults"] = totalCount;
                
                return View(anomalies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans l'action Index du AnomalieController");
                return View(new List<Anomalie>());
            }
        }

        // GET: Anomalie/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var anomalie = await _context.Anomalies
                .Include(a => a.Projet)
                .Include(a => a.Priorite)
                .Include(a => a.Type)
                .Include(a => a.Statut)
                .Include(a => a.UserCreateur)
                .Include(a => a.UserAssigne)
                .Include(a => a.Commentaires)
                    .ThenInclude(c => c.User)
                .Include(a => a.PiecesJointes)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (anomalie == null)
            {
                return NotFound();
            }

            return View(anomalie);
        }

        // GET: Anomalie/Create
        public async Task<IActionResult> Create()
        {
            ViewData["ProjetId"] = new SelectList(
                await _context.Projets.AsNoTracking().ToListAsync(), 
                "Id", "Nom");
            ViewData["PrioriteId"] = new SelectList(
                await _context.Priorites.AsNoTracking().ToListAsync(), 
                "Id", "Libelle");
            ViewData["TypeId"] = new SelectList(
                await _context.TypesAnomalie.AsNoTracking().ToListAsync(), 
                "Id", "Libelle");
            ViewData["StatutId"] = new SelectList(
                await _context.Statuts.Where(s => s.Id == 1).AsNoTracking().ToListAsync(), 
                "Id", "Libelle");
            ViewData["AssigneA"] = new SelectList(
                await _context.Users.OfType<User>().Where(u => u.Role == 3).AsNoTracking().ToListAsync(), 
                "Id", "Nom");
            return View();
        }

        // POST: Anomalie/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Titre,Description,ProjetId,PrioriteId,TypeId,AssigneA")] Anomalie anomalie)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            if (string.IsNullOrEmpty(userId))
            {
                TempData["ErrorMessage"] = "Utilisateur non identifié.";
                return RedirectToAction(nameof(Index));
            }

            anomalie.CreePar = userId;
            anomalie.StatutId = 1; // Nouvelle
            anomalie.DateCreation = DateTime.UtcNow;

            _logger.LogInformation("Tentative de création d'anomalie - Titre: {Titre}, ProjetId: {ProjetId}, PrioriteId: {PrioriteId}, TypeId: {TypeId}", 
                anomalie.Titre, anomalie.ProjetId, anomalie.PrioriteId, anomalie.TypeId);

            // 1️⃣ VALIDATION MODELE DE BASE
            if (!ModelState.IsValid)
            {
                _logger.LogWarning("Erreurs de validation du modèle");
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                foreach (var error in errors)
                {
                    _logger.LogWarning("Erreur: {Error}", error.ErrorMessage);
                }
                
                // Recharger les listes
                await ReloadCreateViewData(anomalie);
                return View(anomalie);
            }

            try
            {
                // 2️⃣ VALIDATION DES CLÉS ÉTRANGÈRES
                // Vérifier que le projet existe
                var projetExists = await _context.Projets.AnyAsync(p => p.Id == anomalie.ProjetId);
                if (!projetExists)
                {
                    _logger.LogWarning("Projet {ProjetId} inexistant", anomalie.ProjetId);
                    ModelState.AddModelError("ProjetId", "Le projet sélectionné n'existe pas.");
                    await ReloadCreateViewData(anomalie);
                    return View(anomalie);
                }

                // Vérifier que la priorité existe
                var prioriteExists = await _context.Priorites.AnyAsync(p => p.Id == anomalie.PrioriteId);
                if (!prioriteExists)
                {
                    _logger.LogWarning("Priorité {PrioriteId} inexistante", anomalie.PrioriteId);
                    ModelState.AddModelError("PrioriteId", "La priorité sélectionnée n'existe pas.");
                    await ReloadCreateViewData(anomalie);
                    return View(anomalie);
                }

                // Vérifier que le type existe
                var typeExists = await _context.TypesAnomalie.AnyAsync(t => t.Id == anomalie.TypeId);
                if (!typeExists)
                {
                    _logger.LogWarning("Type {TypeId} inexistant", anomalie.TypeId);
                    ModelState.AddModelError("TypeId", "Le type d'anomalie sélectionné n'existe pas.");
                    await ReloadCreateViewData(anomalie);
                    return View(anomalie);
                }

                // 3️⃣ VALIDATION DE L'ASSIGNATION
                if (string.IsNullOrWhiteSpace(anomalie.AssigneA))
                {
                    anomalie.AssigneA = null;
                }
                else if (!string.IsNullOrEmpty(anomalie.AssigneA))
                {
                    var technicien = await _context.Users.OfType<User>()
                        .FirstOrDefaultAsync(u => u.Id == anomalie.AssigneA && u.Role == 3);
                    
                    if (technicien == null)
                    {
                        _logger.LogWarning("Technicien {TechnicianId} inexistant ou pas un technicien", anomalie.AssigneA);
                        ModelState.AddModelError("AssigneA", "Le technicien sélectionné n'existe pas ou n'est pas un technicien.");
                        await ReloadCreateViewData(anomalie);
                        return View(anomalie);
                    }
                }

                // 4️⃣ VÉRIFIER QUE LE STATUT "NOUVELLE" EXISTE
                var statutNouvelle = await _context.Statuts.AnyAsync(s => s.Id == 1);
                if (!statutNouvelle)
                {
                    _logger.LogError("Statut 'Nouvelle' (ID=1) n'existe pas en base de données");
                    ModelState.AddModelError(string.Empty, "Erreur système: Le statut 'Nouvelle' n'existe pas.");
                    await ReloadCreateViewData(anomalie);
                    return View(anomalie);
                }

                // 5️⃣ VÉRIFIER QUE L'UTILISATEUR CRÉATEUR EXISTE
                var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
                if (!userExists)
                {
                    _logger.LogError("Utilisateur créateur {UserId} n'existe pas", userId);
                    ModelState.AddModelError(string.Empty, "Erreur système: Utilisateur créateur non trouvé.");
                    await ReloadCreateViewData(anomalie);
                    return View(anomalie);
                }

                // 6️⃣ SAUVEGARDE EN BASE DE DONNÉES
                _context.Add(anomalie);
                await _context.SaveChangesAsync();
                
                _logger.LogInformation("✅ Anomalie créée avec succès - ID: {Id}, Titre: {Titre}", anomalie.Id, anomalie.Titre);

                // 7️⃣ ENREGISTREMENT DANS L'AUDIT
                try
                {
                    await LogAuditCreateAsync(
                        "Anomalie", 
                        anomalie.Id, 
                        userId,
                        $"Création de l'anomalie: {anomalie.Titre}"
                    );
                }
                catch (Exception auditEx)
                {
                    _logger.LogWarning(auditEx, "Erreur lors de l'enregistrement audit, mais l'anomalie a été créée");
                }

                TempData["SuccessMessage"] = $"L'anomalie '{anomalie.Titre}' a été créée avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "❌ Erreur DbUpdateException lors de la sauvegarde de l'anomalie");
                
                // Analyser l'exception pour un message plus clair
                string message = "Une erreur est survenue lors de la sauvegarde de l'anomalie.";
                if (dbEx.InnerException?.Message.Contains("foreign key") == true)
                {
                    message = "Erreur: Un ou plusieurs identifiants (Projet, Priorité, Type, Technicien) sont invalides.";
                }
                else if (dbEx.InnerException?.Message.Contains("NOT NULL") == true)
                {
                    message = "Erreur: Un ou plusieurs champs obligatoires sont manquants.";
                }
                
                _logger.LogError("Message détaillé: {Message}", dbEx.InnerException?.Message);
                ModelState.AddModelError(string.Empty, message);
                
                await ReloadCreateViewData(anomalie);
                return View(anomalie);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur générale lors de la création de l'anomalie");
                ModelState.AddModelError(string.Empty, $"Erreur inattendue: {ex.Message}");
                
                await ReloadCreateViewData(anomalie);
                return View(anomalie);
            }
        }

        // HELPER: Recharger les données pour la vue Create
        private async Task ReloadCreateViewData(Anomalie anomalie)
        {
            ViewData["ProjetId"] = new SelectList(
                await _context.Projets.AsNoTracking().ToListAsync(), 
                "Id", "Nom", anomalie.ProjetId);
            ViewData["PrioriteId"] = new SelectList(
                await _context.Priorites.AsNoTracking().ToListAsync(), 
                "Id", "Libelle", anomalie.PrioriteId);
            ViewData["TypeId"] = new SelectList(
                await _context.TypesAnomalie.AsNoTracking().ToListAsync(), 
                "Id", "Libelle", anomalie.TypeId);
            ViewData["AssigneA"] = new SelectList(
                await _context.Users.OfType<User>().Where(u => u.Role == 3).AsNoTracking().ToListAsync(), 
                "Id", "Nom", anomalie.AssigneA);
        }

        // GET: Anomalie/Edit/5
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var anomalie = await _context.Anomalies
                .Include(a => a.UserAssigne)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);
            if (anomalie == null)
            {
                return NotFound();
            }

            ViewData["ProjetId"] = new SelectList(
                await _context.Projets.AsNoTracking().ToListAsync(), 
                "Id", "Nom", anomalie.ProjetId);
            ViewData["PrioriteId"] = new SelectList(
                await _context.Priorites.AsNoTracking().ToListAsync(), 
                "Id", "Libelle", anomalie.PrioriteId);
            ViewData["TypeId"] = new SelectList(
                await _context.TypesAnomalie.AsNoTracking().ToListAsync(), 
                "Id", "Libelle", anomalie.TypeId);
            ViewData["StatutId"] = new SelectList(
                await _context.Statuts.AsNoTracking().ToListAsync(), 
                "Id", "Libelle", anomalie.StatutId);
            ViewData["AssigneA"] = new SelectList(
                await _context.Users.OfType<User>().Where(u => u.Role == 3).AsNoTracking().ToListAsync(), 
                "Id", "Nom", anomalie.AssigneA);
            return View(anomalie);
        }

        // POST: Anomalie/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Titre,Description,ProjetId,PrioriteId,TypeId,StatutId,AssigneA,DateCreation")] Anomalie anomalie)
        {
            if (id != anomalie.Id)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            anomalie.CreePar = userId ?? string.Empty;

            // Récupérer l'anomalie existante pour comparer les changements
            var existingAnomalie = await _context.Anomalies.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            if (existingAnomalie == null)
            {
                return NotFound();
            }

            // Vérifier si la transition de statut est autorisée
            if (existingAnomalie.StatutId != anomalie.StatutId)
            {
                if (!IsTransitionAllowed(existingAnomalie.StatutId, anomalie.StatutId))
                {
                    var currentStatus = await _context.Statuts.FindAsync(existingAnomalie.StatutId);
                    var newStatus = await _context.Statuts.FindAsync(anomalie.StatutId);
                    ModelState.AddModelError(string.Empty, 
                        $"Transition non autorisée: {currentStatus?.Libelle} → {newStatus?.Libelle}");
                    
                    ViewData["ProjetId"] = new SelectList(_context.Projets, "Id", "Nom", anomalie.ProjetId);
                    ViewData["PrioriteId"] = new SelectList(_context.Priorites, "Id", "Libelle", anomalie.PrioriteId);
                    ViewData["TypeId"] = new SelectList(_context.TypesAnomalie, "Id", "Libelle", anomalie.TypeId);
                    ViewData["StatutId"] = new SelectList(_context.Statuts, "Id", "Libelle", existingAnomalie.StatutId);
                    ViewData["AssigneA"] = new SelectList(_context.Users.OfType<User>().Where(u => u.Role == 3), "Id", "Nom", anomalie.AssigneA);
                    return View(anomalie);
                }
            }

            // Si le statut passe à "Résolue", mettre la date de résolution
            if (anomalie.StatutId == 4)
            {
                anomalie.DateResolution = DateTime.Now;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Si AssigneA est une chaîne vide, la mettre à null
                    if (string.IsNullOrWhiteSpace(anomalie.AssigneA))
                    {
                        anomalie.AssigneA = null;
                    }
                    // Vérifier que l'utilisateur assigné existe et est un technicien
                    else if (!string.IsNullOrEmpty(anomalie.AssigneA))
                    {
                        var technicien = await _context.Users.OfType<User>()
                            .FirstOrDefaultAsync(u => u.Id == anomalie.AssigneA && u.Role == 3);
                        if (technicien == null)
                        {
                            ModelState.AddModelError("AssigneA", "Technicien sélectionné invalide");
                            throw new InvalidOperationException("L'utilisateur assigné doit être un technicien");
                        }
                    }

                    _logger.LogInformation("Modification d'anomalie ID: {Id}, Ancien AssigneA: sera remplacé, Nouveau AssigneA: {AssigneA}", anomalie.Id, anomalie.AssigneA ?? "null");

                    _context.Update(anomalie);
                    await _context.SaveChangesAsync();

                    // Enregistrer les changements dans l'audit
                    if (existingAnomalie.StatutId != anomalie.StatutId)
                    {
                        await LogStatusChangeAsync(
                            anomalie.Id,
                            existingAnomalie.StatutId,
                            anomalie.StatutId,
                            userId ?? string.Empty
                        );
                    }

                    if (existingAnomalie.AssigneA != anomalie.AssigneA)
                    {
                        await LogAuditCreateAsync(
                            "Anomalie",
                            anomalie.Id,
                            userId ?? string.Empty
                        );
                    }

                    if (existingAnomalie.PrioriteId != anomalie.PrioriteId)
                    {
                        await LogAuditCreateAsync(
                            "Anomalie",
                            anomalie.Id,
                            userId ?? string.Empty
                        );
                    }

                    if (existingAnomalie.Titre != anomalie.Titre || existingAnomalie.Description != anomalie.Description)
                    {
                        await LogAuditCreateAsync(
                            "Anomalie",
                            anomalie.Id,
                            userId ?? string.Empty
                        );
                    }

                    _logger.LogInformation("Anomalie modifiée avec succès. ID: {Id}", anomalie.Id);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AnomalieExists(anomalie.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["ProjetId"] = new SelectList(_context.Projets, "Id", "Nom", anomalie.ProjetId);
            ViewData["PrioriteId"] = new SelectList(_context.Priorites, "Id", "Libelle", anomalie.PrioriteId);
            ViewData["TypeId"] = new SelectList(_context.TypesAnomalie, "Id", "Libelle", anomalie.TypeId);
            ViewData["StatutId"] = new SelectList(_context.Statuts, "Id", "Libelle", anomalie.StatutId);
            ViewData["AssigneA"] = new SelectList(_context.Users.OfType<User>().Where(u => u.Role == 3), "Id", "Nom", anomalie.AssigneA);
            return View(anomalie);
        }

        // GET: Anomalie/Delete/5
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var anomalie = await _context.Anomalies
                .Include(a => a.Projet)
                .Include(a => a.Priorite)
                .Include(a => a.Type)
                .Include(a => a.Statut)
                .Include(a => a.UserCreateur)
                .Include(a => a.UserAssigne)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (anomalie == null)
            {
                return NotFound();
            }

            return View(anomalie);
        }

        // POST: Anomalie/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var anomalie = await _context.Anomalies.FindAsync(id);
            if (anomalie != null)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                _context.Anomalies.Remove(anomalie);
                await _context.SaveChangesAsync();

                // Enregistrer la suppression dans l'audit
                await LogAuditDeleteAsync(
                    "Anomalie",
                    anomalie.Id,
                    userId ?? string.Empty,
                    $"Suppression de l'anomalie: {anomalie.Titre}"
                );
            }

            return RedirectToAction(nameof(Index));
        }

        private bool AnomalieExists(int id)
        {
            return _context.Anomalies.Any(e => e.Id == id);
        }

        // POST: Anomalie/TakeCharge
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> TakeCharge(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var anomalie = await _context.Anomalies.FindAsync(id);
            if (anomalie == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            // Vérifier que l'utilisateur est un technicien (Role = 3)
            var user = await _userManager.FindByIdAsync(userId) as User;
            if (user == null || user.Role != 3)
            {
                TempData["ErrorMessage"] = "Seul un technicien peut prendre en charge une anomalie.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Mettre à jour l'assignation et le statut
            var oldStatusId = anomalie.StatutId;
            anomalie.AssigneA = userId;
            anomalie.StatutId = 2; // En cours
            
            try
            {
                _context.Update(anomalie);
                await _context.SaveChangesAsync();

                // Enregistrer le changement de statut dans l'audit
                await LogStatusChangeAsync(
                    anomalie.Id,
                    oldStatusId,
                    2, // En cours
                    userId ?? string.Empty,
                    "Technicien a pris en charge l'anomalie"
                );

                _logger.LogInformation("Anomalie {Id} assignée à {UserId}", id, userId);
                TempData["SuccessMessage"] = "Vous avez pris en charge cette anomalie.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la prise en charge de l'anomalie {Id}", id);
                TempData["ErrorMessage"] = "Erreur lors de la prise en charge.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
