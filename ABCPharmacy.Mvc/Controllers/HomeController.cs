using Microsoft.AspNetCore.Mvc;

namespace ABCPharmacy.Mvc.Controllers;

public class HomeController : Controller
{
    private readonly IConfiguration _configuration;

    public HomeController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        ViewData["ApiBaseUrl"] = _configuration["ApiBaseUrl"] ?? "http://localhost:5017";
        return View();
    }
}
