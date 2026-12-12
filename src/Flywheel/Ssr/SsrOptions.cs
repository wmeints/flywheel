using System.Text.RegularExpressions;

namespace Flywheel;

/// <summary>
/// Options for server-side rendering. The first visit to a page is rendered to HTML by a Node.js process
/// running the app's SSR bundle, so the browser shows content before the JavaScript has loaded. When rendering
/// fails the page falls back to client side rendering.
/// </summary>
public sealed class SsrOptions
{
    private readonly List<string> _excludedPaths = [];
    private Regex? _excluded;

    /// <summary>Whether pages are rendered on the server. Defaults to <c>true</c> once SSR is added.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The URL of the Inertia SSR server (<c>createServer</c> from <c>@inertiajs/*/server</c>). Defaults to
    /// <c>http://127.0.0.1:13714</c>, the port the server listens on unless configured otherwise. Pages are posted
    /// to <c>{Url}/render</c>. Not used while assets come from the Vite dev server: the <c>@inertiajs/vite</c>
    /// plugin renders pages in the dev server itself.
    /// </summary>
    public string Url { get; set; } = "http://127.0.0.1:13714";

    /// <summary>
    /// The SSR bundle built by <c>vite build --ssr</c>, relative to the content root. Defaults to
    /// <c>ssr/ssr.mjs</c>.
    /// </summary>
    public string BundlePath { get; set; } = Path.Combine("ssr", "ssr.mjs");

    /// <summary>
    /// Whether to skip server-side rendering when <see cref="BundlePath"/> does not exist. Defaults to
    /// <c>true</c>. Turn it off when the SSR server runs elsewhere (another container) and the bundle is not
    /// deployed with the app.
    /// </summary>
    public bool EnsureBundleExists { get; set; } = true;

    /// <summary>
    /// Whether to start the SSR server (<c>node {BundlePath}</c>) when the app starts and stop it with the app.
    /// A server still listening at <see cref="Url"/>, for example one left behind by a crashed app, is asked to
    /// shut down first so the current bundle is used. Turn it off when the SSR server is run separately, for
    /// example by a process manager or as a sidecar container. Defaults to <c>true</c>.
    /// </summary>
    public bool StartServer { get; set; } = true;

    /// <summary>The command that runs the SSR bundle, followed by its path. Defaults to <c>node</c>.</summary>
    public string NodeCommand { get; set; } = "node";

    /// <summary>How long app startup waits for the SSR server to listen. Defaults to 30 seconds.</summary>
    public TimeSpan StartTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long to wait for a page to be rendered before falling back to client side rendering. Defaults to 5 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Whether a failed render throws instead of falling back to client side rendering. Useful in tests;
    /// leave it off in production. Defaults to <c>false</c>.
    /// </summary>
    public bool ThrowOnError { get; set; }

    /// <summary>Request paths rendered on the client only. See <see cref="ExcludePaths"/>.</summary>
    public IReadOnlyList<string> ExcludedPaths => _excludedPaths;

    /// <summary>
    /// Renders pages under these paths on the client only, for example <c>admin/*</c> or <c>/dashboard</c>.
    /// <c>*</c> matches any characters, slashes included; a leading slash is optional.
    /// </summary>
    public SsrOptions ExcludePaths(params string[] patterns)
    {
        _excludedPaths.AddRange(patterns);
        _excluded = null;
        return this;
    }

    /// <summary>Whether <paramref name="path"/> matches one of <see cref="ExcludedPaths"/>.</summary>
    internal bool IsExcluded(string path)
    {
        if (_excludedPaths.Count == 0)
        {
            return false;
        }

        _excluded ??= new Regex(
            "^(?:" + string.Join('|', _excludedPaths.Select(p => Regex.Escape(p.Trim('/')).Replace(@"\*", ".*", StringComparison.Ordinal))) + ")$",
            RegexOptions.CultureInvariant);
        return _excluded.IsMatch(path.Trim('/'));
    }
}
