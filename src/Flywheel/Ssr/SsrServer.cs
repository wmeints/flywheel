using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Runs the Inertia SSR server (<c>node ssr/ssr.mjs</c>) together with the app, the counterpart of Laravel's
/// <c>php artisan inertia:start-ssr</c>. Skipped while assets come from the Vite dev server, which renders pages
/// itself, and when <see cref="SsrOptions.StartServer"/> is off. The process is stopped when the app stops.
/// </summary>
internal sealed partial class SsrServer(
    IOptions<SsrOptions> options,
    IHostEnvironment environment,
    IHttpClientFactory clients,
    ILogger<SsrServer> logger,
    ViteAssets? vite = null) : IHostedService, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    private readonly SsrOptions _options = options.Value;
    private Process? _process;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled || !_options.StartServer || vite?.IsDevServer == true)
        {
            return;
        }

        var bundle = Path.GetFullPath(_options.BundlePath, environment.ContentRootPath);
        if (!File.Exists(bundle))
        {
            LogNoBundle(logger, bundle);
            return;
        }

        var uri = new Uri(_options.Url);
        if (await ChildProcess.IsListeningAsync(uri, cancellationToken))
        {
            // Most likely a server left behind by an earlier run, with an older bundle: replace it.
            LogReplacing(logger, _options.Url);
            await ShutDownAsync(uri, cancellationToken);
        }

        var command = $"{_options.NodeCommand} \"{bundle}\"";
        try
        {
            LogStarting(logger, command);
            _process = ChildProcess.Start(command, environment.ContentRootPath, (line, level) => LogOutput(logger, level, line));
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            LogStartFailed(logger, ex, command);
            return;
        }

        var deadline = DateTime.UtcNow + _options.StartTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited)
            {
                LogExited(logger, _process.ExitCode);
                return;
            }

            if (await ChildProcess.IsListeningAsync(uri, cancellationToken))
            {
                LogReady(logger, _options.Url);
                return;
            }

            await Task.Delay(PollInterval, cancellationToken);
        }

        LogNotReady(logger, _options.Url, _options.StartTimeout);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        ChildProcess.Stop(ref _process);
        return Task.CompletedTask;
    }

    public void Dispose() => ChildProcess.Stop(ref _process);

    /// <summary>Asks the SSR server at <paramref name="uri"/> to exit and waits until its port is free.</summary>
    private async Task ShutDownAsync(Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            using var _ = await clients.CreateClient(HttpSsrGateway.HttpClientName)
                .GetAsync(new Uri(uri, "/shutdown"), timeout.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            // The server exits without answering.
        }

        for (var i = 0; i < 50 && await ChildProcess.IsListeningAsync(uri, cancellationToken); i++)
        {
            await Task.Delay(PollInterval, cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Not starting the SSR server: the bundle '{Path}' does not exist. Run 'npm run build' (which should run 'vite build --ssr'). Pages are rendered on the client.")]
    private static partial void LogNoBundle(ILogger logger, string path);

    [LoggerMessage(Level = LogLevel.Information, Message = "Shutting down the SSR server already running at {Url}, to start the current bundle.")]
    private static partial void LogReplacing(ILogger logger, string url);

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting the SSR server with '{Command}'.")]
    private static partial void LogStarting(ILogger logger, string command);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not start the SSR server with '{Command}'. Is Node.js installed and on the PATH?")]
    private static partial void LogStartFailed(ILogger logger, Exception exception, string command);

    [LoggerMessage(Level = LogLevel.Error, Message = "The SSR server exited with code {ExitCode} before it was ready. Pages are rendered on the client.")]
    private static partial void LogExited(ILogger logger, int exitCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "The SSR server is ready at {Url}.")]
    private static partial void LogReady(ILogger logger, string url);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The SSR server did not listen at {Url} within {Timeout}. Check that SsrOptions.Url matches the ssr port and host of the @inertiajs/vite plugin.")]
    private static partial void LogNotReady(ILogger logger, string url, TimeSpan timeout);

    [LoggerMessage(Message = "{Line}")]
    private static partial void LogOutput(ILogger logger, LogLevel level, string line);
}
