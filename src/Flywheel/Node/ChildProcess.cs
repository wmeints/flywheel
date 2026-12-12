using System.Diagnostics;
using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace Flywheel;

/// <summary>
/// Starts and stops the Node.js processes that run next to the app (the Vite dev server, the SSR server).
/// </summary>
internal static class ChildProcess
{
    /// <summary>
    /// Runs a command line through the shell so <c>npm</c> and <c>node</c> (<c>npm.cmd</c> on Windows) resolve.
    /// Output is passed to <paramref name="output"/> line by line: stdout as information, stderr as warning.
    /// </summary>
    public static Process Start(string commandLine, string directory, Action<string, LogLevel> output)
    {
        var info = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", ["/d", "/s", "/c", commandLine])
            : new ProcessStartInfo("/bin/sh", ["-c", commandLine]);

        info.WorkingDirectory = directory;
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        // Keep the process off the terminal's stdin so its keyboard shortcuts don't compete with the app.
        info.RedirectStandardInput = true;

        var process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, e) => Forward(e.Data, LogLevel.Information);
        process.ErrorDataReceived += (_, e) => Forward(e.Data, LogLevel.Warning);
        process.Start();
        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;

        void Forward(string? line, LogLevel level)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                output(line, level);
            }
        }
    }

    /// <summary>Kills <paramref name="process"/> with its children, at most once, and clears the field.</summary>
    public static void Stop(ref Process? process)
    {
        var running = Interlocked.Exchange(ref process, null);
        if (running is null)
        {
            return;
        }

        try
        {
            if (!running.HasExited)
            {
                running.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // Exited in the meantime.
        }
        finally
        {
            running.Dispose();
        }
    }

    /// <summary>Whether something accepts connections at the host and port of <paramref name="uri"/>.</summary>
    public static async Task<bool> IsListeningAsync(Uri uri, CancellationToken cancellationToken)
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
}
