using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web_MS.Data;
using Web_MS.Models;
using System.Security.Claims;

namespace Web_MS.Controllers
{
    [Authorize(Roles = "Administrateur")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;
        private readonly UserManager<User> _userManager;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AdminController(
            ApplicationDbContext context, 
            ILogger<AdminController> logger, 
            UserManager<User> userManager,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _logger = logger;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
        }

        #region Audit Logging Helpers

        /// <summary>
        /// Enregistre une création d'entité dans l'audit
        /// </summary>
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

        /// <summary>
        /// Enregistre une modification d'entité dans l'audit
        /// </summary>
        private async Task LogAuditUpdateAsync(string entityType, int entityId, string userId, 
            string changedProperty, string? oldValue, string? newValue, string? description = null)
        {
            try
            {
                var auditLog = new AuditLog
                {
                    EntityType = entityType,
                    EntityId = entityId,
                    Action = "Update",
                    ChangedProperty = changedProperty,
                    OldValue = oldValue,
                    NewValue = newValue,
                    Timestamp = DateTime.UtcNow,
                    UserId = userId,
                    IpAddress = GetClientIpAddress(),
                    Description = description ?? $"Modification de {entityType} #{entityId}: {changedProperty}"
                };

                _context.AuditLogs.Add(auditLog);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erreur lors de l'enregistrement audit (Update)");
            }
        }

        /// <summary>
        /// Enregistre une suppression d'entité dans l'audit
        /// </summary>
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

        /// <summary>
        /// Obtient l'adresse IP du client
        /// </summary>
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

        // GESTION DES PROJETS
        public async Task<IActionResult> Projets()
        {
            _logger.LogInformation("Début de l'action Projets du AdminController");
            
            try
            {
                var projets = await _context.Projets.ToListAsync();
                _logger.LogInformation("Projets récupérés: {Count}", projets.Count);
                return View(projets);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans l'action Projets du AdminController");
                return View(new List<Projet>());
            }
        }

        public IActionResult CreateProjet()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProjet([Bind("Nom,Description")] Projet projet)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    projet.DateCreation = DateTime.Now;
                    _context.Add(projet);
                    await _context.SaveChangesAsync();

                    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                    await LogAuditCreateAsync("Projet", projet.Id, userId ?? string.Empty, $"Création du projet: {projet.Nom}");

                    return RedirectToAction(nameof(Projets));
                }
                return View(projet);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Une erreur est survenue lors de la création du projet.");
                return View(projet);
            }
        }

        public async Task<IActionResult> EditProjet(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var projet = await _context.Projets.FindAsync(id);
                if (projet == null)
                {
                    return NotFound();
                }
                return View(projet);
            }
            catch (Exception ex)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProjet(int id, [Bind("Id,Nom,Description,DateCreation")] Projet projet)
        {
            if (id != projet.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(projet);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Projets));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProjetExists(projet.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Une erreur est survenue lors de la mise à jour du projet.");
                    return View(projet);
                }
            }
            return View(projet);
        }

        private bool ProjetExists(int id)
        {
            return _context.Projets.Any(e => e.Id == id);
        }

        public async Task<IActionResult> DeleteProjet(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var projet = await _context.Projets
                    .Include(p => p.Anomalies)
                    .FirstOrDefaultAsync(m => m.Id == id);
                
                if (projet == null)
                {
                    return NotFound();
                }

                // Vérifier si le projet a des anomalies liées
                if (projet.Anomalies != null && projet.Anomalies.Any())
                {
                    ViewData["Warning"] = $"Ce projet contient {projet.Anomalies.Count} anomalie(s) qui seront également supprimées.";
                }

                return View(projet);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la page de suppression du projet");
                return NotFound();
            }
        }

        [HttpPost, ActionName("DeleteProjet")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProjetConfirmed(int id)
        {
            try
            {
                var projet = await _context.Projets
                    .Include(p => p.Anomalies)
                    .FirstOrDefaultAsync(p => p.Id == id);
                
                if (projet == null)
                {
                    TempData["ErrorMessage"] = "Le projet à supprimer n'a pas été trouvé.";
                    return RedirectToAction(nameof(Projets));
                }

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // Supprimer les anomalies liées au projet
                if (projet.Anomalies != null && projet.Anomalies.Any())
                {
                    _context.Anomalies.RemoveRange(projet.Anomalies);
                    _logger.LogInformation("Suppression de {Count} anomalie(s) liée(s) au projet {ProjectId}", 
                        projet.Anomalies.Count, id);
                }

                // Supprimer le projet
                _context.Projets.Remove(projet);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Projet {ProjectId} supprimé avec succès", id);
                
                // Audit
                await LogAuditDeleteAsync("Projet", projet.Id, userId ?? string.Empty, 
                    $"Suppression du projet: {projet.Nom}");

                TempData["SuccessMessage"] = $"Le projet \"{projet.Nom}\" a été supprimé avec succès.";
                return RedirectToAction(nameof(Projets));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du projet {ProjectId}", id);
                TempData["ErrorMessage"] = "Une erreur est survenue lors de la suppression du projet.";
                return RedirectToAction(nameof(Projets));
            }
        }

        // GESTION DES UTILISATEURS
        public async Task<IActionResult> Users()
        {
            var users = await _context.Users.OfType<User>().ToListAsync();
            return View(users);
        }

        public async Task<IActionResult> EditUser(string? id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var user = await _context.Users.OfType<User>().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null)
            {
                return NotFound();
            }
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(string id, [Bind("Id,Nom,Role")] User user)
        {
            // Validation de l'Id
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            if (id != user.Id)
            {
                ModelState.AddModelError(string.Empty, "L'identifiant de l'utilisateur ne correspond pas.");
                return View(user);
            }

            // Récupérer l'utilisateur existant pour préserver les propriétés non modifiées
            var existingUser = await _context.Users.OfType<User>().FirstOrDefaultAsync(u => u.Id == id);
            if (existingUser == null)
            {
                return NotFound();
            }

            // Valider manuellement les champs éditables
            if (string.IsNullOrWhiteSpace(user.Nom))
            {
                ModelState.AddModelError("Nom", "Le nom est requis.");
            }

            if (user.Role < 1 || user.Role > 4)
            {
                ModelState.AddModelError("Role", "Veuillez sélectionner un rôle valide.");
            }

            if (!ModelState.IsValid)
            {
                // Recharger la vue avec les erreurs
                return View(user);
            }

            try
            {
                // Mettre à jour uniquement les propriétés éditables
                existingUser.Nom = user.Nom;
                existingUser.Role = user.Role;

                _context.Update(existingUser);
                await _context.SaveChangesAsync();
                
                return RedirectToAction(nameof(Users));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Une erreur est survenue: {ex.Message}");
                return View(user);
            }
        }

        // GET: DeleteUser
        public async Task<IActionResult> DeleteUser(string? id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            try
            {
                var user = await _context.Users.OfType<User>()
                    .Include(u => u.AnomaliesCreees)
                    .Include(u => u.AnomaliesAssignees)
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (user == null)
                {
                    return NotFound();
                }

                // Récupérer l'ID de l'utilisateur connecté
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // Vérifier les règles de suppression
                var (canDelete, reason) = await ValidateUserDeletionAsync(user, currentUserId);

                if (!canDelete)
                {
                    ViewData["CanDelete"] = false;
                    ViewData["DeletionReason"] = reason;
                }
                else
                {
                    ViewData["CanDelete"] = true;
                }

                // Ajouter des informations sur les anomalies
                ViewData["CreatedAnomaliesCount"] = user.AnomaliesCreees?.Count ?? 0;
                ViewData["AssignedAnomaliesCount"] = user.AnomaliesAssignees?.Count ?? 0;

                return View(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la page de suppression d'utilisateur {UserId}", id);
                return NotFound();
            }
        }

        // POST: DeleteUser
        [HttpPost, ActionName("DeleteUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUserConfirmed(string id)
        {
            try
            {
                var userToDelete = await _context.Users.OfType<User>()
                    .Include(u => u.AnomaliesCreees)
                    .Include(u => u.AnomaliesAssignees)
                    .FirstOrDefaultAsync(u => u.Id == id);

                if (userToDelete == null)
                {
                    TempData["ErrorMessage"] = "L'utilisateur à supprimer n'a pas été trouvé.";
                    return RedirectToAction(nameof(Users));
                }

                // Récupérer l'ID de l'utilisateur connecté
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                // Valider les règles de suppression
                var (canDelete, reason) = await ValidateUserDeletionAsync(userToDelete, currentUserId);

                if (!canDelete)
                {
                    _logger.LogWarning("Tentative de suppression d'utilisateur {UserId} refusée: {Reason}", id, reason);
                    TempData["ErrorMessage"] = reason;
                    return RedirectToAction(nameof(Users));
                }

                // Supprimer l'utilisateur
                var result = await _userManager.DeleteAsync(userToDelete);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Utilisateur {UserId} ({UserName}) supprimé avec succès par {AdminId}", 
                        id, userToDelete.Email, currentUserId);
                    
                    // Audit
                    await LogAuditDeleteAsync("User", 0, currentUserId ?? string.Empty, 
                        $"Suppression de l'utilisateur: {userToDelete.Nom} ({userToDelete.Email})");
                    
                    TempData["SuccessMessage"] = $"L'utilisateur \"{userToDelete.Nom}\" ({userToDelete.Email}) a été supprimé avec succès.";
                    return RedirectToAction(nameof(Users));
                }
                else
                {
                    _logger.LogError("Erreur lors de la suppression de l'utilisateur {UserId}: {Errors}", 
                        id, string.Join(", ", result.Errors.Select(e => e.Description)));
                    
                    TempData["ErrorMessage"] = "Une erreur est survenue lors de la suppression de l'utilisateur: " + 
                        string.Join(", ", result.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Users));
                }
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Erreur DbUpdateException lors de la suppression d'utilisateur {UserId}", id);
                
                string message = "Une erreur de base de données est survenue lors de la suppression.";
                if (dbEx.InnerException?.Message.Contains("foreign key") == true || 
                    dbEx.InnerException?.Message.Contains("FOREIGN KEY") == true)
                {
                    message = "Impossible de supprimer cet utilisateur : il est encore lié à des anomalies.";
                }
                
                TempData["ErrorMessage"] = message;
                return RedirectToAction(nameof(Users));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue lors de la suppression d'utilisateur {UserId}", id);
                TempData["ErrorMessage"] = "Une erreur inattendue est survenue lors de la suppression.";
                return RedirectToAction(nameof(Users));
            }
        }

        /// <summary>
        /// Valide les règles métier pour la suppression d'un utilisateur.
        /// </summary>
        private async Task<(bool CanDelete, string Reason)> ValidateUserDeletionAsync(User userToDelete, string? currentUserId)
        {
            // Règle 1: Vérifier que l'utilisateur actuel est l'admin
            var currentUser = await _context.Users.OfType<User>()
                .FirstOrDefaultAsync(u => u.Id == currentUserId);
            
            if (currentUser == null || currentUser.Role != 1)
            {
                return (false, "Seul un administrateur peut supprimer un utilisateur.");
            }

            // Règle 2: Un administrateur ne peut pas se supprimer lui-même
            if (currentUserId == userToDelete.Id)
            {
                return (false, "Vous ne pouvez pas vous supprimer vous-même.");
            }

            // Règle 3: Un administrateur ne peut pas supprimer un autre administrateur
            if (userToDelete.Role == 1)
            {
                return (false, "Impossible de supprimer un administrateur. Changez d'abord son rôle.");
            }

            // Règle 4: Vérifier que l'utilisateur n'a pas créé d'anomalies
            var createdAnomaliesCount = await _context.Anomalies
                .Where(a => a.CreePar == userToDelete.Id)
                .CountAsync();

            if (createdAnomaliesCount > 0)
            {
                return (false, $"Cet utilisateur a créé {createdAnomaliesCount} anomalie(s). " +
                    "Impossible de le supprimer. Réaffectez ou supprimez d'abord les anomalies créées.");
            }

            // Règle 5: Vérifier que l'utilisateur n'est assigné à aucune anomalie
            var assignedAnomaliesCount = await _context.Anomalies
                .Where(a => a.AssigneA == userToDelete.Id)
                .CountAsync();

            if (assignedAnomaliesCount > 0)
            {
                return (false, $"Cet utilisateur est assigné à {assignedAnomaliesCount} anomalie(s). " +
                    "Réaffectez les anomalies à un autre utilisateur avant de supprimer ce compte.");
            }

            // Tous les contrôles sont passés
            return (true, "");
        }

        // GESTION DES PRIORITES
        public async Task<IActionResult> Priorites()
        {
            return View(await _context.Priorites.ToListAsync());
        }

        public IActionResult CreatePriorite()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePriorite([Bind("Libelle")] Priorite priorite)
        {
            if (ModelState.IsValid)
            {
                _context.Add(priorite);
                await _context.SaveChangesAsync();

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await LogAuditCreateAsync("Priorite", priorite.Id, userId ?? string.Empty, $"Création de la priorité: {priorite.Libelle}");

                return RedirectToAction(nameof(Priorites));
            }
            return View(priorite);
        }

        public async Task<IActionResult> EditPriorite(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var priorite = await _context.Priorites.FindAsync(id);
            if (priorite == null)
            {
                return NotFound();
            }
            return View(priorite);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPriorite(int id, [Bind("Id,Libelle")] Priorite priorite)
        {
            if (id != priorite.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(priorite);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Priorites));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PrioriteExists(priorite.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Priorites));
            }
            return View(priorite);
        }

        private bool PrioriteExists(int id)
        {
            return _context.Priorites.Any(e => e.Id == id);
        }

        public async Task<IActionResult> DeletePriorite(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var priorite = await _context.Priorites
                    .Include(p => p.Anomalies)
                    .FirstOrDefaultAsync(m => m.Id == id);
                
                if (priorite == null)
                {
                    return NotFound();
                }

                // Vérifier si la priorité est utilisée par des anomalies
                if (priorite.Anomalies != null && priorite.Anomalies.Any())
                {
                    ViewData["WarningMessage"] = $"Cette priorité est utilisée par {priorite.Anomalies.Count} anomalie(s). La suppression est impossible.";
                    ViewData["CanDelete"] = false;
                }
                else
                {
                    ViewData["CanDelete"] = true;
                }

                return View(priorite);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la page de suppression de la priorité");
                return NotFound();
            }
        }

        [HttpPost, ActionName("DeletePriorite")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePrioriteConfirmed(int id)
        {
            try
            {
                var priorite = await _context.Priorites
                    .Include(p => p.Anomalies)
                    .FirstOrDefaultAsync(p => p.Id == id);
                
                if (priorite == null)
                {
                    TempData["ErrorMessage"] = "La priorité à supprimer n'a pas été trouvée.";
                    return RedirectToAction(nameof(Priorites));
                }

                // Vérifier si la priorité est utilisée
                if (priorite.Anomalies != null && priorite.Anomalies.Any())
                {
                    _logger.LogWarning("Tentative de suppression de la priorité {PrioriteId} utilisée par {Count} anomalie(s)", id, priorite.Anomalies.Count);
                    TempData["ErrorMessage"] = $"Impossible de supprimer cette priorité : {priorite.Anomalies.Count} anomalie(s) l'utilisent.";
                    return RedirectToAction(nameof(Priorites));
                }

                // Supprimer la priorité
                _context.Priorites.Remove(priorite);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Priorité {PrioriteId} supprimée avec succès", id);

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                await LogAuditDeleteAsync("Priorite", priorite.Id, userId ?? string.Empty, 
                    $"Suppression de la priorité: {priorite.Libelle}");

                TempData["SuccessMessage"] = $"La priorité \"{priorite.Libelle}\" a été supprimée avec succès.";
                return RedirectToAction(nameof(Priorites));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression de la priorité {PrioriteId}", id);
                TempData["ErrorMessage"] = "Une erreur est survenue lors de la suppression de la priorité.";
                return RedirectToAction(nameof(Priorites));
            }
        }

        // GESTION DES TYPES D'ANOMALIES
        public async Task<IActionResult> TypesAnomalies()
        {
            return View(await _context.TypesAnomalie.ToListAsync());
        }

        public IActionResult CreateTypeAnomalie()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTypeAnomalie([Bind("Libelle")] TypeAnomalie type)
        {
            if (ModelState.IsValid)
            {
                _context.Add(type);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(TypesAnomalies));
            }
            return View(type);
        }

        public async Task<IActionResult> EditTypeAnomalie(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var type = await _context.TypesAnomalie.FindAsync(id);
            if (type == null)
            {
                return NotFound();
            }
            return View(type);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTypeAnomalie(int id, [Bind("Id,Libelle")] TypeAnomalie type)
        {
            if (id != type.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(type);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(TypesAnomalies));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TypeExists(type.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(TypesAnomalies));
            }
            return View(type);
        }

        // GET: DeleteTypeAnomalie
        public async Task<IActionResult> DeleteTypeAnomalie(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var type = await _context.TypesAnomalie
                    .Include(t => t.Anomalies)
                    .FirstOrDefaultAsync(m => m.Id == id);
                
                if (type == null)
                {
                    return NotFound();
                }

                // Vérifier si le type est utilisé par des anomalies
                if (type.Anomalies != null && type.Anomalies.Any())
                {
                    ViewData["WarningMessage"] = $"Ce type d'anomalie est utilisé par {type.Anomalies.Count} anomalie(s). La suppression est impossible.";
                    ViewData["CanDelete"] = false;
                }
                else
                {
                    ViewData["CanDelete"] = true;
                }

                return View(type);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement de la page de suppression du type d'anomalie");
                return NotFound();
            }
        }

        // POST: DeleteTypeAnomalie
        [HttpPost, ActionName("DeleteTypeAnomalie")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTypeAnomalieConfirmed(int id)
        {
            try
            {
                var type = await _context.TypesAnomalie
                    .Include(t => t.Anomalies)
                    .FirstOrDefaultAsync(t => t.Id == id);
                
                if (type == null)
                {
                    TempData["ErrorMessage"] = "Le type d'anomalie à supprimer n'a pas été trouvée.";
                    return RedirectToAction(nameof(TypesAnomalies));
                }

                // Vérifier si le type est utilisé
                if (type.Anomalies != null && type.Anomalies.Any())
                {
                    _logger.LogWarning("Tentative de suppression du type {TypeId} utilisé par {Count} anomalie(s)", id, type.Anomalies.Count);
                    TempData["ErrorMessage"] = $"Impossible de supprimer ce type : {type.Anomalies.Count} anomalie(s) l'utilisent.";
                    return RedirectToAction(nameof(TypesAnomalies));
                }

                // Supprimer le type
                _context.TypesAnomalie.Remove(type);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Type d'anomalie {TypeId} supprimé avec succès", id);
                TempData["SuccessMessage"] = $"Le type \"{type.Libelle}\" a été supprimé avec succès.";
                return RedirectToAction(nameof(TypesAnomalies));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du type d'anomalie {TypeId}", id);
                TempData["ErrorMessage"] = "Une erreur est survenue lors de la suppression du type.";
                return RedirectToAction(nameof(TypesAnomalies));
            }
        }

        private bool UserExists(string id)
        {
            return _context.Users.Any(e => e.Id == id);
        }

        private bool TypeExists(int id)
        {
            return _context.TypesAnomalie.Any(e => e.Id == id);
        }
    }
}
