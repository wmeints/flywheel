using Microsoft.AspNetCore.Mvc;

namespace Flywheel.IntegrationTests.Hosts;

/// <summary>The MVC flavour of the test app.</summary>
public sealed class UsersController : Controller
{
    [HttpGet("/users")]
    public IActionResult Index() => Inertia.Render("Users/Index", UserPages.IndexProps()).WithViewData("title", "Users");

    [HttpPost("/users")]
    public IActionResult Create([FromBody] CreateUser user)
    {
        if (!ModelState.IsValid)
        {
            return Inertia.Back().WithErrors(ModelState.ToInertiaErrors());
        }

        HttpContext.Inertia().Flash("message", $"Created {user.Name}");
        return Redirect("/users");
    }

    [HttpPut("/users/{id:int}")]
    public IActionResult Update(int id) => RedirectToAction(nameof(Index));

    [HttpGet("/external")]
    public IActionResult External() => Inertia.Location("https://example.com/");

    [HttpGet("/secure")]
    public IActionResult Secure() => Inertia.Render("Secure").WithEncryptHistory();
}
