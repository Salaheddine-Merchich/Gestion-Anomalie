using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    public class DiagnosticController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DiagnosticController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Diagnostic complet de la base de données
        /// </summary>
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> FullDiagnostic()
        {
            try
            {
                var diagnostic = new DiagnosticViewModel();

                // 1. Statuts
                diagnostic.Statuts = await _context.Statuts.ToListAsync();

                // 2. Priorités
                diagnostic.Priorites = await _context.Priorites.ToListAsync();

                // 3. Types d'anomalies
                diagnostic.Types = await _context.TypesAnomalie.ToListAsync();

                // 4. Utilisateurs - Cast to User
                var users = await _context.Users.OfType<User>().ToListAsync();
                diagnostic.Utilisateurs = users.Select(u => new UtilisateurDiagDTO
                {
                    Id = u.Id,
                    Email = u.Email,
                    Nom = u.Nom,
                    Role = u.Role,
                    AnomaliesCreees = u.AnomaliesCreees?.Count ?? 0,
                    AnomaliesAssignees = u.AnomaliesAssignees?.Count ?? 0
                }).ToList();

                // 5. Toutes les anomalies avec relations complètes
                diagnostic.Anomalies = await _context.Anomalies
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .Include(a => a.Type)
                    .Include(a => a.Projet)
                    .Include(a => a.UserCreateur)
                    .Include(a => a.UserAssigne)
                    .AsNoTracking()
                    .ToListAsync();

                // 6. Analyse des anomalies par statut
                diagnostic.AnomaliesParStatut = await _context.Anomalies
                    .GroupBy(a => a.StatutId)
                    .Select(g => new StatutAnomalieDTO
                    {
                        StatutId = g.Key,
                        StatutLibelle = g.First().Statut.Libelle,
                        Count = g.Count()
                    })
                    .ToListAsync();

                // 7. Analyse des anomalies résolues
                var statutResolu = await _context.Statuts
                    .FirstOrDefaultAsync(s => s.Libelle == "Résolue");
                
                diagnostic.StatutResoluId = statutResolu?.Id ?? 4;
                diagnostic.AnomaliesResoluesTotal = await _context.Anomalies
                    .CountAsync(a => a.StatutId == diagnostic.StatutResoluId);

                return View(diagnostic);
            }
            catch (Exception ex)
            {
                return BadRequest($"Erreur lors du diagnostic: {ex.Message}");
            }
        }

        /// <summary>
        /// Diagnostic pour un utilisateur spécifique
        /// </summary>
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> DiagnosticUtilisateur(string userId)
        {
            try
            {
                var diagnostic = new UtilisateurDiagnosticDetailViewModel();

                // Utilisateur
                var user = await _context.Users
                    .OfType<User>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                    return NotFound("Utilisateur non trouvé");

                diagnostic.Utilisateur = user;

                // Statuts
                diagnostic.Statuts = await _context.Statuts.ToListAsync();
                diagnostic.StatutResoluId = await _context.Statuts
                    .Where(s => s.Libelle == "Résolue")
                    .Select(s => s.Id)
                    .FirstOrDefaultAsync();
                if (diagnostic.StatutResoluId == 0) diagnostic.StatutResoluId = 4;

                // Anomalies créées
                diagnostic.AnomaliesCreees = await _context.Anomalies
                    .Where(a => a.CreePar == userId)
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .AsNoTracking()
                    .ToListAsync();

                // Anomalies assignées
                diagnostic.AnomaliesAssignees = await _context.Anomalies
                    .Where(a => a.AssigneA == userId)
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .AsNoTracking()
                    .ToListAsync();

                // Anomalies résolues assignées
                diagnostic.AnomaliesResoluesAssignees = await _context.Anomalies
                    .Where(a => a.AssigneA == userId && a.StatutId == diagnostic.StatutResoluId)
                    .Include(a => a.Statut)
                    .Include(a => a.Priorite)
                    .AsNoTracking()
                    .ToListAsync();

                // Calculs
                diagnostic.TotalCreees = diagnostic.AnomaliesCreees.Count;
                diagnostic.TotalAssignees = diagnostic.AnomaliesAssignees.Count;
                diagnostic.TotalResolues = diagnostic.AnomaliesResoluesAssignees.Count;
                diagnostic.TauxResolution = diagnostic.TotalAssignees > 0
                    ? Math.Round((double)diagnostic.TotalResolues / diagnostic.TotalAssignees * 100, 1)
                    : 0;

                // Breakdown par statut
                diagnostic.BreakdownParStatut = diagnostic.AnomaliesAssignees
                    .GroupBy(a => a.Statut.Libelle)
                    .Select(g => new BreakdownStatutDTO
                    {
                        StatutLibelle = g.Key,
                        Count = g.Count()
                    })
                    .ToList();

                return View(diagnostic);
            }
            catch (Exception ex)
            {
                return BadRequest($"Erreur lors du diagnostic utilisateur: {ex.Message}");
            }
        }

        /// <summary>
        /// Vérifier l'intégrité des relations
        /// </summary>
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> VerifyIntegrity()
        {
            var report = new IntegrityReportViewModel();

            // Anomalies sans utilisateur créateur
            report.AnomaliesSansCreateur = await _context.Anomalies
                .Where(a => string.IsNullOrEmpty(a.CreePar))
                .CountAsync();

            // Anomalies sans statut
            report.AnomaliesSansStatut = await _context.Anomalies
                .Where(a => a.Statut == null)
                .CountAsync();

            // Anomalies sans priorité
            report.AnomaliesSansPriorite = await _context.Anomalies
                .Where(a => a.Priorite == null)
                .CountAsync();

            // Anomalies sans type
            report.AnomaliesSansType = await _context.Anomalies
                .Where(a => a.Type == null)
                .CountAsync();

            // Anomalies assignées avec utilisateur invalide
            report.AnomaliesAssigneesSansUtilisateur = await _context.Anomalies
                .Where(a => !string.IsNullOrEmpty(a.AssigneA) && a.UserAssigne == null)
                .CountAsync();

            // Total anomalies
            report.TotalAnomalies = await _context.Anomalies.CountAsync();

            // Anomalies résolues
            var statutResolu = await _context.Statuts
                .FirstOrDefaultAsync(s => s.Libelle == "Résolue");
            
            int statutResoluId = statutResolu?.Id ?? 4;
            report.AnomaliesResolues = await _context.Anomalies
                .CountAsync(a => a.StatutId == statutResoluId);

            // Utilisateurs
            report.TotalUtilisateurs = await _context.Users.CountAsync();

            // Statuts
            report.Statuts = await _context.Statuts.Select(s => $"{s.Id}: {s.Libelle}").ToListAsync();

            return View(report);
        }
    }

    // ViewModels
    public class DiagnosticViewModel
    {
        public List<Statut> Statuts { get; set; } = new();
        public List<Priorite> Priorites { get; set; } = new();
        public List<TypeAnomalie> Types { get; set; } = new();
        public List<UtilisateurDiagDTO> Utilisateurs { get; set; } = new();
        public List<Anomalie> Anomalies { get; set; } = new();
        public List<StatutAnomalieDTO> AnomaliesParStatut { get; set; } = new();
        public int StatutResoluId { get; set; }
        public int AnomaliesResoluesTotal { get; set; }
    }

    public class UtilisateurDiagDTO
    {
        public string Id { get; set; }
        public string Email { get; set; }
        public string Nom { get; set; }
        public int Role { get; set; }
        public int AnomaliesCreees { get; set; }
        public int AnomaliesAssignees { get; set; }
    }

    public class StatutAnomalieDTO
    {
        public int StatutId { get; set; }
        public string StatutLibelle { get; set; }
        public int Count { get; set; }
    }

    public class UtilisateurDiagnosticDetailViewModel
    {
        public User Utilisateur { get; set; }
        public List<Statut> Statuts { get; set; } = new();
        public int StatutResoluId { get; set; }

        public List<Anomalie> AnomaliesCreees { get; set; } = new();
        public List<Anomalie> AnomaliesAssignees { get; set; } = new();
        public List<Anomalie> AnomaliesResoluesAssignees { get; set; } = new();

        public int TotalCreees { get; set; }
        public int TotalAssignees { get; set; }
        public int TotalResolues { get; set; }
        public double TauxResolution { get; set; }

        public List<BreakdownStatutDTO> BreakdownParStatut { get; set; } = new();
    }

    public class BreakdownStatutDTO
    {
        public string StatutLibelle { get; set; }
        public int Count { get; set; }
    }

    public class IntegrityReportViewModel
    {
        public int TotalAnomalies { get; set; }
        public int TotalUtilisateurs { get; set; }
        public int AnomaliesResolues { get; set; }

        public int AnomaliesSansCreateur { get; set; }
        public int AnomaliesSansStatut { get; set; }
        public int AnomaliesSansPriorite { get; set; }
        public int AnomaliesSansType { get; set; }
        public int AnomaliesAssigneesSansUtilisateur { get; set; }

        public List<string> Statuts { get; set; } = new();

        public bool IsHealthy => 
            AnomaliesSansCreateur == 0 &&
            AnomaliesSansStatut == 0 &&
            AnomaliesSansPriorite == 0 &&
            AnomaliesSansType == 0 &&
            AnomaliesAssigneesSansUtilisateur == 0;
    }
}
