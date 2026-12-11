using System.Text.Json;

namespace Flywheel;

/// <summary>
/// Serializes page objects for JSON responses and for embedding in the HTML document.
/// </summary>
public static class PageSerializer
{
    /// <summary>Serializes the page object to JSON.</summary>
    public static string Serialize(PageObject page, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(page, options);

    /// <summary>
    /// Serializes the page object to JSON that is safe to put inside a <c>&lt;script&gt;</c> element,
    /// whatever encoder the serializer options use.
    /// </summary>
    public static string SerializeForHtml(PageObject page, JsonSerializerOptions options) =>
        // '<' only occurs inside JSON strings, where < is an equivalent escape.
        Serialize(page, options).Replace("<", "\\u003c", StringComparison.Ordinal);
}
