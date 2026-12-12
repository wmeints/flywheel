using Flywheel;
using Flywheel.Samples.Shared;

// ASP.NET Core minimal APIs + Svelte without MVC: the root document is a plain HTML template (app.html).
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddSingleton<TodoStore>();
builder.Services.AddScoped<ISharedPropsProvider>(_ => new SampleSharedProps("Svelte"));

builder.Services.AddInertia()
    .AddHtmlRootTemplate("app.html")
    .AddVite(vite => vite.Entries = ["src/main.ts"])
    .WithSsr();

var app = builder.Build();

app.UseStaticFiles();
app.UseSession();
app.UseInertia();

app.MapGet("/", (TodoStore store) => Inertia.Render("Home", TodoPages.Home(store)).WithViewData("title", "Home"));

var todos = app.MapGroup("/todos");

todos.MapGet("", (TodoStore store) => Inertia.Render("Todos/Index", TodoPages.Index(store)).WithViewData("title", "Todos"));

todos.MapPost("", (TodoInput input, TodoStore store, HttpContext context) =>
{
    if (!InertiaValidator.TryValidate(input, out var errors))
    {
        return Inertia.Back().WithErrors(errors);
    }

    var todo = store.Add(input.Title!);
    context.Inertia().Flash("success", $"Added \"{todo.Title}\".");
    return Results.Redirect("/todos");
});

todos.MapPut("{id:int}/toggle", (int id, TodoStore store) =>
    store.Toggle(id) ? Results.Redirect("/todos") : Results.NotFound());

todos.MapDelete("{id:int}", (int id, TodoStore store, HttpContext context) =>
{
    if (!store.Remove(id))
    {
        return Results.NotFound();
    }

    context.Inertia().Flash("success", "Todo removed.");
    return Results.Redirect("/todos");
});

app.Run();
