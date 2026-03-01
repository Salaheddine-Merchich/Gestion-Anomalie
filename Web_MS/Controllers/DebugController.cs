using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    public class DebugController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public DebugController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var html = "<h1>Page de Debug</h1>";
            
            try
            {
                // Vérifier la connexion à la base de données
                var userCount = await _context.Users.CountAsync();
                html += $"<p>Nombre d'utilisateurs dans la base: {userCount}</p>";
                
                // Vérifier l'utilisateur admin
                var adminUser = await _userManager.FindByEmailAsync("admin@gestionanomalie.com");
                if (adminUser != null)
                {
                    html += $"<p>Utilisateur admin trouvé: {adminUser.Nom} (Email: {adminUser.Email})</p>";
                    
                    // Vérifier le mot de passe
                    var passwordCheck = await _userManager.CheckPasswordAsync(adminUser, "Admin123!");
                    html += $"<p>Mot de passe 'Admin123!' valide: {passwordCheck}</p>";
                }
                else
                {
                    html += "<p style='color:red'>Utilisateur admin NON trouvé!</p>";
                }
                
                // Lister tous les utilisateurs
                var users = await _context.Users.OfType<User>().ToListAsync();
                html += "<h3>Tous les utilisateurs:</h3><ul>";
                foreach (var user in users)
                {
                    html += $"<li>{user.Email} - {user.Nom} (Role: {user.Role})</li>";
                }
                html += "</ul>";
                
            }
            catch (Exception ex)
            {
                html += $"<p style='color:red'>Erreur: {ex.Message}</p>";
            }
            
            return Content(html, "text/html");
        }
        
        [HttpPost]
        public async Task<IActionResult> CreateAdmin()
        {
            try
            {
                var adminUser = new User
                {
                    UserName = "admin@gestionanomalie.com",
                    Email = "admin@gestionanomalie.com",
                    Nom = "Administrateur",
                    Role = 1
                };

                var result = await _userManager.CreateAsync(adminUser, "Admin123!");
                
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(adminUser, "Administrateur");
                    return Content("Utilisateur admin créé avec succès!");
                }
                else
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return Content($"Erreur création admin: {errors}");
                }
            }
            catch (Exception ex)
            {
                return Content($"Exception: {ex.Message}");
            }
        }
    }
}
