using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Handles the request level parts of the Inertia protocol:
/// <list type="bullet">
/// <item>Asks the client to reload the page (<c>409</c> + <c>X-Inertia-Location</c>) when its asset version is stale.</item>
/// <item>Turns <c>302</c> redirects after Inertia <c>PUT</c>/<c>PATCH</c>/<c>DELETE</c> requests into <c>303</c>,
/// so the browser follows them with a <c>GET</c>.</item>
/// <item>Keeps flash data and validation errors when the response redirects.</item>
/// </list>
/// </summary>
public sealed class InertiaMiddleware(RequestDelegate next)
{
    /// <summary>Handles a request.</summary>
    public async Task InvokeAsync(HttpContext context, IVersionProvider versionProvider, IFlashStore flashStore)
    {
        var request = context.Request;
        if (request.IsInertia() && HttpMethods.IsGet(request.Method) && IsStale(request, versionProvider))
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.Headers[InertiaHeaders.Location] = $"{request.PathBase}{request.Path}{request.QueryString}";
            return;
        }

        await next(context);

        var response = context.Response;
        if (response.HasStarted)
        {
            return;
        }

        if (request.IsInertia() && response.StatusCode == StatusCodes.Status302Found && IsWrite(request.Method))
        {
            response.StatusCode = StatusCodes.Status303SeeOther;
        }

        if (IsRedirect(response.StatusCode) && context.Features.Get<InertiaContext>() is { } inertia)
        {
            await inertia.RestoreAsync(flashStore, context, context.RequestAborted);
            await flashStore.SaveAsync(context, inertia.FlashData, context.RequestAborted);
        }
    }

    private static bool IsStale(HttpRequest request, IVersionProvider versionProvider) =>
        !string.Equals(request.Headers[InertiaHeaders.Version].ToString(), versionProvider.GetVersion() ?? "", StringComparison.Ordinal);

    private static bool IsWrite(string method) =>
        HttpMethods.IsPut(method) || HttpMethods.IsPatch(method) || HttpMethods.IsDelete(method);

    private static bool IsRedirect(int statusCode) =>
        statusCode is >= 300 and < 400 or StatusCodes.Status409Conflict;
}
