using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class ServiceRegistrationTests
{
    private sealed class UserProvider : ISharedPropsProvider
    {
        public ValueTask<object?> GetSharedPropsAsync(HttpContext context) => ValueTask.FromResult<object?>(null);
    }

    [Fact]
    public void AddInertia_RegistersCoreServices()
    {
        var services = new ServiceCollection();
        services.AddInertia(o => o.RootView = "Shell");
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.Equal("Shell", provider.GetRequiredService<IOptions<InertiaOptions>>().Value.RootView);
        Assert.IsType<StaticVersionProvider>(provider.GetRequiredService<IVersionProvider>());
        Assert.IsType<SessionFlashStore>(provider.GetRequiredService<IFlashStore>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPageFactory>());
    }

    [Fact]
    public void AddSharedProps_RegistersProvider()
    {
        var services = new ServiceCollection();
        services.AddInertia().AddSharedProps<UserProvider>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<UserProvider>(Assert.Single(scope.ServiceProvider.GetServices<ISharedPropsProvider>()));
    }

    [Fact]
    public void CustomServices_RegisteredBefore_AreKept()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IVersionProvider>(new FileHashVersionProvider("x"));
        services.AddInertia();
        using var provider = services.BuildServiceProvider();

        Assert.IsType<FileHashVersionProvider>(provider.GetRequiredService<IVersionProvider>());
    }
}

public class BuilderRegistrationTests : IDisposable
{
    private readonly TempWebRoot _root = new();

    public void Dispose() => _root.Dispose();

    private ServiceProvider Build(Action<InertiaBuilder> configure)
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>(_root);
        services.AddSingleton<Microsoft.Extensions.Hosting.IHostEnvironment>(_root);
        services.AddLogging();
        configure(services.AddInertia());
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddHtmlRootTemplate_ReadsTemplateRelativeToContentRoot()
    {
        _root.Write("Pages/app.html", "{{ inertia }}");
        using var provider = Build(b => b.AddHtmlRootTemplate("Pages/app.html"));

        Assert.IsType<HtmlTemplateRootViewRenderer>(provider.GetRequiredService<IRootViewRenderer>());
    }

    [Fact]
    public void AddRazorRootView_RegistersRazorRenderer()
    {
        using var provider = Build(b => b.AddRazorRootView());

        Assert.IsType<RazorRootViewRenderer>(provider.GetRequiredService<IRootViewRenderer>());
    }

    [Fact]
    public void AddVite_RegistersAssetsAndManifestVersion()
    {
        _root.Write("wwwroot/build/.vite/manifest.json", "{}");
        using var provider = Build(b => b.AddVite(o => o.UseDevServer = false));

        Assert.False(provider.GetRequiredService<ViteAssets>().IsDevServer);
        Assert.Matches("^[0-9a-f]{16}$", provider.GetRequiredService<IVersionProvider>().GetVersion());
    }

    [Fact]
    public void AddVite_UsesNpmByDefault()
    {
        using var provider = Build(b => b.AddVite());
        var options = provider.GetRequiredService<IOptions<ViteOptions>>().Value;

        Assert.Equal("npm run dev", options.DevServerCommand);
        Assert.Equal("npm install", options.InstallCommand);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithPnpm_UsesPnpmCommands_InAnyOrder(bool pnpmFirst)
    {
        static void Vite(ViteOptions o) => o.DevServerCommand = "npm run start";
        using var provider = Build(b =>
        {
            if (pnpmFirst)
            {
                b.WithPnpm().AddVite(Vite);
            }
            else
            {
                b.AddVite(Vite).WithPnpm();
            }
        });
        var options = provider.GetRequiredService<IOptions<ViteOptions>>().Value;

        Assert.Equal("pnpm run dev", options.DevServerCommand);
        Assert.Equal("pnpm install", options.InstallCommand);
    }

    [Fact]
    public void AddVite_DevServer_KeepsStaticVersion()
    {
        using var provider = Build(b => b.AddVite(o => o.UseDevServer = true));

        Assert.IsType<StaticVersionProvider>(provider.GetRequiredService<IVersionProvider>());
    }
}
