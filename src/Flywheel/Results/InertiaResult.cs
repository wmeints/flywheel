using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Flywheel;

/// <summary>
/// Renders an Inertia page: JSON for Inertia requests, the root HTML document for first visits.
/// Works as a minimal API result (<see cref="IResult"/>) and as an MVC action result (<see cref="IActionResult"/>).
/// </summary>
public sealed class InertiaResult : IResult, IActionResult, IStatusCodeHttpResult
{
    private readonly Dictionary<string, object?> _viewData = new(StringComparer.Ordinal);
    private bool? _encryptHistory;
    private bool? _clearHistory;
    private bool _withoutSsr;

    internal InertiaResult(string component, object? props)
    {
        ArgumentException.ThrowIfNullOrEmpty(component);
        Component = component;
        Props = props;
    }

    /// <summary>The name of the client side page component.</summary>
    public string Component { get; }

    /// <summary>The props passed to the page component.</summary>
    public object? Props { get; }

    /// <summary>The status code of the response. Defaults to 200.</summary>
    public int StatusCode { get; private set; } = StatusCodes.Status200OK;

    int? IStatusCodeHttpResult.StatusCode => StatusCode;

    /// <summary>Passes data to the root view, for example a page title rendered on the server.</summary>
    public InertiaResult WithViewData(string key, object? value)
    {
        _viewData[key] = value;
        return this;
    }

    /// <summary>Uses another status code, for example 404 for a not-found page.</summary>
    public InertiaResult WithStatusCode(int statusCode)
    {
        StatusCode = statusCode;
        return this;
    }

    /// <summary>Encrypts (or stops encrypting) this page in the browser history.</summary>
    public InertiaResult WithEncryptHistory(bool encrypt = true)
    {
        _encryptHistory = encrypt;
        return this;
    }

    /// <summary>Clears the encrypted browser history.</summary>
    public InertiaResult WithClearHistory()
    {
        _clearHistory = true;
        return this;
    }

    /// <summary>Renders this page on the client only, even when server-side rendering is on.</summary>
    public InertiaResult WithoutSsr()
    {
        _withoutSsr = true;
        return this;
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var services = httpContext.RequestServices;
        var factory = services.GetService<IPageFactory>() ?? throw MissingService(nameof(IPageFactory));
        var page = await factory.CreateAsync(
            httpContext, Component, Props, new PageOverrides(_encryptHistory, _clearHistory), httpContext.RequestAborted);

        var response = httpContext.Response;
        response.StatusCode = StatusCode;
        response.Headers.Append(HeaderNames.Vary, InertiaHeaders.Inertia);

        if (httpContext.Request.IsInertia())
        {
            var options = services.GetRequiredService<IOptions<InertiaOptions>>().Value;
            response.Headers[InertiaHeaders.Inertia] = "true";
            response.ContentType = "application/json; charset=utf-8";
            await response.WriteAsync(PageSerializer.Serialize(page, options.JsonSerializerOptions), httpContext.RequestAborted);
            return;
        }

        var renderer = services.GetService<IRootViewRenderer>() ?? throw new InvalidOperationException(
            "No Inertia root view renderer is registered. Call AddRazorRootView() or AddHtmlRootTemplate(...) on the " +
            "builder returned by AddInertia().");

        var inertia = httpContext.Inertia();
        if (!_withoutSsr && !inertia.SsrDisabled && services.GetService<ISsrGateway>() is { } ssr)
        {
            inertia.SsrResponse = await ssr.RenderAsync(httpContext, page, httpContext.RequestAborted);
        }

        await renderer.RenderAsync(httpContext, page, _viewData);
    }

    /// <inheritdoc />
    public Task ExecuteResultAsync(ActionContext context) => ExecuteAsync(context.HttpContext);

    internal static InvalidOperationException MissingService(string service) => new(
        $"The Inertia service '{service}' is not registered. Call services.AddInertia() in Program.cs.");
}
