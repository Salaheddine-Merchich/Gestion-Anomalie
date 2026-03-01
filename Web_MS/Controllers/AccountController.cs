using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Web_MS.Data;
using Web_MS.Models;

namespace Web_MS.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
        }

        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            
            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(
                    model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    return RedirectToLocal(returnUrl);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Tentative de connexion invalide.");
                    return View(model);
                }
            }

            return View(model);
        }

        [AllowAnonymous]
        public IActionResult Register(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            
            if (ModelState.IsValid)
            {
                var user = new User
                {
                    UserName = model.Email,
                    Email = model.Email,
                    Nom = model.Nom,
                    Role = 4 // Utilisateur par défaut
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "Utilisateur");
                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToLocal(returnUrl);
                }
                
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // GET: Account/Profile
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            // ✅ Récupérer l'ID réel de l'utilisateur connecté via Claims
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            // Récupérer les informations de l'utilisateur
            var user = await _userManager.FindByIdAsync(userId);
            
            if (user == null)
            {
                return NotFound();
            }

            try
            {
                // ═══════════════════════════════════════════════════════════════════════
                // CALCUL DES STATISTIQUES - REQUÊTES OPTIMISÉES À LA SOURCE (BDD)
                // ═══════════════════════════════════════════════════════════════════════

                // 1️⃣ ANOMALIES CRÉÉES: CreePar == userId
                // Requête à la source (en base de données)
                var anomaliesCreees = await _context.Anomalies
                    .Where(a => a.CreePar == userId)
                    .CountAsync();
                
                ViewBag.AnomaliesCreees = anomaliesCreees;

                // 2️⃣ ANOMALIES ASSIGNÉES: AssigneA == userId
                // Important: AssigneA est nullable, donc on compare directement sans null check
                var anomaliesAssignees = await _context.Anomalies
                    .Where(a => a.AssigneA == userId)
                    .CountAsync();
                
                ViewBag.AnomaliesAssignees = anomaliesAssignees;

                // 3️⃣ ANOMALIES RÉSOLUES: AssigneA == userId ET StatutId == 4
                // StatutId = 4 correspond au statut "Résolue" en base de données
                const int STATUT_RESOLU_ID = 4;
                var anomaliesResolues = await _context.Anomalies
                    .Where(a => a.AssigneA == userId && a.StatutId == STATUT_RESOLU_ID)
                    .CountAsync();
                
                ViewBag.AnomaliesResolues = anomaliesResolues;

                // 4️⃣ TAUX DE RÉSOLUTION: (Anomalies résolues / Anomalies assignées) × 100
                double tauxResolution = 0;
                if (anomaliesAssignees > 0)
                {
                    tauxResolution = Math.Round(
                        (double)anomaliesResolues / anomaliesAssignees * 100, 
                        1);
                }
                
                ViewBag.TauxResolution = tauxResolution;

                return View(user);
            }
            catch (Exception ex)
            {
                // En cas d'erreur, afficher les statistiques par défaut (0)
                System.Diagnostics.Debug.WriteLine($"Erreur lors du calcul des statistiques du profil: {ex.Message}");
                
                ViewBag.AnomaliesCreees = 0;
                ViewBag.AnomaliesAssignees = 0;
                ViewBag.AnomaliesResolues = 0;
                ViewBag.TauxResolution = 0;
                
                return View(user);
            }
        }

        // POST: Account/Logout
        [HttpPost]
        [HttpGet]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            try
            {
                await _signInManager.SignOutAsync();
                // Nettoyer complètement la session
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Account");
            }
            catch (Exception ex)
            {
                // Log l'erreur (optionnel)
                System.Diagnostics.Debug.WriteLine($"Erreur lors de la déconnexion: {ex.Message}");
                return RedirectToAction("Login", "Account");
            }
        }

        // GET: Account/ChangePassword
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Récupérer l'utilisateur connecté
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return NotFound();
            }

            // Vérifier l'ancien mot de passe
            var isPasswordValid = await _userManager.CheckPasswordAsync(user, model.OldPassword);
            if (!isPasswordValid)
            {
                ModelState.AddModelError(nameof(model.OldPassword), "L'ancien mot de passe est incorrect");
                return View(model);
            }

            // Vérifier que le nouveau mot de passe est différent de l'ancien
            if (model.OldPassword == model.NewPassword)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "Le nouveau mot de passe doit être différent de l'ancien");
                return View(model);
            }

            // Changer le mot de passe
            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);

            if (result.Succeeded)
            {
                // Rafraîchir la session de l'utilisateur
                await _signInManager.RefreshSignInAsync(user);
                
                TempData["SuccessMessage"] = "Votre mot de passe a été changé avec succès";
                return RedirectToAction(nameof(Profile));
            }

            // Afficher les erreurs Identity
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }
        }
    }

    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Se souvenir de moi?")]
        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Le mot de passe et la confirmation ne correspondent pas.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public string Nom { get; set; } = string.Empty;
    }

    // ViewModel pour le changement de mot de passe
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "L'ancien mot de passe est requis")]
        [DataType(DataType.Password)]
        [Display(Name = "Ancien mot de passe")]
        public string OldPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le nouveau mot de passe est requis")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au minimum 6 caractères")]
        [DataType(DataType.Password)]
        [Display(Name = "Nouveau mot de passe")]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Le nouveau mot de passe et la confirmation ne correspondent pas")]
        [Display(Name = "Confirmer le nouveau mot de passe")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
