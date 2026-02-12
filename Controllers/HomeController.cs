using Microsoft.AspNetCore.Mvc;

namespace MusicStoreApp.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}