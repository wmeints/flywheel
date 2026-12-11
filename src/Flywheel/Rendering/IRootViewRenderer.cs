using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Renders the HTML document for the first visit to an Inertia app. The document embeds the page object
/// and the client side assets.
/// </summary>
public interface IRootViewRenderer
{
    /// <summary>Writes the HTML document for <paramref name="page"/> to the response.</summary>
    Task RenderAsync(HttpContext context, PageObject page, IReadOnlyDictionary<string, object?> viewData);
}
