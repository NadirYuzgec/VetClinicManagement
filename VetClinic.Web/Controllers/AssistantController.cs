using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetClinic.Web.Controllers;

[Authorize]
public class AssistantController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}