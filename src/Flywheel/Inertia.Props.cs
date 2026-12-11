namespace Flywheel;

public static partial class Inertia
{
    /// <summary>A prop that is only evaluated and sent when a partial reload asks for it.</summary>
    public static InertiaProp Optional<T>(Func<T> resolver) => InertiaProp.Optional(Sync(resolver));

    /// <inheritdoc cref="Optional{T}(Func{T})"/>
    public static InertiaProp Optional<T>(Func<Task<T>> resolver) => InertiaProp.Optional(Async(resolver));

    /// <inheritdoc cref="Optional{T}(Func{T})"/>
    public static InertiaProp Optional<T>(Func<CancellationToken, Task<T>> resolver) =>
        InertiaProp.Optional(Async(resolver));

    /// <summary>A prop that is included in every response, including partial reloads that did not ask for it.</summary>
    public static InertiaProp Always(object? value) => InertiaProp.Always(ValueResolver.Wrap(value));

    /// <summary>
    /// A prop that is left out of the initial response. The client fetches it with a partial reload right
    /// after the page has rendered; props sharing a <paramref name="group"/> are fetched together.
    /// </summary>
    public static InertiaProp Defer<T>(Func<T> resolver, string group = InertiaProp.DefaultGroup) =>
        InertiaProp.Deferred(Sync(resolver), group);

    /// <inheritdoc cref="Defer{T}(Func{T}, string)"/>
    public static InertiaProp Defer<T>(Func<Task<T>> resolver, string group = InertiaProp.DefaultGroup) =>
        InertiaProp.Deferred(Async(resolver), group);

    /// <inheritdoc cref="Defer{T}(Func{T}, string)"/>
    public static InertiaProp Defer<T>(Func<CancellationToken, Task<T>> resolver, string group = InertiaProp.DefaultGroup) =>
        InertiaProp.Deferred(Async(resolver), group);

    /// <summary>A prop whose value the client appends to the value it already has (e.g. for pagination).</summary>
    public static InertiaProp Merge(object? value) =>
        InertiaProp.Merged(ValueResolver.Wrap(value), MergeStrategy.Append);

    /// <summary>A prop whose value the client merges recursively into the value it already has.</summary>
    public static InertiaProp DeepMerge(object? value) =>
        InertiaProp.Merged(ValueResolver.Wrap(value), MergeStrategy.Deep);

    private static Func<CancellationToken, ValueTask<object?>> Sync<T>(Func<T> resolver) =>
        _ => ValueTask.FromResult<object?>(resolver());

    private static Func<CancellationToken, ValueTask<object?>> Async<T>(Func<Task<T>> resolver) =>
        async _ => await resolver().ConfigureAwait(false);

    private static Func<CancellationToken, ValueTask<object?>> Async<T>(Func<CancellationToken, Task<T>> resolver) =>
        async ct => await resolver(ct).ConfigureAwait(false);
}
