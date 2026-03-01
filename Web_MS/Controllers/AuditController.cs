namespace Web_MS.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using Web_MS.Data;

    [Authorize]
    public class AuditController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AuditController> _logger;

        public AuditController(ApplicationDbContext context, ILogger<AuditController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Audit
        [Authorize(Roles = "Administrateur")]
        public async Task<IActionResult> Index(int page = 1)
        {
            try
            {
                const int pageSize = 50;
                
                // Récupérer tous les logs avec pagination
                var query = _context.AuditLogs.OrderByDescending(a => a.Timestamp);
                var total = await query.CountAsync();
                
                var logs = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = (total + pageSize - 1) / pageSize;
                ViewBag.TotalRecords = total;

                _logger.LogInformation("Logs d'audit affichés - Page {Page}", page);

                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des logs d'audit");
                return View(new List<Web_MS.Models.AuditLog>());
            }
        }

        // GET: Audit/EntityHistory/Anomalie/1
        public async Task<IActionResult> EntityHistory(string entityType, int entityId)
        {
            try
            {
                var history = await _context.AuditLogs
                    .Where(a => a.EntityType == entityType && a.EntityId == entityId)
                    .OrderByDescending(a => a.Timestamp)
                    .ToListAsync();

                ViewBag.EntityType = entityType;
                ViewBag.EntityId = entityId;
                ViewBag.Title = $"Historique de {entityType} #{entityId}";

                _logger.LogInformation("Historique de {EntityType} {EntityId} affichés", entityType, entityId);

                return PartialView("_EntityHistory", history);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de l'historique");
                return PartialView("_EntityHistory", new List<Web_MS.Models.AuditLog>());
            }
        }

        // GET: Audit/UserActions
        public async Task<IActionResult> UserActions(string userId)
        {
            try
            {
                var actions = await _context.AuditLogs
                    .Where(a => a.UserId == userId)
                    .OrderByDescending(a => a.Timestamp)
                    .Take(100)
                    .ToListAsync();

                ViewBag.UserId = userId;
                ViewBag.Title = $"Actions de l'utilisateur {userId}";

                _logger.LogInformation("Actions de l'utilisateur {UserId} affichées", userId);

                return PartialView("_UserActions", actions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des actions utilisateur");
                return PartialView("_UserActions", new List<Web_MS.Models.AuditLog>());
            }
        }
    }
}