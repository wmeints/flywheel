using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Flywheel.Tests;

/// <summary>Records what the root view renderer was asked to render.</summary>
internal sealed class RecordingRenderer : IRootViewRenderer
{
    public PageObject? Page { get; private set; }
    public IReadOnlyDictionary<string, object?>? ViewData { get; private set; }

    public Task RenderAsync(HttpContext context, PageObject page, IReadOnlyDictionary<string, object?> viewData)
    {
        Page = page;
        ViewData = viewData;
        context.Response.ContentType = "text/html";
        return context.Response.WriteAsync("<html>rendered</html>");
    }
}

internal static class TestHttp
{
    /// <summary>A request context backed by a service provider with the Inertia services registered.</summary>
    public static DefaultHttpContext Context(
        Action<InertiaBuilder>? configure = null, bool inertia = false, string method = "GET", string path = "/")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var builder = services.AddInertia(o => o.Version = "v1");
        builder.Services.AddSingleton<IRootViewRenderer, RecordingRenderer>();
        configure?.Invoke(builder);

        var context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        context.Request.Method = method;
        context.Request.Path = path;
        context.Response.Body = new MemoryStream();
        if (inertia)
        {
            context.Request.Headers[InertiaHeaders.Inertia] = "true";
        }

        return context;
    }

    public static string Body(this HttpResponse response)
    {
        response.Body.Position = 0;
        return new StreamReader(response.Body, Encoding.UTF8).ReadToEnd();
    }
}
