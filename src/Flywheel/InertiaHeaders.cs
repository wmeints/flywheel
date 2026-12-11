namespace Flywheel;

/// <summary>
/// The HTTP headers used by the Inertia.js protocol.
/// </summary>
public static class InertiaHeaders
{
    /// <summary>Marks a request or response as an Inertia request/response.</summary>
    public const string Inertia = "X-Inertia";

    /// <summary>The asset version the client currently has loaded.</summary>
    public const string Version = "X-Inertia-Version";

    /// <summary>The component the client is partially reloading.</summary>
    public const string PartialComponent = "X-Inertia-Partial-Component";

    /// <summary>Comma separated list of props to include in a partial reload.</summary>
    public const string PartialData = "X-Inertia-Partial-Data";

    /// <summary>Comma separated list of props to exclude from a partial reload.</summary>
    public const string PartialExcept = "X-Inertia-Partial-Except";

    /// <summary>Comma separated list of merge props the client wants reset instead of merged.</summary>
    public const string Reset = "X-Inertia-Reset";

    /// <summary>The error bag validation errors should be scoped to.</summary>
    public const string ErrorBag = "X-Inertia-Error-Bag";

    /// <summary>Response header that makes the client perform a full page visit to the given URL.</summary>
    public const string Location = "X-Inertia-Location";

    /// <summary>Response header that makes the client perform an Inertia visit to the given URL.</summary>
    public const string Redirect = "X-Inertia-Redirect";
}
