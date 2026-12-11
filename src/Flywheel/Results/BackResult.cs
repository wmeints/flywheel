using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Flywheel;

/// <summary>
/// Redirects back to the page the request came from (the <c>Referer</c>), typically after a form submission.
/// Errors and flash data added to the result are available on the page after the redirect.
/// </summary>
public sealed class BackResult : IResult, IActionResult
{
    private readonly Dictionary<string, string> _errors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object?> _flash = new(StringComparer.Ordinal);

    internal BackResult(string fallbackUrl) => FallbackUrl = fallbackUrl;

    /// <summary>Where to redirect to when the request has no <c>Referer</c>.</summary>
    public string FallbackUrl { get; }

    /// <summary>Adds a validation error.</summary>
    public BackResult WithError(string field, string message)
    {
        _errors[field] = message;
        return this;
    }

    /// <summary>Adds validation errors.</summary>
    public BackResult WithErrors(IEnumerable<KeyValuePair<string, string>> errors)
    {
        foreach (var (field, message) in errors)
        {
            _errors[field] = message;
        }

        return this;
    }

    /// <summary>Adds flash data.</summary>
    public BackResult WithFlash(string key, object? value)
    {
        _flash[key] = value;
        return this;
    }

    /// <inheritdoc />
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var inertia = httpContext.Inertia().WithErrors(_errors);
        foreach (var (key, value) in _flash)
        {
            inertia.Flash(key, value);
        }

        var referer = httpContext.Request.Headers.Referer.ToString();
        var response = httpContext.Response;
        response.StatusCode = HttpMethods.IsGet(httpContext.Request.Method)
            ? StatusCodes.Status302Found
            : StatusCodes.Status303SeeOther;
        response.Headers.Location = string.IsNullOrEmpty(referer) ? FallbackUrl : referer;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task ExecuteResultAsync(ActionContext context) => ExecuteAsync(context.HttpContext);
}
