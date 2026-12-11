using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Flywheel.Tests;

public class InertiaMiddlewareTests
{
    private static DefaultHttpContext Context(string method = "GET", string? clientVersion = "v1", bool inertia = true, FakeSession? session = null)
    {
        var context = TestHttp.Context(inertia: inertia, method: method, path: "/users");
        context.Request.QueryString = new QueryString("?page=2");
        if (clientVersion is not null)
        {
            context.Request.Headers[InertiaHeaders.Version] = clientVersion;
        }

        return FakeSession.AttachTo(context, session);
    }

    private static async Task<bool> Invoke(HttpContext context, RequestDelegate? endpoint = null)
    {
        var called = false;
        var middleware = new InertiaMiddleware(ctx =>
        {
            called = true;
            return endpoint?.Invoke(ctx) ?? Task.CompletedTask;
        });

        await middleware.InvokeAsync(context, context.RequestServices.GetRequiredService<IVersionProvider>(),
            context.RequestServices.GetRequiredService<IFlashStore>());
        return called;
    }

    [Fact]
    public async Task StaleVersionOnGet_Returns409WithCurrentUrl()
    {
        var context = Context(clientVersion: "old");

        var called = await Invoke(context);

        Assert.False(called);
        Assert.Equal(409, context.Response.StatusCode);
        Assert.Equal("/users?page=2", context.Response.Headers[InertiaHeaders.Location]);
    }

    [Fact]
    public async Task MissingClientVersion_WhenServerHasOne_IsStale()
    {
        var context = Context(clientVersion: null);

        Assert.False(await Invoke(context));
        Assert.Equal(409, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "old", true)]
    [InlineData("GET", "v1", true)]
    public async Task OtherRequests_ReachTheEndpoint(string method, string version, bool inertia)
    {
        Assert.True(await Invoke(Context(method, version, inertia)));
    }

    [Fact]
    public async Task NonInertiaRequest_IgnoresVersion()
    {
        Assert.True(await Invoke(Context(clientVersion: "old", inertia: false)));
    }

    [Theory]
    [InlineData("PUT", 303)]
    [InlineData("PATCH", 303)]
    [InlineData("DELETE", 303)]
    [InlineData("POST", 302)]
    public async Task RedirectsAfterInertiaWrites_Become303(string method, int expected)
    {
        var context = Context(method);

        await Invoke(context, ctx =>
        {
            ctx.Response.Redirect("/users");
            return Task.CompletedTask;
        });

        Assert.Equal(expected, context.Response.StatusCode);
    }

    [Fact]
    public async Task RedirectsOfNonInertiaRequests_AreLeftAlone()
    {
        var context = Context("PUT", inertia: false);

        await Invoke(context, ctx =>
        {
            ctx.Response.Redirect("/users");
            return Task.CompletedTask;
        });

        Assert.Equal(302, context.Response.StatusCode);
    }

    [Fact]
    public async Task FlashAndErrors_SurviveARedirect_AndAreConsumedByTheNextPage()
    {
        var session = new FakeSession();

        await Invoke(Context("POST", session: session), ctx =>
        {
            ctx.Inertia().Flash("message", "Saved").WithError("name", "Required");
            ctx.Response.Redirect("/users");
            return Task.CompletedTask;
        });

        var next = Context(session: session);
        await Invoke(next, ctx => Inertia.Render("Users/Index").ExecuteAsync(ctx));
        var body = next.Response.Body();
        Assert.Contains("\"flash\":{\"message\":\"Saved\"}", body);
        Assert.Contains("\"errors\":{\"name\":\"Required\"}", body);

        var third = Context(session: session);
        await Invoke(third, ctx => Inertia.Render("Users/Index").ExecuteAsync(ctx));
        Assert.DoesNotContain("Saved", third.Response.Body());
    }

    [Fact]
    public async Task StoredFlash_IsNotConsumedByRequestsThatDoNotRenderAPage()
    {
        var session = new FakeSession();
        await Invoke(Context("POST", session: session), ctx =>
        {
            ctx.Inertia().Flash("message", "Saved");
            ctx.Response.Redirect("/users");
            return Task.CompletedTask;
        });

        await Invoke(Context(inertia: false, session: session), ctx => ctx.Response.WriteAsync("{}"));
        await Invoke(Context(clientVersion: "old", session: session));

        var page = Context(session: session);
        await Invoke(page, ctx => Inertia.Render("Users/Index").ExecuteAsync(ctx));
        Assert.Contains("Saved", page.Response.Body());
    }

    [Fact]
    public async Task ChainedRedirects_KeepEarlierFlashData()
    {
        var session = new FakeSession();
        await Invoke(Context("POST", session: session), ctx =>
        {
            ctx.Inertia().Flash("first", 1);
            ctx.Response.Redirect("/a");
            return Task.CompletedTask;
        });
        await Invoke(Context(session: session), ctx =>
        {
            ctx.Inertia().Flash("second", 2);
            ctx.Response.Redirect("/b");
            return Task.CompletedTask;
        });

        var page = Context(session: session);
        await Invoke(page, ctx => Inertia.Render("Home").ExecuteAsync(ctx));
        var body = page.Response.Body();
        Assert.Contains("\"first\":1", body);
        Assert.Contains("\"second\":2", body);
    }
}
