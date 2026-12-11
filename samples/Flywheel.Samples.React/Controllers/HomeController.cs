using Flywheel.Samples.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Flywheel.Samples.React.Controllers;

public sealed class HomeController(TodoStore store) : Controller
{
    [HttpGet("/")]
    public IActionResult Index() => Inertia.Render("Home", TodoPages.Home(store)).WithViewData("title", "Home");
}
