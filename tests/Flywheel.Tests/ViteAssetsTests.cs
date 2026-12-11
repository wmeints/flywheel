namespace Flywheel.Tests;

public class ViteAssetsTests : IDisposable
{
    private const string Manifest = """
        {
          "src/main.tsx": {
            "file": "assets/main-abc.js",
            "src": "src/main.tsx",
            "isEntry": true,
            "imports": ["_vendor-1.js"],
            "dynamicImports": ["src/Pages/Lazy.tsx"],
            "css": ["assets/main-abc.css"]
          },
          "_vendor-1.js": {
            "file": "assets/vendor-1.js",
            "imports": ["_shared-2.js"],
            "css": ["assets/vendor-1.css"]
          },
          "_shared-2.js": { "file": "assets/shared-2.js", "css": ["assets/main-abc.css"] },
          "src/Pages/Lazy.tsx": { "file": "assets/Lazy-3.js", "isDynamicEntry": true },
          "src/app.css": { "file": "assets/app-4.css", "src": "src/app.css", "isEntry": true }
        }
        """;

    private readonly TempWebRoot _root = new();

    public void Dispose() => _root.Dispose();

    private ViteAssets Production(Action<ViteOptions>? configure = null)
    {
        _root.Write("wwwroot/build/.vite/manifest.json", Manifest);
        var options = new ViteOptions { UseDevServer = false };
        configure?.Invoke(options);
        return new ViteAssets(options, _root);
    }

    [Fact]
    public void DevServer_EmitsClientAndEntryScripts()
    {
        var vite = new ViteAssets(new ViteOptions { UseDevServer = true, DevServerUrl = "http://localhost:5173/" }, _root);

        Assert.True(vite.IsDevServer);
        Assert.Equal(
            "<script type=\"module\" src=\"http://localhost:5173/@vite/client\"></script>\n" +
            "<script type=\"module\" src=\"http://localhost:5173/src/main.tsx\"></script>",
            vite.RenderTags("src/main.tsx"));
    }

    [Fact]
    public void DevServer_IsUsedByDefaultInDevelopment()
    {
        using var development = new TempWebRoot("Development");

        Assert.True(new ViteAssets(new ViteOptions(), development).IsDevServer);
        Assert.False(new ViteAssets(new ViteOptions(), _root).IsDevServer);
    }

    [Fact]
    public void DevServer_ReactRefreshPreamble()
    {
        var vite = new ViteAssets(new ViteOptions { UseDevServer = true }, _root);

        var preamble = vite.RenderReactRefresh();

        Assert.Contains("import RefreshRuntime from \"http://localhost:5173/@react-refresh\"", preamble);
        Assert.Contains("__vite_plugin_react_preamble_installed__ = true", preamble);
    }

    [Fact]
    public void Production_ReactRefreshIsEmpty()
    {
        Assert.Equal("", Production().RenderReactRefresh());
    }

    [Fact]
    public void Production_EmitsCssPreloadsAndEntryScriptFromManifest()
    {
        var tags = Production().RenderTags("src/main.tsx");

        Assert.Equal(
            "<link rel=\"stylesheet\" href=\"/build/assets/main-abc.css\" />\n" +
            "<link rel=\"stylesheet\" href=\"/build/assets/vendor-1.css\" />\n" +
            "<link rel=\"modulepreload\" href=\"/build/assets/vendor-1.js\" />\n" +
            "<link rel=\"modulepreload\" href=\"/build/assets/shared-2.js\" />\n" +
            "<script type=\"module\" src=\"/build/assets/main-abc.js\"></script>",
            tags);
    }

    [Fact]
    public void Production_CssEntry_IsAStylesheet()
    {
        Assert.Equal("<link rel=\"stylesheet\" href=\"/build/assets/app-4.css\" />", Production().RenderTags("src/app.css"));
    }

    [Fact]
    public void Production_MultipleEntries_DoNotDuplicateTags()
    {
        var tags = Production().RenderTags("src/main.tsx", "src/main.tsx");

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(tags, "main-abc.js"));
    }

    [Fact]
    public void Production_CustomBuildDirectory()
    {
        _root.Write("wwwroot/dist/.vite/manifest.json", Manifest);
        var vite = new ViteAssets(new ViteOptions { UseDevServer = false, BuildDirectory = "dist" }, _root);

        Assert.Contains("src=\"/dist/assets/main-abc.js\"", vite.RenderTags("src/main.tsx"));
    }

    [Fact]
    public void NoEntriesGiven_UsesConfiguredEntries()
    {
        var vite = Production(o => o.Entries = ["src/app.css"]);

        Assert.Equal("<link rel=\"stylesheet\" href=\"/build/assets/app-4.css\" />", vite.RenderTags());
    }

    [Fact]
    public void Production_UnknownEntry_Throws()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Production().RenderTags("src/missing.ts"));

        Assert.Contains("src/missing.ts", error.Message);
    }

    [Fact]
    public void Production_MissingManifest_ThrowsHelpfulError()
    {
        var vite = new ViteAssets(new ViteOptions { UseDevServer = false }, _root);

        var error = Assert.Throws<InvalidOperationException>(() => vite.RenderTags("src/main.tsx"));

        Assert.Contains("npm run build", error.Message);
    }

    [Fact]
    public void ManifestPath_PointsIntoTheBuildDirectory()
    {
        var vite = Production();

        Assert.Equal(Path.Combine(_root.WebRootPath, "build", ".vite", "manifest.json"), vite.ManifestPath);
    }
}
