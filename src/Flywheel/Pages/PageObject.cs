using System.Text.Json.Serialization;

namespace Flywheel;

/// <summary>
/// The page object of the Inertia protocol: everything the client needs to render a page.
/// </summary>
public sealed record PageObject
{
    /// <summary>The name of the client side page component.</summary>
    [JsonPropertyName("component")]
    public required string Component { get; init; }

    /// <summary>The props passed to the page component.</summary>
    [JsonPropertyName("props")]
    public required IReadOnlyDictionary<string, object?> Props { get; init; }

    /// <summary>The URL of the page.</summary>
    [JsonPropertyName("url")]
    public required string Url { get; init; }

    /// <summary>The current asset version.</summary>
    [JsonPropertyName("version")]
    public string? Version { get; init; }

    /// <summary>Whether the client encrypts this page in the browser history.</summary>
    [JsonPropertyName("encryptHistory")]
    public bool EncryptHistory { get; init; }

    /// <summary>Whether the client clears its encrypted history.</summary>
    [JsonPropertyName("clearHistory")]
    public bool ClearHistory { get; init; }

    /// <summary>Deferred props per group, fetched by the client after the page has rendered.</summary>
    [JsonPropertyName("deferredProps"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, List<string>>? DeferredProps { get; init; }

    /// <summary>Props the client appends to its current value.</summary>
    [JsonPropertyName("mergeProps"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? MergeProps { get; init; }

    /// <summary>Props the client prepends to its current value.</summary>
    [JsonPropertyName("prependProps"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? PrependProps { get; init; }

    /// <summary>Props the client deep-merges into its current value.</summary>
    [JsonPropertyName("deepMergeProps"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? DeepMergeProps { get; init; }

    /// <summary>Keys (<c>prop.key</c>) used to match items of merged arrays.</summary>
    [JsonPropertyName("matchPropsOn"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? MatchPropsOn { get; init; }

    /// <summary>One-time flash data, exposed by the client as <c>page.flash</c>.</summary>
    [JsonPropertyName("flash"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, object?>? Flash { get; init; }
}
