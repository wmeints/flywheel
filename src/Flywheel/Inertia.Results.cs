namespace Flywheel;

public static partial class Inertia
{
    /// <summary>
    /// Renders the client side page <paramref name="component"/> with <paramref name="props"/>. Props can be an
    /// anonymous object, a POCO or a dictionary; use <see cref="Optional{T}(Func{T})"/>, <see cref="Defer{T}(Func{T}, string)"/>,
    /// <see cref="Always"/> and <see cref="Merge"/> for props with special loading behaviour.
    /// </summary>
    public static InertiaResult Render(string component, object? props = null) => new(component, props);

    /// <summary>Sends the browser to <paramref name="url"/> with a full page visit (also for external URLs).</summary>
    public static LocationResult Location(string url) => new(url);

    /// <summary>Redirects back to the previous page, or to <paramref name="fallbackUrl"/> when it is unknown.</summary>
    public static BackResult Back(string fallbackUrl = "/") => new(fallbackUrl);
}
