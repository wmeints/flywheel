using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Flywheel.IntegrationTests.Hosts;

public enum HostKind
{
    MinimalApi,
    Mvc,
}

/// <summary>
/// An in-memory app using Flywheel either with minimal API endpoints and an HTML template root, or with MVC
/// controllers and a Razor root view. Both expose the same endpoints.
/// </summary>
public sealed class TestApp : IAsyncDisposable
{
    public const string Version = "v1";

    private readonly WebApplication _app;

    private TestApp(WebApplication app)
    {
        _app = app;
        var server = app.GetTestServer();
        Client = new HttpClient(new CookieContainerHandler { InnerHandler = server.CreateHandler() }) { BaseAddress = server.BaseAddress };
    }

    /// <summary>A client that keeps cookies (and so the session) but does not follow redirects.</summary>
    public HttpClient Client { get; }

    public static async Task<TestApp> StartAsync(HostKind kind)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = AppContext.BaseDirectory,
            ApplicationName = typeof(TestApp).Assembly.GetName().Name,
        });
        builder.WebHost.UseTestServer();
        builder.Services.AddDistributedMemoryCache();
        builder.Services.AddSession();

        var inertia = builder.Services.AddInertia(o => o.Version = Version).AddSharedProps<AppNameProvider>();
        if (kind == HostKind.Mvc)
        {
            builder.Services.AddControllersWithViews();
            inertia.AddRazorRootView();
        }
        else
        {
            inertia.AddHtmlRootTemplate("app.html");
        }

        var app = builder.Build();
        app.UseSession();
        app.UseInertia();
        app.Use((context, next) =>
        {
            context.Inertia().Share("requestPath", context.Request.Path.Value);
            return next(context);
        });

        if (kind == HostKind.Mvc)
        {
            app.MapControllers();
        }
        else
        {
            MapMinimalApi(app);
        }

        await app.StartAsync(TestContext.Current.CancellationToken);
        return new TestApp(app);
    }

    private static void MapMinimalApi(WebApplication app)
    {
        app.MapGet("/users", () => Inertia.Render("Users/Index", UserPages.IndexProps()).WithViewData("title", "Users"));

        app.MapPost("/users", (CreateUser user, HttpContext context) =>
        {
            if (!InertiaValidator.TryValidate(user, out var errors))
            {
                return (IResult)Inertia.Back().WithErrors(errors);
            }

            context.Inertia().Flash("message", $"Created {user.Name}");
            return Results.Redirect("/users");
        });

        app.MapPut("/users/{id:int}", (int id) => Results.Redirect("/users"));
        app.MapGet("/external", () => Inertia.Location("https://example.com/"));
        app.MapGet("/secure", () => Inertia.Render("Secure").WithEncryptHistory());
    }

    /// <summary>Creates a request as the Inertia client would send it.</summary>
    public static HttpRequestMessage InertiaRequest(HttpMethod method, string url, object? body = null, string version = Version)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(InertiaHeaders.Inertia, "true");
        request.Headers.Add(InertiaHeaders.Version, version);
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }
}
