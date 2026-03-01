using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    /// <summary>
    /// Contrôleur Dashboard - Affiche les statistiques de l'application
    /// ? Utilise uniquement StatutId pour les filtres et comparaisons
    /// ? Charge Statut avec Include()
    /// </summary>
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(ApplicationDbContext context, ILogger<DashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Dashboard
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("Chargement du Dashboard");

            try
            {
                // ? ÉTAPE 1: Récupérer TOUTES les anomalies avec Statut chargé
                var allAnomalies = await _context.Anomalies
                    .Include(a => a.Statut)      // ? CRUCIAL: Charger Statut
                    .Include(a => a.Priorite)
                    .Include(a => a.Projet)
                    .Include(a => a.Type)
                    .Include(a => a.UserAssigne)
                    .AsNoTracking()
                    .ToListAsync();

                // ? ÉTAPE 2: Statistiques globales (par StatutId)
                var stats = new
                {
                    TotalAnomalies = allAnomalies.Count,
                    Nouvelles = allAnomalies.Count(a => a.StatutId == 1),      // Nouvelle
                    EnCours = allAnomalies.Count(a => a.StatutId == 2),        // En cours
                    EnAttente = allAnomalies.Count(a => a.StatutId == 3),      // En attente
                    Resolues = allAnomalies.Count(a => a.StatutId == 4),       // Résolue
                    Fermees = allAnomalies.Count(a => a.StatutId == 5),        // Fermée
                    Rejetees = allAnomalies.Count(a => a.StatutId == 6),       // Rejetée
                };

                ViewBag.Stats = stats;

                // ? ÉTAPE 3: Statistiques par priorité
                var statsPriorite = allAnomalies
                    .GroupBy(a => a.PrioriteId)
                    .Select(g => new
                    {
                        PrioriteId = g.Key,
                        Libelle = g.FirstOrDefault()?.Priorite?.Libelle ?? "Inconnue",
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.PrioriteId)
                    .ToList();

                ViewBag.StatsPriorite = statsPriorite;

                // ? ÉTAPE 4: Statistiques par technicien
                var statsTechnicien = allAnomalies
                    .Where(a => a.AssigneA != null)
                    .GroupBy(a => a.AssigneA)
                    .Select(g => new
                    {
                        TechnicienId = g.Key,
                        TechnicienNom = g.FirstOrDefault()?.UserAssigne?.Nom ?? "Inconnu",
                        TotalAnomalies = g.Count(),
                        Realisees = g.Count(a => a.StatutId == 4 || a.StatutId == 5), // Résolue ou Fermée
                        EnCours = g.Count(a => a.StatutId == 2),
                        Nouvelles = g.Count(a => a.StatutId == 1),
                        TauxCompletion = g.Count() > 0 
                            ? Math.Round((double)(g.Count(a => a.StatutId == 4 || a.StatutId == 5)) / g.Count() * 100, 1)
                            : 0
                    })
                    .OrderByDescending(x => x.TauxCompletion)
                    .ToList();

                ViewBag.StatsTechnicien = statsTechnicien;

                // ? ÉTAPE 5: Temps moyen de résolution
                var anomaliesResolues = allAnomalies
                    .Where(a => a.DateResolution.HasValue && a.DateCreation != null)
                    .ToList();

                double tempsResolutionMoyen = 0;
                if (anomaliesResolues.Any())
                {
                    tempsResolutionMoyen = Math.Round(
                        anomaliesResolues.Average(a => (a.DateResolution.Value - a.DateCreation).TotalDays),
                        1
                    );
                }

                ViewBag.TempsResolutionMoyen = tempsResolutionMoyen;
                ViewBag.AnomaliesResoluesCount = anomaliesResolues.Count;

                // ? ÉTAPE 6: Anomalies récentes (non résolues)
                var anomaliesRecentes = allAnomalies
                    .Where(a => a.StatutId != 4 && a.StatutId != 5) // Exclure Résolue et Fermée
                    .OrderByDescending(a => a.DateCreation)
                    .Take(10)
                    .ToList();

                ViewBag.AnomaliesRecentes = anomaliesRecentes;

                // ? ÉTAPE 7: Taux de résolution global
                var totalAssignees = allAnomalies.Count(a => a.AssigneA != null);
                var totalResolues = allAnomalies.Count(a => a.StatutId == 4 && a.AssigneA != null);
                var tauxResolutionGlobal = totalAssignees > 0
                    ? Math.Round((double)totalResolues / totalAssignees * 100, 1)
                    : 0;

                ViewBag.TauxResolutionGlobal = tauxResolutionGlobal;
                ViewBag.TotalAssignees = totalAssignees;
                ViewBag.TotalResolues = totalResolues;

                _logger.LogInformation("Dashboard chargé avec succès");
                return View(allAnomalies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du chargement du Dashboard");
                return View(new List<Anomalie>());
            }
        }

        // GET: Dashboard/ByStatus
        [HttpGet]
        public async Task<IActionResult> ByStatus(int statusId)
        {
            _logger.LogInformation("Chargement du Dashboard par statut: {StatusId}", statusId);

            try
            {
                // ? Récupérer le statut
                var statut = await _context.Statuts
                    .FirstOrDefaultAsync(s => s.Id == statusId);

                if (statut == null)
                {
                    return NotFound($"Statut {statusId} non trouvé");
                }

                // ? Récupérer les anomalies avec ce statut (par StatutId)
                var anomalies = await _context.Anomalies
                    .Where(a => a.StatutId == statusId)  // ? Filtrer par StatutId
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .Include(a => a.Projet)
                    .Include(a => a.UserAssigne)
                    .AsNoTracking()
                    .OrderByDescending(a => a.DateCreation)
                    .ToListAsync();

                ViewBag.SelectedStatus = statut.Libelle;
                ViewBag.AnomaliesCount = anomalies.Count;

                return View("Index", anomalies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du filtrage par statut");
                return View(new List<Anomalie>());
            }
        }

        // GET: Dashboard/ByPriority
        [HttpGet]
        public async Task<IActionResult> ByPriority(int prioriteId)
        {
            _logger.LogInformation("Chargement du Dashboard par priorité: {PrioriteId}", prioriteId);

            try
            {
                // ? Récupérer les anomalies avec cette priorité
                var anomalies = await _context.Anomalies
                    .Where(a => a.PrioriteId == prioriteId)
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .Include(a => a.Projet)
                    .AsNoTracking()
                    .OrderByDescending(a => a.DateCreation)
                    .ToListAsync();

                var priorite = anomalies.FirstOrDefault()?.Priorite?.Libelle ?? "Inconnue";
                ViewBag.SelectedPriority = priorite;
                ViewBag.AnomaliesCount = anomalies.Count;

                return View("Index", anomalies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du filtrage par priorité");
                return View(new List<Anomalie>());
            }
        }

        // GET: Dashboard/ByTechnician
        [HttpGet]
        public async Task<IActionResult> ByTechnician(string technicianId)
        {
            _logger.LogInformation("Chargement du Dashboard par technicien: {TechnicianId}", technicianId);

            try
            {
                // ? Récupérer le technicien
                var technician = await _context.Users.OfType<User>()
                    .FirstOrDefaultAsync(u => u.Id == technicianId);

                if (technician == null)
                {
                    return NotFound($"Technicien {technicianId} non trouvé");
                }

                // ? Récupérer les anomalies assignées à ce technicien
                var anomalies = await _context.Anomalies
                    .Where(a => a.AssigneA == technicianId)
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .Include(a => a.Projet)
                    .Include(a => a.UserAssigne)
                    .AsNoTracking()
                    .OrderByDescending(a => a.DateCreation)
                    .ToListAsync();

                ViewBag.SelectedTechnician = technician.Nom;
                ViewBag.AnomaliesCount = anomalies.Count;

                // Statistiques pour ce technicien
                var stats = new
                {
                    Total = anomalies.Count,
                    Realisees = anomalies.Count(a => a.StatutId == 4 || a.StatutId == 5),
                    EnCours = anomalies.Count(a => a.StatutId == 2),
                    Nouvelles = anomalies.Count(a => a.StatutId == 1),
                    EnAttente = anomalies.Count(a => a.StatutId == 3),
                    Rejetees = anomalies.Count(a => a.StatutId == 6),
                    TauxCompletion = anomalies.Count > 0
                        ? Math.Round((double)anomalies.Count(a => a.StatutId == 4 || a.StatutId == 5) / anomalies.Count * 100, 1)
                        : 0
                };

                ViewBag.TechnicianStats = stats;

                return View("Index", anomalies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du filtrage par technicien");
                return View(new List<Anomalie>());
            }
        }
    }
}
