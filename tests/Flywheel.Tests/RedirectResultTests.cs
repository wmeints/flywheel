using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;

namespace Flywheel.Tests;

public class RedirectResultTests
{
    [Fact]
    public async Task Location_ForInertiaRequest_Returns409WithLocationHeader()
    {
        var context = TestHttp.Context(inertia: true);

        await Inertia.Location("https://example.com/login").ExecuteAsync(context);

        Assert.Equal(409, context.Response.StatusCode);
        Assert.Equal("https://example.com/login", context.Response.Headers[InertiaHeaders.Location]);
    }

    [Fact]
    public async Task Location_ForPlainRequest_IsNormalRedirect()
    {
        var context = TestHttp.Context();

        await Inertia.Location("/login").ExecuteAsync(context);

        Assert.Equal(302, context.Response.StatusCode);
        Assert.Equal("/login", context.Response.Headers.Location);
    }

    [Fact]
    public async Task Location_WorksAsActionResult()
    {
        var context = TestHttp.Context(inertia: true);
        IActionResult result = Inertia.Location("/x");

        await result.ExecuteResultAsync(new ActionContext(context, new RouteData(), new ActionDescriptor()));

        Assert.Equal(409, context.Response.StatusCode);
    }

    [Fact]
    public async Task Back_RedirectsToReferer()
    {
        var context = TestHttp.Context(method: "POST");
        context.Request.Headers.Referer = "/users/create";

        await Inertia.Back().ExecuteAsync(context);

        Assert.Equal(303, context.Response.StatusCode);
        Assert.Equal("/users/create", context.Response.Headers.Location);
    }

    [Fact]
    public async Task Back_WithoutReferer_UsesFallback()
    {
        var context = TestHttp.Context();

        await Inertia.Back("/home").ExecuteAsync(context);

        Assert.Equal(302, context.Response.StatusCode);
        Assert.Equal("/home", context.Response.Headers.Location);
    }

    [Fact]
    public async Task Back_WithErrorsAndFlash_AddsThemToInertiaContext()
    {
        var context = TestHttp.Context(method: "POST");

        await Inertia.Back()
            .WithErrors(new Dictionary<string, string> { ["name"] = "Required" })
            .WithError("email", "Invalid")
            .WithFlash("message", "Check the form")
            .ExecuteAsync(context);

        var data = context.Inertia().FlashData;
        Assert.Equal("Required", data.Errors["name"]);
        Assert.Equal("Invalid", data.Errors["email"]);
        Assert.Equal("Check the form", data.Flash["message"]);
    }

    [Fact]
    public async Task Back_WorksAsActionResult()
    {
        var context = TestHttp.Context();
        IActionResult result = Inertia.Back();

        await result.ExecuteResultAsync(new ActionContext(context, new RouteData(), new ActionDescriptor()));

        Assert.Equal("/", context.Response.Headers.Location);
    }
}
