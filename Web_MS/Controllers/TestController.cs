using Microsoft.AspNetCore.Mvc;

namespace Web_MS.Controllers
{
    public class TestController : Controller
    {
        public IActionResult Index()
        {
            return Content("Application fonctionne! " + DateTime.Now.ToString());
        }
    }
}
