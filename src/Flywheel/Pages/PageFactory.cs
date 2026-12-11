using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Builds page objects: merges shared props (options, providers, request) with the page props, adds the
/// validation errors and flash data, applies the prop rules and fills in version and history settings.
/// </summary>
internal sealed class PageFactory(
    IOptions<InertiaOptions> options,
    IVersionProvider versionProvider,
    IFlashStore flashStore,
    IEnumerable<ISharedPropsProvider> sharedPropsProviders) : IPageFactory
{
    private const string ErrorsKey = "errors";

    public async Task<PageObject> CreateAsync(
        HttpContext context, string component, object? props, PageOverrides? overrides, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var inertia = context.Inertia();
        await inertia.RestoreAsync(flashStore, context, cancellationToken).ConfigureAwait(false);
        var namingPolicy = settings.JsonSerializerOptions.PropertyNamingPolicy;

        var merged = new Dictionary<string, object?>(settings.SharedProps, StringComparer.Ordinal);
        foreach (var provider in sharedPropsProviders)
        {
            Merge(merged, PropsDictionary.From(await provider.GetSharedPropsAsync(context).ConfigureAwait(false), namingPolicy));
        }

        Merge(merged, inertia.SharedProps);
        merged[ErrorsKey] = Inertia.Always(ResolveErrors(inertia));
        Merge(merged, PropsDictionary.From(props, namingPolicy));

        var resolved = await PropsResolver.ResolveAsync(component, merged, inertia.Request, cancellationToken)
            .ConfigureAwait(false);

        return new PageObject
        {
            Component = component,
            Props = resolved.Props,
            Url = $"{context.Request.PathBase}{context.Request.Path}{context.Request.QueryString}",
            Version = versionProvider.GetVersion(),
            EncryptHistory = overrides?.EncryptHistory ?? inertia.EncryptHistoryOverride ?? settings.EncryptHistory,
            ClearHistory = overrides?.ClearHistory ?? inertia.ShouldClearHistory,
            DeferredProps = resolved.DeferredProps.Count > 0 ? resolved.DeferredProps : null,
            MergeProps = NullIfEmpty(resolved.MergeProps),
            PrependProps = NullIfEmpty(resolved.PrependProps),
            DeepMergeProps = NullIfEmpty(resolved.DeepMergeProps),
            MatchPropsOn = NullIfEmpty(resolved.MatchPropsOn),
            Flash = inertia.FlashData.Flash.Count > 0 ? inertia.FlashData.Flash : null,
        };
    }

    private static IReadOnlyDictionary<string, object?> ResolveErrors(InertiaContext inertia)
    {
        var errors = inertia.FlashData.Errors;
        return inertia.Request.ErrorBag is { } bag && errors.Count > 0
            ? new Dictionary<string, object?> { [bag] = errors }
            : errors;
    }

    private static void Merge(Dictionary<string, object?> target, IEnumerable<KeyValuePair<string, object?>> source)
    {
        foreach (var (key, value) in source)
        {
            target[key] = value;
        }
    }

    private static List<string>? NullIfEmpty(List<string> list) => list.Count > 0 ? list : null;
}
