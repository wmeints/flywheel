using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

/// <summary>Runs a stand-in for the Inertia SSR bundle with the real <c>node</c>.</summary>
public class SsrServerTests : IDisposable
{
    // Listens like createServer from @inertiajs/core/server: answers /render and exits on /shutdown.
    private const string Bundle = """
        import { createServer } from 'node:http'
        import { writeFileSync } from 'node:fs'
        writeFileSync('started', String(process.pid))
        createServer((req, res) => {
          if (req.url === '/shutdown') { res.end(); process.exit() }
          res.setHeader('Content-Type', 'application/json')
          res.end(JSON.stringify({ head: [], body: '<div data-server-rendered="true" id="app"></div>' }))
        }).listen({ port: Number(process.env.SSR_TEST_PORT), host: '127.0.0.1' })
        """;

    private readonly TempWebRoot _root = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly int _port = FreePort();

    public SsrServerTests() => _root.Write("ssr/ssr.mjs", Bundle);

    public void Dispose() => _root.Dispose();

    private string Marker => Path.Combine(_root.ContentRootPath, "started");

    private SsrServer Create(Action<SsrOptions>? configure = null, ViteAssets? vite = null)
    {
        var options = new SsrOptions
        {
            Url = $"http://127.0.0.1:{_port}",
            NodeCommand = OperatingSystem.IsWindows() ? $"set SSR_TEST_PORT={_port}&& node" : $"SSR_TEST_PORT={_port} node",
            StartTimeout = TimeSpan.FromSeconds(10),
        };
        configure?.Invoke(options);
        return new SsrServer(Options.Create(options), _root, new FakeClientFactory(new HttpClientHandler()),
            NullLogger<SsrServer>.Instance, vite);
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private async Task<bool> ListeningAsync() =>
        await ChildProcess.IsListeningAsync(new Uri($"http://127.0.0.1:{_port}"), _ct);

    [Fact]
    public async Task StartsTheBundleWithNode_AndStopsItWithTheApp()
    {
        using var server = Create();

        await server.StartAsync(_ct);
        Assert.True(File.Exists(Marker));
        Assert.True(await ListeningAsync());

        await server.StopAsync(_ct);
        var stopped = false;
        for (var i = 0; i < 50 && !stopped; i++)
        {
            stopped = !await ListeningAsync();
            if (!stopped)
            {
                await Task.Delay(100, _ct);
            }
        }

        Assert.True(stopped);
    }

    [Fact]
    public async Task ReplacesAServerThatIsStillRunning()
    {
        using var old = Create();
        await old.StartAsync(_ct);
        var oldPid = File.ReadAllText(Marker);

        // A second app instance (or a restart after a crash) finds the port taken.
        using var server = Create();
        await server.StartAsync(_ct);

        Assert.NotEqual(oldPid, File.ReadAllText(Marker));
        Assert.True(await ListeningAsync());
        await server.StopAsync(_ct);
        await old.StopAsync(_ct);
    }

    [Fact]
    public async Task DoesNothing_WithoutTheBundle()
    {
        File.Delete(Path.Combine(_root.ContentRootPath, "ssr/ssr.mjs"));
        using var server = Create();

        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker));
    }

    [Fact]
    public async Task DoesNothing_WhenTheViteDevServerRendersPages()
    {
        using var server = Create(vite: new ViteAssets(new ViteOptions { UseDevServer = true }, _root));

        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DoesNothing_WhenTurnedOff(bool enabled, bool startServer)
    {
        using var server = Create(o =>
        {
            o.Enabled = enabled;
            o.StartServer = startServer;
        });

        await server.StartAsync(_ct);

        Assert.False(File.Exists(Marker));
    }
}
