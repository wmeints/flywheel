using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Inertia helpers for <see cref="HttpRequest"/>.
/// </summary>
public static class HttpRequestExtensions
{
    /// <summary>
    /// Whether the request was made by the Inertia client (it carries <c>X-Inertia: true</c>).
    /// </summary>
    public static bool IsInertia(this HttpRequest request) =>
        bool.TryParse(request.Headers[InertiaHeaders.Inertia], out var value) && value;
}
