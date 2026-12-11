using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Provides props that are shared with every page, such as the current user.
/// Register implementations with <c>AddSharedProps&lt;T&gt;()</c>.
/// </summary>
public interface ISharedPropsProvider
{
    /// <summary>
    /// Returns the shared props as an object (its public properties become props) or a dictionary.
    /// </summary>
    ValueTask<object?> GetSharedPropsAsync(HttpContext context);
}
