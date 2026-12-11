using Flywheel.Samples.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Flywheel.Samples.React.Controllers;

[Route("todos")]
public sealed class TodosController(TodoStore store) : Controller
{
    [HttpGet("")]
    public IActionResult Index() => Inertia.Render("Todos/Index", TodoPages.Index(store)).WithViewData("title", "Todos");

    [HttpPost("")]
    public IActionResult Create([FromBody] TodoInput input)
    {
        if (!ModelState.IsValid)
        {
            return Inertia.Back().WithErrors(ModelState.ToInertiaErrors());
        }

        var todo = store.Add(input.Title!);
        HttpContext.Inertia().Flash("success", $"Added \"{todo.Title}\".");
        return RedirectToAction(nameof(Index));
    }

    [HttpPut("{id:int}/toggle")]
    public IActionResult Toggle(int id) => store.Toggle(id) ? RedirectToAction(nameof(Index)) : NotFound();

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!store.Remove(id))
        {
            return NotFound();
        }

        HttpContext.Inertia().Flash("success", "Todo removed.");
        return RedirectToAction(nameof(Index));
    }
}
