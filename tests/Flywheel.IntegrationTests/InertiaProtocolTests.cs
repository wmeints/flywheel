using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Flywheel.IntegrationTests.Hosts;

namespace Flywheel.IntegrationTests;

/// <summary>
/// Drives the protocol end to end against both a minimal API host and an MVC host.
/// </summary>
public partial class InertiaProtocolTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public static TheoryData<HostKind> Hosts => [HostKind.MinimalApi, HostKind.Mvc];

    private async Task<JsonElement> Json(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(_ct));
        return document.RootElement.Clone();
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task FirstVisit_ReturnsHtmlWithEmbeddedPage(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var response = await app.Client.GetAsync("/users", _ct);
        var html = await response.Content.ReadAsStringAsync(_ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<title>Users (" + (kind == HostKind.Mvc ? "razor" : "template") + ")</title>", html);
        Assert.Contains("<div id=\"app\"></div>", html);

        var json = PageJson().Match(html).Groups[1].Value;
        using var page = JsonDocument.Parse(json);
        Assert.Equal("Users/Index", page.RootElement.GetProperty("component").GetString());
        Assert.Equal("Ada", page.RootElement.GetProperty("props").GetProperty("users")[0].GetProperty("name").GetString());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task InertiaVisit_ReturnsPageObject(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var response = await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/users?page=1"), _ct);
        var page = await Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("true", response.Headers.GetValues(InertiaHeaders.Inertia).Single());
        Assert.Contains(InertiaHeaders.Inertia, response.Headers.Vary);
        Assert.Equal("Users/Index", page.GetProperty("component").GetString());
        Assert.Equal("/users?page=1", page.GetProperty("url").GetString());
        Assert.Equal(TestApp.Version, page.GetProperty("version").GetString());

        var props = page.GetProperty("props");
        Assert.Equal("Flywheel", props.GetProperty("appName").GetString());
        Assert.Equal("/users", props.GetProperty("requestPath").GetString());
        Assert.Equal(JsonValueKind.Object, props.GetProperty("errors").ValueKind);
        Assert.False(props.TryGetProperty("filters", out _), "optional props are not sent on a full visit");
        Assert.False(props.TryGetProperty("stats", out _), "deferred props are not sent on a full visit");
        Assert.Equal("stats", page.GetProperty("deferredProps").GetProperty("default")[0].GetString());
        Assert.Equal("posts", page.GetProperty("mergeProps")[0].GetString());
        Assert.Equal("posts.id", page.GetProperty("matchPropsOn")[0].GetString());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task StaleAssetVersion_ForcesFullReload(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var response = await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/users", version: "old"), _ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("/users", response.Headers.GetValues(InertiaHeaders.Location).Single());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task PartialReload_LoadsDeferredAndOptionalProps(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);
        var request = TestApp.InertiaRequest(HttpMethod.Get, "/users");
        request.Headers.Add(InertiaHeaders.PartialComponent, "Users/Index");
        request.Headers.Add(InertiaHeaders.PartialData, "stats,filters");

        var page = await Json(await app.Client.SendAsync(request, _ct));
        var props = page.GetProperty("props");

        Assert.Equal(["errors", "filters", "stats"], props.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(1, props.GetProperty("stats").GetProperty("total").GetInt32());
        Assert.False(page.TryGetProperty("deferredProps", out _));
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task InvalidForm_RedirectsBackWithErrors_ThatShowUpOnTheNextPage(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);
        var post = TestApp.InertiaRequest(HttpMethod.Post, "/users", new { name = "" });
        post.Headers.Referrer = new Uri("/users", UriKind.Relative);

        var redirect = await app.Client.SendAsync(post, _ct);

        Assert.Equal(HttpStatusCode.SeeOther, redirect.StatusCode);
        Assert.Equal("/users", redirect.Headers.Location?.OriginalString);

        var page = await Json(await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/users"), _ct));
        Assert.Equal("Name is required.", page.GetProperty("props").GetProperty("errors").GetProperty("name").GetString());

        var again = await Json(await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/users"), _ct));
        Assert.Empty(again.GetProperty("props").GetProperty("errors").EnumerateObject());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task ErrorBag_ScopesErrors(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);
        var post = TestApp.InertiaRequest(HttpMethod.Post, "/users", new { name = "" });
        post.Headers.Add(InertiaHeaders.ErrorBag, "createUser");
        await app.Client.SendAsync(post, _ct);

        var get = TestApp.InertiaRequest(HttpMethod.Get, "/users");
        get.Headers.Add(InertiaHeaders.ErrorBag, "createUser");
        var page = await Json(await app.Client.SendAsync(get, _ct));

        Assert.Equal("Name is required.",
            page.GetProperty("props").GetProperty("errors").GetProperty("createUser").GetProperty("name").GetString());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task ValidForm_FlashesMessage(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var redirect = await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Post, "/users", new { name = "Grace" }), _ct);
        var page = await Json(await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/users"), _ct));

        Assert.Equal(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.Equal("Created Grace", page.GetProperty("flash").GetProperty("message").GetString());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task RedirectAfterPut_Becomes303(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var response = await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Put, "/users/1"), _ct);

        Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode);
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task ExternalRedirect_Uses409WithLocation(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var response = await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/external"), _ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("https://example.com/", response.Headers.GetValues(InertiaHeaders.Location).Single());
    }

    [Theory, MemberData(nameof(Hosts))]
    public async Task HistoryEncryption_PerResult(HostKind kind)
    {
        await using var app = await TestApp.StartAsync(kind);

        var page = await Json(await app.Client.SendAsync(TestApp.InertiaRequest(HttpMethod.Get, "/secure"), _ct));

        Assert.True(page.GetProperty("encryptHistory").GetBoolean());
    }

    [GeneratedRegex("<script data-page=\"app\" type=\"application/json\">(.*?)</script>")]
    private static partial Regex PageJson();
}
