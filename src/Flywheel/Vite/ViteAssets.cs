using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace Flywheel;

/// <summary>
/// Renders the <c>&lt;script&gt;</c> and <c>&lt;link&gt;</c> tags for Vite entry points: from the dev server
/// during development, from the build manifest in production.
/// </summary>
public sealed class ViteAssets
{
    private readonly ViteOptions _options;
    private readonly Lazy<Dictionary<string, ManifestChunk>> _manifest;

    /// <summary>Creates the asset renderer.</summary>
    public ViteAssets(ViteOptions options, IWebHostEnvironment environment)
    {
        _options = options;
        IsDevServer = options.UseDevServer ?? environment.IsDevelopment();
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        ManifestPath = Path.Combine(webRoot, options.BuildDirectory, ".vite", "manifest.json");
        _manifest = new(LoadManifest, LazyThreadSafetyMode.PublicationOnly);
    }

    /// <summary>Whether assets are served by the Vite dev server.</summary>
    public bool IsDevServer { get; }

    /// <summary>The location of the production build manifest.</summary>
    public string ManifestPath { get; }

    /// <summary>The URL of the Vite dev server, without a trailing slash.</summary>
    internal string DevServer => _options.DevServerUrl.TrimEnd('/');

    /// <summary>
    /// Renders the tags for the given entry points, or for <see cref="ViteOptions.Entries"/> when none are given.
    /// </summary>
    public string RenderTags(params string[] entries)
    {
        if (entries.Length == 0)
        {
            entries = _options.Entries;
        }

        if (entries.Length == 0)
        {
            throw new InvalidOperationException("No Vite entry point given. Pass one or configure ViteOptions.Entries.");
        }

        var tags = IsDevServer ? DevServerTags(entries) : ManifestTags(entries);
        return string.Join('\n', tags);
    }

    /// <summary>
    /// Renders the preamble <c>@vitejs/plugin-react</c> needs when the HTML is not served by Vite. Empty in production.
    /// </summary>
    public string RenderReactRefresh() => !IsDevServer ? "" : $$"""
        <script type="module">
          import RefreshRuntime from "{{DevServer}}/@react-refresh"
          RefreshRuntime.injectIntoGlobalHook(window)
          window.$RefreshReg$ = () => {}
          window.$RefreshSig$ = () => (type) => type
          window.__vite_plugin_react_preamble_installed__ = true
        </script>
        """;

    private IEnumerable<string> DevServerTags(string[] entries) =>
        entries.Prepend("@vite/client").Distinct().Select(entry => Script($"{DevServer}/{entry.TrimStart('/')}"));

    private List<string> ManifestTags(string[] entries)
    {
        var manifest = _manifest.Value;
        var styles = new List<string>();
        var preloads = new List<string>();
        var scripts = new List<string>();
        var visited = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in entries)
        {
            if (!manifest.TryGetValue(entry, out var chunk))
            {
                throw new InvalidOperationException($"Vite entry '{entry}' is not in the manifest at '{ManifestPath}'.");
            }

            if (!visited.Add(entry))
            {
                continue;
            }

            if (chunk.File.EndsWith(".css", StringComparison.OrdinalIgnoreCase))
            {
                styles.Add(chunk.File);
                continue;
            }

            styles.AddRange(chunk.Css);
            CollectImports(manifest, chunk, visited, styles, preloads);
            scripts.Add(chunk.File);
        }

        return
        [
            .. styles.Distinct().Select(file => $"<link rel=\"stylesheet\" href=\"{Url(file)}\" />"),
            .. preloads.Distinct().Select(file => $"<link rel=\"modulepreload\" href=\"{Url(file)}\" />"),
            .. scripts.Distinct().Select(file => Script(Url(file))),
        ];
    }

    private static void CollectImports(
        Dictionary<string, ManifestChunk> manifest, ManifestChunk chunk, HashSet<string> visited, List<string> styles, List<string> preloads)
    {
        foreach (var import in chunk.Imports)
        {
            if (!visited.Add(import) || !manifest.TryGetValue(import, out var imported))
            {
                continue;
            }

            preloads.Add(imported.File);
            styles.AddRange(imported.Css);
            CollectImports(manifest, imported, visited, styles, preloads);
        }
    }

    private string Url(string file) => $"/{_options.BuildDirectory.Trim('/')}/{file}";

    private static string Script(string src) => $"<script type=\"module\" src=\"{src}\"></script>";

    private Dictionary<string, ManifestChunk> LoadManifest()
    {
        if (!File.Exists(ManifestPath))
        {
            throw new InvalidOperationException(
                $"The Vite manifest '{ManifestPath}' does not exist. Run 'npm run build' to build the client side assets, " +
                "or use the Vite dev server (ViteOptions.UseDevServer).");
        }

        return JsonSerializer.Deserialize<Dictionary<string, ManifestChunk>>(File.ReadAllBytes(ManifestPath))
            ?? throw new InvalidOperationException($"The Vite manifest '{ManifestPath}' is empty.");
    }

    private sealed record ManifestChunk(
        [property: JsonPropertyName("file")] string File,
        [property: JsonPropertyName("imports")] string[]? ImportList,
        [property: JsonPropertyName("css")] string[]? CssList)
    {
        public string[] Imports => ImportList ?? [];
        public string[] Css => CssList ?? [];
    }
}
