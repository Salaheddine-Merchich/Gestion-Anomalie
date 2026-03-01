using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    [Authorize]
    public class CommentaireController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CommentaireController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int anomalieId, string commentaire)
        {
            if (string.IsNullOrWhiteSpace(commentaire))
            {
                return Json(new { success = false, message = "Le commentaire ne peut pas être vide" });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var nouveauCommentaire = new CommentaireAnomalie
            {
                AnomalieId = anomalieId,
                UserId = userId,
                Commentaire = commentaire.Trim(),
                DateCommentaire = DateTime.Now
            };

            _context.CommentaireAnomalies.Add(nouveauCommentaire);
            await _context.SaveChangesAsync();

            return Json(new { 
                success = true, 
                comment = new {
                    id = nouveauCommentaire.Id,
                    texte = nouveauCommentaire.Commentaire,
                    date = nouveauCommentaire.DateCommentaire.ToString("dd/MM/yyyy HH:mm"),
                    utilisateur = User.Identity.Name
                }
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var commentaire = await _context.CommentaireAnomalies
                .Include(c => c.Anomalie)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (commentaire == null)
            {
                return Json(new { success = false, message = "Commentaire non trouvé" });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUser = await _context.Users.OfType<User>().FirstOrDefaultAsync(u => u.Id == userId);
            var userRole = currentUser?.Role;

            // Vérifier si l'utilisateur peut supprimer le commentaire
            // Admin ou créateur du commentaire
            if (userRole != 1 && commentaire.UserId != userId)
            {
                return Json(new { success = false, message = "Non autorisé" });
            }

            _context.CommentaireAnomalies.Remove(commentaire);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> GetComments(int anomalieId)
        {
            var commentaires = await _context.CommentaireAnomalies
                .Where(c => c.AnomalieId == anomalieId)
                .Include(c => c.User)
                .OrderByDescending(c => c.DateCommentaire)
                .Select(c => new {
                    id = c.Id,
                    texte = c.Commentaire,
                    date = c.DateCommentaire.ToString("dd/MM/yyyy HH:mm"),
                    utilisateur = c.User.Nom,
                    userId = c.UserId
                })
                .ToListAsync();

            return Json(commentaires);
        }
    }
}
