using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Flywheel.Tests;

public class InertiaResultTests
{
    [Fact]
    public async Task InertiaRequest_GetsJsonPageWithInertiaHeaders()
    {
        var context = TestHttp.Context(inertia: true, path: "/users");

        await Inertia.Render("Users/Index", new { Count = 2 }).ExecuteAsync(context);

        Assert.Equal(200, context.Response.StatusCode);
        Assert.StartsWith("application/json", context.Response.ContentType);
        Assert.Equal("true", context.Response.Headers[InertiaHeaders.Inertia]);
        Assert.Contains(InertiaHeaders.Inertia, context.Response.Headers.Vary.ToString());

        using var json = JsonDocument.Parse(context.Response.Body());
        Assert.Equal("Users/Index", json.RootElement.GetProperty("component").GetString());
        Assert.Equal(2, json.RootElement.GetProperty("props").GetProperty("count").GetInt32());
        Assert.Equal("/users", json.RootElement.GetProperty("url").GetString());
        Assert.Equal("v1", json.RootElement.GetProperty("version").GetString());
    }

    [Fact]
    public async Task FirstVisit_RendersRootViewWithPage()
    {
        var context = TestHttp.Context();

        await Inertia.Render("Home").WithViewData("title", "Welcome").ExecuteAsync(context);

        var renderer = (RecordingRenderer)context.RequestServices.GetRequiredService<IRootViewRenderer>();
        Assert.Equal("Home", renderer.Page!.Component);
        Assert.Equal("Welcome", renderer.ViewData!["title"]);
        Assert.Equal("<html>rendered</html>", context.Response.Body());
        Assert.Contains(InertiaHeaders.Inertia, context.Response.Headers.Vary.ToString());
        Assert.False(context.Response.Headers.ContainsKey(InertiaHeaders.Inertia));
    }

    [Fact]
    public async Task WorksAsMvcActionResult()
    {
        var context = TestHttp.Context(inertia: true);
        IActionResult result = Inertia.Render("Home");

        await result.ExecuteResultAsync(new ActionContext(context, new RouteData(), new ActionDescriptor()));

        Assert.Equal("true", context.Response.Headers[InertiaHeaders.Inertia]);
    }

    [Fact]
    public async Task StatusCode_CanBeChanged()
    {
        var context = TestHttp.Context(inertia: true);

        await Inertia.Render("Errors/NotFound").WithStatusCode(404).ExecuteAsync(context);

        Assert.Equal(404, context.Response.StatusCode);
    }

    [Fact]
    public async Task HistoryOverrides_AreApplied()
    {
        var context = TestHttp.Context(inertia: true);

        await Inertia.Render("Home").WithEncryptHistory().WithClearHistory().ExecuteAsync(context);

        using var json = JsonDocument.Parse(context.Response.Body());
        Assert.True(json.RootElement.GetProperty("encryptHistory").GetBoolean());
        Assert.True(json.RootElement.GetProperty("clearHistory").GetBoolean());
    }

    [Fact]
    public async Task WithoutAddInertia_ThrowsHelpfulError()
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Inertia.Render("Home").ExecuteAsync(context));

        Assert.Contains("AddInertia", error.Message);
    }
}
