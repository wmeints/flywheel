using Flywheel;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the Inertia adapter.
/// </summary>
public static class InertiaServiceCollectionExtensions
{
    /// <summary>
    /// Adds the Inertia services. Pick a root view renderer on the returned builder with
    /// <c>AddRazorRootView()</c> or <c>AddHtmlRootTemplate(...)</c>.
    /// </summary>
    public static InertiaBuilder AddInertia(this IServiceCollection services, Action<InertiaOptions>? configure = null)
    {
        var options = services.AddOptions<InertiaOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.TryAddSingleton<IVersionProvider, StaticVersionProvider>();
        services.TryAddSingleton<IFlashStore, SessionFlashStore>();
        services.TryAddScoped<IPageFactory, PageFactory>();

        return new InertiaBuilder(services);
    }
}
