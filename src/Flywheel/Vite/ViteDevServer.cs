using System.Diagnostics;
using System.Net.Sockets;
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
        if (await IsListeningAsync(uri, cancellationToken))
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

            if (await IsListeningAsync(uri, cancellationToken))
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
        Stop();
        return Task.CompletedTask;
    }

    public void Dispose() => Stop();

    private void Stop()
    {
        var process = Interlocked.Exchange(ref _process, null);
        if (process is null)
        {
            return;
        }

        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // Exited in the meantime.
        }
        finally
        {
            process.Dispose();
        }
    }

    /// <summary>Runs a command line through the shell so <c>npm</c> (<c>npm.cmd</c> on Windows) resolves.</summary>
    private Process Start(string commandLine, string directory)
    {
        var info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", ["/d", "/s", "/c", commandLine])
            : new ProcessStartInfo("/bin/sh", ["-c", commandLine]);

        info.WorkingDirectory = directory;
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        // Keep Vite off the terminal's stdin so its keyboard shortcuts don't compete with the app.
        info.RedirectStandardInput = true;

        var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) => Forward(e.Data, LogLevel.Information);
        process.ErrorDataReceived += (_, e) => Forward(e.Data, LogLevel.Warning);
        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private void Forward(string? line, LogLevel level)
    {
        if (!string.IsNullOrWhiteSpace(line))
        {
            LogOutput(logger, level, line);
        }
    }

    private static async Task<bool> IsListeningAsync(Uri uri, CancellationToken cancellationToken)
    {
        using var client = new TcpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(1));
        try
        {
            await client.ConnectAsync(uri.Host, uri.Port, timeout.Token);
            return true;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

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
