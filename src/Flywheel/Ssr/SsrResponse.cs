using System.Text.Json.Serialization;

namespace Flywheel;

/// <summary>
/// A page rendered on the server: the elements for the document's <c>&lt;head&gt;</c> (from the client side
/// <c>&lt;Head&gt;</c> component) and the HTML that replaces the app's root element.
/// </summary>
public sealed record SsrResponse
{
    /// <summary>HTML elements for the document's <c>&lt;head&gt;</c>, such as the title and meta tags.</summary>
    [JsonPropertyName("head")]
    public IReadOnlyList<string> Head { get; init; } = [];

    /// <summary>
    /// The page object script and the root element with the rendered page, marked with
    /// <c>data-server-rendered</c> so the client hydrates it.
    /// </summary>
    [JsonPropertyName("body")]
    public required string Body { get; init; }

    /// <summary>The <see cref="Head"/> elements, one per line.</summary>
    [JsonIgnore]
    public string HeadHtml => string.Join('\n', Head);
}
