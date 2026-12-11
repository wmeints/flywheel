using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class HtmlTemplateRootViewRendererTests : IDisposable
{
    private readonly TempWebRoot _root = new();
    private static readonly PageObject Page = new() { Component = "Home", Props = new Dictionary<string, object?>(), Url = "/" };

    public void Dispose() => _root.Dispose();

    private static HtmlTemplateRootViewRenderer Renderer(string template, ViteAssets? vite = null) =>
        new(template, Options.Create(new InertiaOptions()), vite);

    private static async Task<string> Render(HtmlTemplateRootViewRenderer renderer, Dictionary<string, object?>? viewData = null)
    {
        var context = TestHttp.Context();
        await renderer.RenderAsync(context, Page, viewData ?? []);
        Assert.Equal("text/html; charset=utf-8", context.Response.ContentType);
        return context.Response.Body();
    }

    [Fact]
    public async Task ReplacesInertiaPlaceholder()
    {
        var html = await Render(Renderer("<body>{{ inertia }}</body>"));

        Assert.StartsWith("<body><script data-page=\"app\" type=\"application/json\">", html);
        Assert.EndsWith("<div id=\"app\"></div></body>", html);
    }

    [Fact]
    public async Task ReplacesVitePlaceholders()
    {
        var vite = new ViteAssets(new ViteOptions { UseDevServer = true, Entries = ["src/main.ts"] }, _root);

        var html = await Render(Renderer("{{vite}}|{{ vite:src/other.ts }}|{{ vite-react-refresh }}", vite));

        var parts = html.Split('|');
        Assert.Contains("src=\"http://localhost:5173/src/main.ts\"", parts[0]);
        Assert.Contains("src=\"http://localhost:5173/src/other.ts\"", parts[1]);
        Assert.Contains("@react-refresh", parts[2]);
    }

    [Fact]
    public async Task ReplacesViewDataPlaceholders_HtmlEncoded()
    {
        var html = await Render(Renderer("<title>{{ viewData.title }}</title>{{ viewData.missing }}"),
            new() { ["title"] = "Tom & Jerry <3" });

        Assert.Equal("<title>Tom &amp; Jerry &lt;3</title>", html);
    }

    [Fact]
    public async Task VitePlaceholderWithoutVite_Throws()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Render(Renderer("{{ vite }}")));

        Assert.Contains("AddVite", error.Message);
    }

    [Fact]
    public async Task UnknownPlaceholder_Throws()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Render(Renderer("{{ nope }}")));

        Assert.Contains("nope", error.Message);
    }
}
