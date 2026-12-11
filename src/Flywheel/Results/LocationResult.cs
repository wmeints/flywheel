using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Flywheel;

/// <summary>
/// Sends the browser to another location with a full page visit. Inertia requests get a <c>409</c> with
/// <c>X-Inertia-Location</c>, which makes the client navigate with <c>window.location</c>; other requests
/// get a normal redirect. Use it for external URLs or pages that are not part of the Inertia app.
/// </summary>
public sealed class LocationResult : IResult, IActionResult
{
    internal LocationResult(string url)
    {
        ArgumentException.ThrowIfNullOrEmpty(url);
        Url = url;
    }

    /// <summary>The URL to visit.</summary>
    public string Url { get; }

    /// <inheritdoc />
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var response = httpContext.Response;
        if (httpContext.Request.IsInertia())
        {
            response.StatusCode = StatusCodes.Status409Conflict;
            response.Headers[InertiaHeaders.Location] = Url;
        }
        else
        {
            response.StatusCode = StatusCodes.Status302Found;
            response.Headers.Location = Url;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ExecuteResultAsync(ActionContext context) => ExecuteAsync(context.HttpContext);
}
