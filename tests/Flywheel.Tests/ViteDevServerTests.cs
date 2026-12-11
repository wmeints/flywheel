using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class ViteDevServerTests : IDisposable
{
    private readonly TempWebRoot _root = new("Development");
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public ViteDevServerTests() => _root.Write("package.json", "{}");

    public void Dispose() => _root.Dispose();

    private string Marker(string name) => Path.Combine(_root.ContentRootPath, name);

    private ViteDevServer Create(Action<ViteOptions> configure)
    {
        var options = new ViteOptions
        {
            DevServerUrl = $"http://127.0.0.1:{FreePort()}",
            InstallCommand = "echo x > installed",
            DevServerCommand = "echo x > started",
            DevServerStartTimeout = TimeSpan.FromSeconds(10),
        };
        configure(options);
        return new ViteDevServer(new ViteAssets(options, _root), Options.Create(options), _root, NullLogger<ViteDevServer>.Instance);
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    [Fact]
    public async Task StartsDevServer_AfterInstallingMissingDependencies()
    {
        using var server = Create(_ => { });
        await server.StartAsync(_ct);
        await server.StopAsync(_ct);

        Assert.True(File.Exists(Marker("installed")));
        Assert.True(File.Exists(Marker("started")));
    }

    [Fact]
    public async Task SkipsInstall_WhenDependenciesArePresent()
    {
        Directory.CreateDirectory(Marker("node_modules"));
        using var server = Create(_ => { });
        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker("installed")));
        Assert.True(File.Exists(Marker("started")));
    }

    [Fact]
    public async Task DoesNothing_WhenNotUsingTheDevServer()
    {
        using var server = Create(o => o.UseDevServer = false);
        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker("started")));
    }

    [Fact]
    public async Task DoesNothing_WhenDisabled()
    {
        using var server = Create(o => o.StartDevServer = false);
        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker("started")));
    }

    [Fact]
    public async Task ReusesDevServer_ThatIsAlreadyRunning()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using var server = Create(o => o.DevServerUrl = $"http://127.0.0.1:{port}");
            await server.StartAsync(_ct);

            Assert.False(File.Exists(Marker("started")));
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task DoesNothing_WithoutPackageJson()
    {
        File.Delete(Marker("package.json"));
        using var server = Create(_ => { });
        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker("installed")));
        Assert.False(File.Exists(Marker("started")));
    }

    [Fact]
    public async Task StopsDevServer_WhenTheAppStops()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Uses a POSIX shell.");
        Directory.CreateDirectory(Marker("node_modules"));
        using var server = Create(o =>
        {
            o.DevServerCommand = "echo $$ > started; sleep 60";
            o.DevServerStartTimeout = TimeSpan.FromMilliseconds(500);
        });

        await server.StartAsync(_ct);
        var pid = int.Parse(File.ReadAllText(Marker("started")).Trim());
        await server.StopAsync(_ct);

        var exited = false;
        for (var i = 0; i < 50 && !exited; i++)
        {
            try
            {
                using var process = System.Diagnostics.Process.GetProcessById(pid);
                exited = process.HasExited;
            }
            catch (ArgumentException)
            {
                exited = true;
            }

            if (!exited)
            {
                await Task.Delay(100, _ct);
            }
        }

        Assert.True(exited);
    }
}
