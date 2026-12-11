namespace Flywheel;

/// <summary>
/// The props of a page after the Inertia rules were applied, plus the metadata the client needs.
/// </summary>
internal sealed record ResolvedProps(
    Dictionary<string, object?> Props,
    Dictionary<string, List<string>> DeferredProps,
    List<string> MergeProps,
    List<string> PrependProps,
    List<string> DeepMergeProps,
    List<string> MatchPropsOn);

/// <summary>
/// Applies the Inertia prop rules to the props of a page:
/// <list type="bullet">
/// <item>Full visits leave out optional and deferred props; deferred props are reported per group.</item>
/// <item>Partial reloads of the same component honour <c>only</c>/<c>except</c>; <c>always</c> props are always included.</item>
/// <item>Merge props are reported per strategy unless the client asked for a reset.</item>
/// <item>Only props that end up in the response are evaluated.</item>
/// </list>
/// </summary>
internal static class PropsResolver
{
    public static async Task<ResolvedProps> ResolveAsync(
        string component,
        IReadOnlyDictionary<string, object?> props,
        InertiaRequest request,
        CancellationToken cancellationToken)
    {
        var isPartial = request.IsPartialFor(component);
        var result = new ResolvedProps(
            Props: new(StringComparer.Ordinal), DeferredProps: new(StringComparer.Ordinal),
            MergeProps: [], PrependProps: [], DeepMergeProps: [], MatchPropsOn: []);

        foreach (var (key, value) in props)
        {
            var prop = value as InertiaProp;
            bool include;

            if (isPartial)
            {
                include = prop?.IsAlways == true || IsRequested(key, request);
            }
            else if (prop?.IsDeferred == true)
            {
                AddDeferred(result, key, prop.DeferredGroup ?? InertiaProp.DefaultGroup);
                include = false;
            }
            else
            {
                include = prop?.IsOptional != true;
            }

            if (prop is not null && ShouldReportMerge(key, prop, request, isPartial))
            {
                AddMerge(result, key, prop);
            }

            if (include)
            {
                result.Props[key] = await ValueResolver.ResolveAsync(value, cancellationToken).ConfigureAwait(false);
            }
        }

        return result;
    }

    private static bool IsRequested(string key, InertiaRequest request) =>
        (request.PartialData.Count == 0 || request.PartialData.Contains(key)) && !request.PartialExcept.Contains(key);

    private static bool ShouldReportMerge(string key, InertiaProp prop, InertiaRequest request, bool isPartial) =>
        prop.MergeStrategy != MergeStrategy.None
        && !request.Reset.Contains(key)
        && (!isPartial || IsRequested(key, request));

    private static void AddDeferred(ResolvedProps result, string key, string group)
    {
        if (!result.DeferredProps.TryGetValue(group, out var keys))
        {
            result.DeferredProps[group] = keys = [];
        }

        keys.Add(key);
    }

    private static void AddMerge(ResolvedProps result, string key, InertiaProp prop)
    {
        var list = prop.MergeStrategy switch
        {
            MergeStrategy.Append => result.MergeProps,
            MergeStrategy.Prepend => result.PrependProps,
            _ => result.DeepMergeProps,
        };
        list.Add(key);
        result.MatchPropsOn.AddRange(prop.MatchOnKeys.Select(match => $"{key}.{match}"));
    }
}
