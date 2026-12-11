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

    /// <summary>
    /// Whether to start the Vite dev server when the app starts, so <c>dotnet run</c> is enough during
    /// development. Only applies when the dev server is used (<see cref="UseDevServer"/>) and nothing listens at
    /// <see cref="DevServerUrl"/> yet. The process is stopped with the app. Defaults to <c>true</c>.
    /// </summary>
    public bool StartDevServer { get; set; } = true;

    /// <summary>
    /// The folder with <c>package.json</c> and <c>vite.config</c>, relative to the content root.
    /// Defaults to the content root itself.
    /// </summary>
    public string ProjectDirectory { get; set; } = "";

    /// <summary>The command that starts the dev server, run in <see cref="ProjectDirectory"/>. Defaults to <c>npm run dev</c>.</summary>
    public string DevServerCommand { get; set; } = "npm run dev";

    /// <summary>
    /// The command that installs the client dependencies before the dev server is started, when there is no
    /// <c>node_modules</c> folder yet. Defaults to <c>npm install</c>; <c>null</c> skips it.
    /// </summary>
    public string? InstallCommand { get; set; } = "npm install";

    /// <summary>How long app startup waits for the dev server to listen. Defaults to 30 seconds.</summary>
    public TimeSpan DevServerStartTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
