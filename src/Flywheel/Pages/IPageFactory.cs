using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Creates the page object for a response.
/// </summary>
public interface IPageFactory
{
    /// <summary>Creates the page object for <paramref name="component"/> with the given props.</summary>
    Task<PageObject> CreateAsync(
        HttpContext context, string component, object? props, PageOverrides? overrides, CancellationToken cancellationToken);
}
