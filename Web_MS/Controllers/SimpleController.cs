using Microsoft.AspNetCore.Mvc;

namespace Web_MS.Controllers
{
    public class SimpleController : Controller
    {
        public IActionResult Index()
        {
            // Créer un utilisateur admin simple sans mot de passe complexe
            return Content("<h1>Page de test</h1><p>Application fonctionne!</p><p>URL de connexion: <a href='/Account/Login'>Se connecter</a></p>");
        }
        
        public IActionResult Login()
        {
            return Content("<h1>Page de login simple</h1><form method='post' action='/Account/Login'><input name='email' placeholder='Email' type='email'><br><input name='password' placeholder='Mot de passe' type='password'><br><button type='submit'>Connexion</button></form>");
        }
    }
}
