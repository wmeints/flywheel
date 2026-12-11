extern alias react;
extern alias vue;
extern alias svelte;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Flywheel.Samples.Tests;

public sealed class ReactSampleTests(WebApplicationFactory<react::Program> factory)
    : SampleTests<react::Program>(factory, "React", "src/main.tsx", reactRefresh: true);

public sealed class VueSampleTests(WebApplicationFactory<vue::Program> factory)
    : SampleTests<vue::Program>(factory, "Vue", "src/main.ts", reactRefresh: false);

public sealed class SvelteSampleTests(WebApplicationFactory<svelte::Program> factory)
    : SampleTests<svelte::Program>(factory, "Svelte", "src/main.ts", reactRefresh: false);

/// <summary>
/// Smoke tests that run against each sample app in memory (Development environment, so assets point at the
/// Vite dev server and no frontend build is needed).
/// </summary>
public abstract partial class SampleTests<TEntryPoint>(
    WebApplicationFactory<TEntryPoint> factory, string frontend, string entry, bool reactRefresh)
    : IClassFixture<WebApplicationFactory<TEntryPoint>>
    where TEntryPoint : class
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static HttpRequestMessage Inertia(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add(InertiaHeaders.Inertia, "true");
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private async Task<JsonElement> Page(HttpClient client, HttpRequestMessage request)
    {
        var response = await client.SendAsync(request, _ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(_ct));
        return json.RootElement.Clone();
    }

    [Fact]
    public async Task FirstVisit_RendersRootDocumentWithViteDevServerAssets()
    {
        var html = await Client().GetStringAsync("/", _ct);

        Assert.Contains($"<title>Home · Flywheel + {frontend}</title>", html);
        Assert.Contains("<script type=\"module\" src=\"http://localhost:5173/@vite/client\"></script>", html);
        Assert.Contains($"<script type=\"module\" src=\"http://localhost:5173/{entry}\"></script>", html);
        Assert.Equal(reactRefresh, html.Contains("/@react-refresh"));

        using var page = JsonDocument.Parse(PageJson().Match(html).Groups[1].Value);
        Assert.Equal("Home", page.RootElement.GetProperty("component").GetString());
        Assert.Equal(frontend, page.RootElement.GetProperty("props").GetProperty("app").GetProperty("frontend").GetString());
        Assert.Equal("stats", page.RootElement.GetProperty("deferredProps").GetProperty("default")[0].GetString());
    }

    [Fact]
    public async Task DeferredStats_LoadWithPartialReload()
    {
        var request = Inertia(HttpMethod.Get, "/");
        request.Headers.Add(InertiaHeaders.PartialComponent, "Home");
        request.Headers.Add(InertiaHeaders.PartialData, "stats");

        var page = await Page(Client(), request);

        Assert.True(page.GetProperty("props").GetProperty("stats").GetProperty("total").GetInt32() >= 0);
        Assert.False(page.GetProperty("props").TryGetProperty("serverTime", out _));
    }

    [Fact]
    public async Task TodoForm_RoundTrip()
    {
        var client = Client();

        var invalid = Inertia(HttpMethod.Post, "/todos", new { title = "" });
        invalid.Headers.Referrer = new Uri(client.BaseAddress!, "/todos");
        var back = await client.SendAsync(invalid, _ct);
        Assert.Equal(HttpStatusCode.SeeOther, back.StatusCode);

        var withErrors = await Page(client, Inertia(HttpMethod.Get, "/todos"));
        Assert.Equal("Please enter a title.", withErrors.GetProperty("props").GetProperty("errors").GetProperty("title").GetString());

        var created = await client.SendAsync(Inertia(HttpMethod.Post, "/todos", new { title = $"Test {frontend}" }), _ct);
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);

        var page = await Page(client, Inertia(HttpMethod.Get, "/todos"));
        Assert.Equal($"Added \"Test {frontend}\".", page.GetProperty("flash").GetProperty("success").GetString());
        var todo = page.GetProperty("props").GetProperty("todos").EnumerateArray()
            .Single(t => t.GetProperty("title").GetString() == $"Test {frontend}");
        var id = todo.GetProperty("id").GetInt32();

        var toggled = await client.SendAsync(Inertia(HttpMethod.Put, $"/todos/{id}/toggle"), _ct);
        Assert.Equal(HttpStatusCode.SeeOther, toggled.StatusCode);

        var deleted = await client.SendAsync(Inertia(HttpMethod.Delete, $"/todos/{id}"), _ct);
        Assert.Equal(HttpStatusCode.SeeOther, deleted.StatusCode);
    }

    [GeneratedRegex("<script data-page=\"app\" type=\"application/json\">(.*?)</script>")]
    private static partial Regex PageJson();
}
