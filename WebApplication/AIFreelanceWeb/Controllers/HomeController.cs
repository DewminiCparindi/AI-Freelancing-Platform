using Microsoft.AspNetCore.Mvc;

namespace AIFreelanceWeb.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Error()
        {
            return StatusCode(500,
                "An unexpected error occurred. Please try again.");
        }
    }
}