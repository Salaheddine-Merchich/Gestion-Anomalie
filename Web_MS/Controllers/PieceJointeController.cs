using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    [Authorize]
    public class PieceJointeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public PieceJointeController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadFile(int anomalieId, IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return Json(new { success = false, message = "Veuillez sélectionner un fichier" });
            }

            // Vérifier la taille du fichier (max 10MB)
            if (file.Length > 10 * 1024 * 1024)
            {
                return Json(new { success = false, message = "Le fichier ne doit pas dépasser 10MB" });
            }

            // Vérifier le type de fichier
            var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".png", ".jpg", ".jpeg", ".gif", ".txt" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                return Json(new { success = false, message = "Type de fichier non autorisé" });
            }

            try
            {
                // Créer le répertoire si nécessaire
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "pieces-jointes");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Générer un nom de fichier unique
                var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // Sauvegarder le fichier
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                // Enregistrer dans la base de données
                var pieceJointe = new PieceJointe
                {
                    AnomalieId = anomalieId,
                    FileName = file.FileName,
                    FilePath = $"/uploads/pieces-jointes/{uniqueFileName}",
                    DateAjout = DateTime.Now
                };

                _context.PiecesJointes.Add(pieceJointe);
                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    file = new {
                        id = pieceJointe.Id,
                        fileName = pieceJointe.FileName,
                        filePath = pieceJointe.FilePath,
                        date = pieceJointe.DateAjout.ToString("dd/MM/yyyy")
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Erreur lors du téléchargement: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> DownloadFile(int id)
        {
            var pieceJointe = await _context.PiecesJointes.FindAsync(id);
            if (pieceJointe == null)
            {
                return NotFound();
            }

            var filePath = Path.Combine(_environment.WebRootPath, pieceJointe.FilePath.TrimStart('/'));
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, "application/octet-stream", pieceJointe.FileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFile(int id)
        {
            var pieceJointe = await _context.PiecesJointes.FindAsync(id);
            if (pieceJointe == null)
            {
                return Json(new { success = false, message = "Fichier non trouvé" });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUser = await _context.Users.OfType<User>().FirstOrDefaultAsync(u => u.Id == userId);
            var userRole = currentUser?.Role;

            // Vérifier si l'utilisateur peut supprimer le fichier
            // Admin ou créateur de l'anomalie
            var anomalie = await _context.Anomalies.FindAsync(pieceJointe.AnomalieId);
            if (userRole != 1 && anomalie.CreePar != userId)
            {
                return Json(new { success = false, message = "Non autorisé" });
            }

            try
            {
                // Supprimer le fichier physique
                var filePath = Path.Combine(_environment.WebRootPath, pieceJointe.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                // Supprimer de la base de données
                _context.PiecesJointes.Remove(pieceJointe);
                await _context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Erreur lors de la suppression: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetFiles(int anomalieId)
        {
            var files = await _context.PiecesJointes
                .Where(p => p.AnomalieId == anomalieId)
                .OrderByDescending(p => p.DateAjout)
                .Select(p => new {
                    id = p.Id,
                    fileName = p.FileName,
                    filePath = p.FilePath,
                    date = p.DateAjout.ToString("dd/MM/yyyy"),
                    size = GetFileSizeDisplay(p.FilePath)
                })
                .ToListAsync();

            return Json(files);
        }

        private string GetFileSizeDisplay(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_environment.WebRootPath, filePath.TrimStart('/'));
                if (!System.IO.File.Exists(fullPath))
                    return "0 octets";

                var bytes = new FileInfo(fullPath).Length;
                string[] sizes = { "octets", "KB", "MB", "GB" };
                int order = 0;
                while (bytes >= 1024 && order < sizes.Length - 1)
                {
                    order++;
                    bytes = bytes / 1024;
                }
                return $"{bytes:0.##} {sizes[order]}";
            }
            catch
            {
                return "Inconnu";
            }
        }
    }
}
