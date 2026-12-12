using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Renders a page to HTML on the server. Called for first visits only; Inertia requests get JSON.
/// </summary>
public interface ISsrGateway
{
    /// <summary>
    /// Renders <paramref name="page"/>, or returns <c>null</c> to render it on the client instead, for
    /// example when SSR is off for this request or the SSR server is not available.
    /// </summary>
    Task<SsrResponse?> RenderAsync(HttpContext context, PageObject page, CancellationToken cancellationToken);
}
