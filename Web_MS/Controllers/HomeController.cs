using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Accès sans authentification pour le développement
        public async Task<IActionResult> Index()
        {
            _logger.LogInformation("Début de l'action Index du HomeController");
            
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "dev-user";
                _logger.LogInformation("UserId: {UserId}", userId);
                
                var currentUser = await _context.Users.OfType<User>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == userId);
                var userRole = currentUser?.Role.ToString() ?? "Administrateur";
                _logger.LogInformation("UserRole: {UserRole}", userRole);

                // Récupérer toutes les anomalies en une seule requête
                var allAnomalies = await _context.Anomalies
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .Include(a => a.UserCreateur)
                    .AsNoTracking()
                    .ToListAsync();

                _logger.LogInformation("Calcul des statistiques du dashboard");
                
                var totalAnomalies = allAnomalies.Count;
                var anomaliesNouvelles = allAnomalies.Count(a => a.StatutId == 1);
                var anomaliesEnCours = allAnomalies.Count(a => a.StatutId == 2);
                var anomaliesResolues = allAnomalies.Count(a => a.StatutId == 4);
                
                _logger.LogInformation("Statistiques - Total: {Total}, Nouvelles: {Nouvelles}, EnCours: {EnCours}, Résolues: {Resolues}", 
                    totalAnomalies, anomaliesNouvelles, anomaliesEnCours, anomaliesResolues);

                // Grouper par Priorité avec types fortement typés
                var anomaliesParPriorite = allAnomalies
                    .Where(a => a.Priorite != null)
                    .GroupBy(a => a.Priorite!.Libelle)
                    .Select(g => new AnomalieStatDto { Label = g.Key, Count = g.Count() })
                    .OrderBy(x => x.Label)
                    .ToList();

                // Grouper par Statut avec types fortement typés
                var anomaliesParStatut = allAnomalies
                    .Where(a => a.Statut != null)
                    .GroupBy(a => a.Statut!.Libelle)
                    .Select(g => new AnomalieStatDto { Label = g.Key, Count = g.Count() })
                    .OrderBy(x => x.Label)
                    .ToList();

                _logger.LogInformation("Anomalies par priorité - {Count} groupes", anomaliesParPriorite.Count);
                foreach (var item in anomaliesParPriorite)
                {
                    _logger.LogInformation("  - {Priorite}: {Count}", item.Label, item.Count);
                }

                _logger.LogInformation("Anomalies par statut - {Count} groupes", anomaliesParStatut.Count);
                foreach (var item in anomaliesParStatut)
                {
                    _logger.LogInformation("  - {Statut}: {Count}", item.Label, item.Count);
                }

                var anomaliesRecentes = allAnomalies
                    .OrderByDescending(a => a.DateCreation)
                    .Take(10)
                    .ToList();

                _logger.LogInformation("Anomalies récentes récupérées: {Count}", anomaliesRecentes.Count);

                var viewModel = new DashboardViewModel
                {
                    TotalAnomalies = totalAnomalies,
                    AnomaliesNouvelles = anomaliesNouvelles,
                    AnomaliesEnCours = anomaliesEnCours,
                    AnomaliesResolues = anomaliesResolues,
                    AnomaliesParPriorite = anomaliesParPriorite,
                    AnomaliesParStatut = anomaliesParStatut,
                    AnomaliesRecentes = allAnomalies
                        .OrderByDescending(a => a.DateCreation)
                        .Take(10)
                        .ToList()
                };

                // Si l'utilisateur est un technicien, montrer seulement ses anomalies assignées
                if (userRole == "Technicien")
                {
                    _logger.LogInformation("Récupération des anomalies assignées au technicien {UserId}", userId);
                    viewModel.MesAnomalies = allAnomalies
                        .Where(a => a.AssigneA != null && a.AssigneA.ToString() == userId)
                        .OrderByDescending(a => a.DateCreation)
                        .Take(5)
                        .ToList();
                    
                    _logger.LogInformation("Anomalies assignées récupérées: {Count}", viewModel.MesAnomalies.Count);
                }

                // Calcul du temps moyen de résolution
                _logger.LogInformation("Calcul du temps moyen de résolution");
                var anomaliesResoluesList = allAnomalies
                    .Where(a => a.StatutId == 4 && a.DateResolution.HasValue)
                    .ToList();

                if (anomaliesResoluesList.Any())
                {
                    var tempsTotal = anomaliesResoluesList
                        .Sum(a => (a.DateResolution!.Value - a.DateCreation).TotalHours);
                    var tempsMoyen = tempsTotal / anomaliesResoluesList.Count;
                    viewModel.TempsMoyenResolution = TimeSpan.FromHours(tempsMoyen);
                    
                    _logger.LogInformation("Temps moyen de résolution calculé: {TempsMoyen}", viewModel.TempsMoyenResolution);
                }

                _logger.LogInformation("Fin de l'action Index du HomeController - Succès");
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur dans l'action Index du HomeController");
                return View(new DashboardViewModel
                {
                    TotalAnomalies = 0,
                    AnomaliesNouvelles = 0,
                    AnomaliesEnCours = 0,
                    AnomaliesResolues = 0,
                    AnomaliesParPriorite = new List<AnomalieStatDto>(),
                    AnomaliesParStatut = new List<AnomalieStatDto>(),
                    AnomaliesRecentes = new List<Anomalie>(),
                    MesAnomalies = new List<Anomalie>()
                });
            }
        }
    }

    // DTO fortement typé pour les statistiques
    public class AnomalieStatDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class DashboardViewModel
    {
        public int TotalAnomalies { get; set; }
        public int AnomaliesNouvelles { get; set; }
        public int AnomaliesEnCours { get; set; }
        public int AnomaliesResolues { get; set; }
        public TimeSpan? TempsMoyenResolution { get; set; }
        public List<AnomalieStatDto> AnomaliesParPriorite { get; set; } = new();
        public List<AnomalieStatDto> AnomaliesParStatut { get; set; } = new();
        public List<Anomalie> AnomaliesRecentes { get; set; } = new();
        public List<Anomalie> MesAnomalies { get; set; } = new();
    }
}
