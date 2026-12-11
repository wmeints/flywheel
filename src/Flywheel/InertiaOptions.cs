using System.Text.Json;

namespace Flywheel;

/// <summary>
/// Options for the Inertia adapter.
/// </summary>
public sealed class InertiaOptions
{
    /// <summary>The Razor view that renders the HTML document of the first visit. Defaults to <c>App</c>.</summary>
    public string RootView { get; set; } = "App";

    /// <summary>The id of the element the client side app is mounted in. Defaults to <c>app</c>.</summary>
    public string RootElementId { get; set; } = "app";

    /// <summary>
    /// The current asset version. When the client reports another version the page is reloaded completely.
    /// Ignored when another <see cref="IVersionProvider"/> is registered (for example by <c>AddVite</c>).
    /// </summary>
    public string? Version { get; set; }

    /// <summary>Whether the client encrypts the history state of every page by default.</summary>
    public bool EncryptHistory { get; set; }

    /// <summary>
    /// Serializer options for the page object. The naming policy is also applied to the top-level property
    /// names of props passed as objects (dictionary keys are used as-is).
    /// </summary>
    public JsonSerializerOptions JsonSerializerOptions { get; set; } = new(JsonSerializerDefaults.Web);

    /// <summary>Props shared with every page.</summary>
    public IDictionary<string, object?> SharedProps { get; } = new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Shares a prop with every page.</summary>
    public InertiaOptions Share(string key, object? value)
    {
        SharedProps[key] = value;
        return this;
    }
}
