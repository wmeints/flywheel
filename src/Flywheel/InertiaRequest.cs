using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// The Inertia specific information carried by an incoming request.
/// </summary>
/// <param name="IsInertia">Whether the request was made by the Inertia client.</param>
/// <param name="Version">The asset version known by the client.</param>
/// <param name="PartialComponent">The component targeted by a partial reload.</param>
/// <param name="PartialData">Props requested by a partial reload (<c>only</c>).</param>
/// <param name="PartialExcept">Props excluded by a partial reload (<c>except</c>).</param>
/// <param name="Reset">Merge props the client wants to reset.</param>
/// <param name="ErrorBag">The error bag validation errors are scoped to.</param>
public sealed record InertiaRequest(
    bool IsInertia,
    string? Version,
    string? PartialComponent,
    IReadOnlySet<string> PartialData,
    IReadOnlySet<string> PartialExcept,
    IReadOnlySet<string> Reset,
    string? ErrorBag)
{
    /// <summary>
    /// Reads the Inertia headers from a request.
    /// </summary>
    public static InertiaRequest From(HttpRequest request)
    {
        var headers = request.Headers;

        return new InertiaRequest(
            IsInertia: request.IsInertia(),
            Version: NullIfEmpty(headers[InertiaHeaders.Version]),
            PartialComponent: NullIfEmpty(headers[InertiaHeaders.PartialComponent]),
            PartialData: ParseList(headers[InertiaHeaders.PartialData]),
            PartialExcept: ParseList(headers[InertiaHeaders.PartialExcept]),
            Reset: ParseList(headers[InertiaHeaders.Reset]),
            ErrorBag: NullIfEmpty(headers[InertiaHeaders.ErrorBag]));
    }

    /// <summary>
    /// Whether this request is a partial reload of the given component.
    /// </summary>
    public bool IsPartialFor(string component) =>
        IsInertia && string.Equals(PartialComponent, component, StringComparison.Ordinal);

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private static HashSet<string> ParseList(string? value) =>
        string.IsNullOrEmpty(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.Ordinal);
}
