using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Renders pages with the Inertia SSR server over HTTP: <c>POST {SsrOptions.Url}/render</c> in production, or
/// <c>POST {ViteOptions.DevServerUrl}/__inertia_ssr</c> while assets come from the Vite dev server (served by the
/// <c>@inertiajs/vite</c> plugin, with hot reloading of the server-side code). Both take the page object as JSON
/// and answer with <c>{ "head": [...], "body": "..." }</c>. Any failure falls back to client side rendering,
/// unless <see cref="SsrOptions.ThrowOnError"/> is on.
/// </summary>
public sealed partial class HttpSsrGateway : ISsrGateway
{
    /// <summary>The name of the <see cref="HttpClient"/> used to call the SSR server.</summary>
    public const string HttpClientName = "Flywheel.Ssr";

    /// <summary>The path the <c>@inertiajs/vite</c> plugin renders pages at in the dev server.</summary>
    public const string DevServerEndpoint = "/__inertia_ssr";

    private readonly IHttpClientFactory _clients;
    private readonly SsrOptions _options;
    private readonly InertiaOptions _inertia;
    private readonly ViteAssets? _vite;
    private readonly ILogger<HttpSsrGateway> _logger;
    private readonly string _bundlePath;
    private bool _bundleFound;
    private bool _bundleMissingLogged;

    /// <summary>Creates the gateway. <paramref name="vite"/> is <c>null</c> in apps that don't use Vite.</summary>
    public HttpSsrGateway(
        IHttpClientFactory clients,
        IOptions<SsrOptions> options,
        IOptions<InertiaOptions> inertia,
        IHostEnvironment environment,
        ILogger<HttpSsrGateway> logger,
        ViteAssets? vite = null)
    {
        _clients = clients;
        _options = options.Value;
        _inertia = inertia.Value;
        _vite = vite;
        _logger = logger;
        _bundlePath = Path.GetFullPath(_options.BundlePath, environment.ContentRootPath);
    }

    private bool UsesDevServer => _vite?.IsDevServer == true;

    /// <summary>Where pages are posted to be rendered.</summary>
    public Uri Endpoint => UsesDevServer
        ? new Uri(_vite!.DevServer + DevServerEndpoint)
        : new Uri(_options.Url.TrimEnd('/') + "/render");

    /// <inheritdoc />
    public async Task<SsrResponse?> RenderAsync(HttpContext context, PageObject page, CancellationToken cancellationToken)
    {
        if (!_options.Enabled || _options.IsExcluded(context.Request.Path.Value ?? "") || !BundleExists())
        {
            return null;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_options.Timeout);

        try
        {
            using var content = new StringContent(
                PageSerializer.Serialize(page, _inertia.JsonSerializerOptions), Encoding.UTF8, "application/json");
            using var response = await _clients.CreateClient(HttpClientName)
                .PostAsync(Endpoint, content, timeout.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return Fail(page, $"The SSR server answered {(int)response.StatusCode}: {ErrorMessage(body)}", null);
            }

            // The dev server answers null while it loads the SSR modules after starting.
            var result = JsonSerializer.Deserialize<SsrResponse?>(body);
            if (result is null)
            {
                LogNotReady(_logger, page.Component);
            }

            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            return Fail(page, $"The SSR server did not answer within {_options.Timeout}.", ex);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return Fail(page, $"Could not render with the SSR server at {Endpoint}: {ex.Message}", ex);
        }
    }

    private bool BundleExists()
    {
        if (UsesDevServer || !_options.EnsureBundleExists || _bundleFound)
        {
            return true;
        }

        _bundleFound = File.Exists(_bundlePath);
        if (!_bundleFound && !_bundleMissingLogged)
        {
            _bundleMissingLogged = true;
            LogNoBundle(_logger, _bundlePath);
        }

        return _bundleFound;
    }

    private SsrResponse? Fail(PageObject page, string message, Exception? exception)
    {
        if (_options.ThrowOnError)
        {
            throw new InvalidOperationException($"Server-side rendering of '{page.Component}' failed. {message}", exception);
        }

        LogRenderFailed(_logger, page.Component, message);
        return null;
    }

    /// <summary>The <c>error</c> and <c>hint</c> of an error response from the SSR server, or the raw body.</summary>
    private static string ErrorMessage(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("error", out var error))
            {
                return json.RootElement.TryGetProperty("hint", out var hint) ? $"{error} {hint}" : error.ToString();
            }
        }
        catch (JsonException)
        {
            // Not JSON, for example a 404 page.
        }

        return body.Length > 200 ? body[..200] + "…" : body;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rendering '{Component}' on the client: {Reason}")]
    private static partial void LogRenderFailed(ILogger logger, string component, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Rendering '{Component}' on the client: the Vite dev server is still loading the SSR modules.")]
    private static partial void LogNotReady(ILogger logger, string component);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rendering pages on the client: the SSR bundle '{Path}' does not exist. Run 'npm run build' (which should run 'vite build --ssr'), or set SsrOptions.EnsureBundleExists to false when the SSR server runs elsewhere.")]
    private static partial void LogNoBundle(ILogger logger, string path);
}

