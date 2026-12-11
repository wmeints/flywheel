namespace Flywheel;

/// <summary>
/// A prop with special Inertia behaviour: lazy evaluation, deferred loading, merging, or
/// inclusion in every partial reload. Create instances through the factories on <see cref="Inertia"/>.
/// </summary>
public sealed record InertiaProp
{
    /// <summary>The name of the group deferred props are loaded in when no group is specified.</summary>
    public const string DefaultGroup = "default";

    private readonly Func<CancellationToken, ValueTask<object?>> _resolver;

    internal InertiaProp(Func<CancellationToken, ValueTask<object?>> resolver) => _resolver = resolver;

    /// <summary>Only included when explicitly requested by a partial reload.</summary>
    public bool IsOptional { get; private init; }

    /// <summary>Included in every response, even partial reloads that did not ask for it.</summary>
    public bool IsAlways { get; private init; }

    /// <summary>Excluded from the initial response and fetched by the client right after the page loaded.</summary>
    public bool IsDeferred { get; private init; }

    /// <summary>The group a deferred prop is fetched in. Props in the same group are fetched in one request.</summary>
    public string? DeferredGroup { get; private init; }

    /// <summary>How the client combines this prop with the value it already has.</summary>
    public MergeStrategy MergeStrategy { get; private init; }

    /// <summary>Keys used to match items when merging arrays, so existing items are updated instead of duplicated.</summary>
    public IReadOnlyList<string> MatchOnKeys { get; private init; } = [];

    /// <summary>Returns a copy whose value is appended to the client side value.</summary>
    public InertiaProp Merge() => this with { MergeStrategy = MergeStrategy.Append };

    /// <summary>Returns a copy whose value is prepended to the client side value.</summary>
    public InertiaProp Prepend() => this with { MergeStrategy = MergeStrategy.Prepend };

    /// <summary>Returns a copy whose value is merged recursively with the client side value.</summary>
    public InertiaProp DeepMerge() => this with { MergeStrategy = MergeStrategy.Deep };

    /// <summary>Returns a copy that matches merged array items on the given keys.</summary>
    public InertiaProp MatchOn(params string[] keys) => this with { MatchOnKeys = keys };

    /// <summary>Evaluates the prop's value.</summary>
    public ValueTask<object?> ResolveAsync(CancellationToken cancellationToken) => _resolver(cancellationToken);

    internal static InertiaProp Optional(Func<CancellationToken, ValueTask<object?>> resolver) =>
        new(resolver) { IsOptional = true };

    internal static InertiaProp Always(Func<CancellationToken, ValueTask<object?>> resolver) =>
        new(resolver) { IsAlways = true };

    internal static InertiaProp Deferred(Func<CancellationToken, ValueTask<object?>> resolver, string group) =>
        new(resolver) { IsDeferred = true, DeferredGroup = group };

    internal static InertiaProp Merged(Func<CancellationToken, ValueTask<object?>> resolver, MergeStrategy strategy) =>
        new(resolver) { MergeStrategy = strategy };
}
