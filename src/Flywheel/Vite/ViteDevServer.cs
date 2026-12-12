using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Starts the Vite dev server together with the app when assets come from the dev server
/// (<see cref="ViteAssets.IsDevServer"/>) and <see cref="ViteOptions.StartDevServer"/> is on, so a plain
/// <c>dotnet run</c> is enough during development. A dev server that is already running is reused.
/// The process is stopped when the app stops.
/// </summary>
internal sealed partial class ViteDevServer(
    ViteAssets assets,
    IOptions<ViteOptions> options,
    IWebHostEnvironment environment,
    ILogger<ViteDevServer> logger) : IHostedService, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private readonly ViteOptions _options = options.Value;
    private Process? _process;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!assets.IsDevServer || !_options.StartDevServer)
        {
            return;
        }

        var uri = new Uri(_options.DevServerUrl);
        if (await ChildProcess.IsListeningAsync(uri, cancellationToken))
        {
            LogAlreadyRunning(logger, _options.DevServerUrl);
            return;
        }

        var directory = Path.GetFullPath(Path.Combine(environment.ContentRootPath, _options.ProjectDirectory));
        if (!File.Exists(Path.Combine(directory, "package.json")))
        {
            LogNoPackageJson(logger, directory);
            return;
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(_options.InstallCommand) && !Directory.Exists(Path.Combine(directory, "node_modules")))
            {
                LogInstalling(logger, _options.InstallCommand, directory);
                using var install = Start(_options.InstallCommand, directory);
                await install.WaitForExitAsync(cancellationToken);
                if (install.ExitCode != 0)
                {
                    LogInstallFailed(logger, _options.InstallCommand, install.ExitCode);
                    return;
                }
            }

            LogStarting(logger, _options.DevServerCommand, directory);
            _process = Start(_options.DevServerCommand, directory);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            LogStartFailed(logger, ex, _options.DevServerCommand);
            return;
        }

        var deadline = DateTime.UtcNow + _options.DevServerStartTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited)
            {
                LogExited(logger, _process.ExitCode);
                return;
            }

            if (await ChildProcess.IsListeningAsync(uri, cancellationToken))
            {
                LogReady(logger, _options.DevServerUrl);
                return;
            }

            await Task.Delay(PollInterval, cancellationToken);
        }

        LogNotReady(logger, _options.DevServerUrl, _options.DevServerStartTimeout);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        ChildProcess.Stop(ref _process);
        return Task.CompletedTask;
    }

    public void Dispose() => ChildProcess.Stop(ref _process);

    private Process Start(string commandLine, string directory) =>
        ChildProcess.Start(commandLine, directory, (line, level) => LogOutput(logger, level, line));

    [LoggerMessage(Level = LogLevel.Information, Message = "Using the Vite dev server already running at {Url}.")]
    private static partial void LogAlreadyRunning(ILogger logger, string url);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Not starting the Vite dev server: there is no package.json in {Directory}. Set ViteOptions.ProjectDirectory to the folder of the client app.")]
    private static partial void LogNoPackageJson(ILogger logger, string directory);

    [LoggerMessage(Level = LogLevel.Information, Message = "Installing client dependencies with '{Command}' in {Directory}.")]
    private static partial void LogInstalling(ILogger logger, string command, string directory);

    [LoggerMessage(Level = LogLevel.Error, Message = "'{Command}' failed with exit code {ExitCode}. Not starting the Vite dev server.")]
    private static partial void LogInstallFailed(ILogger logger, string command, int exitCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "Starting the Vite dev server with '{Command}' in {Directory}.")]
    private static partial void LogStarting(ILogger logger, string command, string directory);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not start the Vite dev server with '{Command}'. Is Node.js installed and on the PATH?")]
    private static partial void LogStartFailed(ILogger logger, Exception exception, string command);

    [LoggerMessage(Level = LogLevel.Error, Message = "The Vite dev server exited with code {ExitCode} before it was ready.")]
    private static partial void LogExited(ILogger logger, int exitCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "The Vite dev server is ready at {Url}.")]
    private static partial void LogReady(ILogger logger, string url);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Vite dev server did not listen at {Url} within {Timeout}. Check that ViteOptions.DevServerUrl matches server.port in vite.config.")]
    private static partial void LogNotReady(ILogger logger, string url, TimeSpan timeout);

    [LoggerMessage(Message = "{Line}")]
    private static partial void LogOutput(ILogger logger, LogLevel level, string line);
}
