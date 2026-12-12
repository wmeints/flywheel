using Flywheel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Configures the Inertia adapter. Returned by <see cref="InertiaServiceCollectionExtensions.AddInertia"/>.
/// </summary>
public sealed class InertiaBuilder
{
    internal InertiaBuilder(IServiceCollection services) => Services = services;

    /// <summary>The application's services.</summary>
    public IServiceCollection Services { get; }

    /// <summary>Registers a provider of props shared with every page.</summary>
    public InertiaBuilder AddSharedProps<TProvider>() where TProvider : class, ISharedPropsProvider
    {
        Services.AddScoped<ISharedPropsProvider, TProvider>();
        return this;
    }

    /// <summary>
    /// Renders the root document with a Razor view (<see cref="InertiaOptions.RootView"/>, by default
    /// <c>Views/Shared/App.cshtml</c>). Registers the Razor view engine, so it also works in apps that only use
    /// minimal APIs. Add <c>@addTagHelper *, Flywheel</c> to <c>_ViewImports.cshtml</c> for the tag helpers.
    /// </summary>
    public InertiaBuilder AddRazorRootView()
    {
        Services.AddMvcCore().AddRazorViewEngine();
        Services.Replace(ServiceDescriptor.Singleton<IRootViewRenderer, RazorRootViewRenderer>());
        return this;
    }

    /// <summary>
    /// Renders the root document from an HTML template file (relative to the content root) with
    /// <c>{{ inertia }}</c>, <c>{{ vite }}</c> and <c>{{ viewData.key }}</c> placeholders. Needs no MVC.
    /// </summary>
    public InertiaBuilder AddHtmlRootTemplate(string path)
    {
        Services.Replace(ServiceDescriptor.Singleton<IRootViewRenderer>(sp =>
        {
            var environment = sp.GetRequiredService<IHostEnvironment>();
            var template = File.ReadAllText(Path.Combine(environment.ContentRootPath, path));
            return new HtmlTemplateRootViewRenderer(
                template, sp.GetRequiredService<IOptions<InertiaOptions>>(), sp.GetService<ViteAssets>());
        }));
        return this;
    }

    /// <summary>
    /// Serves client side assets built with Vite: from the dev server in development, from the build manifest
    /// in production. In production the asset version is a hash of the manifest, so clients reload after a deploy.
    /// In development the dev server is started with the app unless it already runs
    /// (see <see cref="ViteOptions.StartDevServer"/>).
    /// </summary>
    public InertiaBuilder AddVite(Action<ViteOptions>? configure = null)
    {
        var options = Services.AddOptions<ViteOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        Services.TryAddSingleton(sp => new ViteAssets(
            sp.GetRequiredService<IOptions<ViteOptions>>().Value, sp.GetRequiredService<IWebHostEnvironment>()));
        Services.Replace(ServiceDescriptor.Singleton<IVersionProvider>(sp =>
        {
            var vite = sp.GetRequiredService<ViteAssets>();
            return vite.IsDevServer
                ? new StaticVersionProvider(sp.GetRequiredService<IOptions<InertiaOptions>>())
                : new FileHashVersionProvider(vite.ManifestPath);
        }));
        Services.AddHostedService<ViteDevServer>();
        return this;
    }

    /// <summary>
    /// Renders the first visit to a page on the server with Node.js, like Inertia's server-side rendering in
    /// Laravel. The client side app needs the <c>@inertiajs/vite</c> plugin and an SSR build
    /// (<c>vite build --ssr</c>):
    /// <list type="bullet">
    /// <item>With the Vite dev server, pages are rendered by the dev server itself, with hot reloading.</item>
    /// <item>Otherwise the SSR bundle (<see cref="SsrOptions.BundlePath"/>) is started with <c>node</c> when the
    /// app starts (<see cref="SsrOptions.StartServer"/>), and pages are rendered at <see cref="SsrOptions.Url"/>.</item>
    /// </list>
    /// When rendering fails the page is rendered on the client. Put <c>&lt;inertia-head /&gt;</c> (or
    /// <c>{{ inertia-head }}</c>) in the root view's <c>&lt;head&gt;</c> for the title and meta tags.
    /// </summary>
    public InertiaBuilder WithSsr(Action<SsrOptions>? configure = null)
    {
        var options = Services.AddOptions<SsrOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        // A render per first visit: keep the HTTP client quiet, failures are logged by the gateway.
        Services.AddHttpClient(HttpSsrGateway.HttpClientName).RemoveAllLoggers();
        Services.Replace(ServiceDescriptor.Singleton<ISsrGateway>(sp => new HttpSsrGateway(
            sp.GetRequiredService<IHttpClientFactory>(),
            sp.GetRequiredService<IOptions<SsrOptions>>(),
            sp.GetRequiredService<IOptions<InertiaOptions>>(),
            sp.GetRequiredService<IHostEnvironment>(),
            sp.GetRequiredService<ILogger<HttpSsrGateway>>(),
            sp.GetService<ViteAssets>())));
        Services.AddHostedService<SsrServer>();
        return this;
    }

    /// <summary>
    /// Uses pnpm instead of npm in development: the dev server is started with <c>pnpm run dev</c> and missing
    /// dependencies are installed with <c>pnpm install</c>. Overrides <see cref="ViteOptions.DevServerCommand"/>
    /// and <see cref="ViteOptions.InstallCommand"/>, wherever they are set. Use together with <see cref="AddVite"/>.
    /// </summary>
    public InertiaBuilder WithPnpm()
    {
        Services.PostConfigure<ViteOptions>(options =>
        {
            options.DevServerCommand = "pnpm run dev";
            options.InstallCommand = "pnpm install";
        });
        return this;
    }
}
