using Flywheel;
using Flywheel.Samples.Shared;

// ASP.NET Core MVC + React: controllers render Inertia pages, the root document is a Razor view.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddSingleton<TodoStore>();
builder.Services.AddScoped<ISharedPropsProvider>(_ => new SampleSharedProps("React"));

builder.Services.AddInertia()
    .AddRazorRootView()
    .AddVite(vite => vite.Entries = ["src/main.tsx"])
    .WithSsr();

var app = builder.Build();

app.UseStaticFiles();
app.UseSession();
app.UseInertia();
app.MapControllers();

app.Run();
