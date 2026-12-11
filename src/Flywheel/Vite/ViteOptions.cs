namespace Flywheel;

/// <summary>
/// Options for serving client side assets built with Vite.
/// </summary>
public sealed class ViteOptions
{
    /// <summary>The URL of the Vite dev server. Defaults to <c>http://localhost:5173</c>.</summary>
    public string DevServerUrl { get; set; } = "http://localhost:5173";

    /// <summary>
    /// Whether assets are loaded from the dev server (with hot module replacement) instead of the production
    /// build. Defaults to <c>true</c> in the Development environment.
    /// </summary>
    public bool? UseDevServer { get; set; }

    /// <summary>
    /// The folder under <c>wwwroot</c> Vite builds into, which is also the URL prefix of the assets.
    /// Must match <c>build.outDir</c> and <c>base</c> in <c>vite.config</c>. Defaults to <c>build</c>.
    /// </summary>
    public string BuildDirectory { get; set; } = "build";

    /// <summary>The entry points rendered when no entry is specified, e.g. <c>src/main.tsx</c>.</summary>
    public string[] Entries { get; set; } = [];
}
