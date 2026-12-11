using System.Text.Encodings.Web;

namespace Flywheel;

/// <summary>
/// HTML building blocks for root views.
/// </summary>
public static class InertiaHtml
{
    /// <summary>
    /// The element the client side app is mounted in, preceded by the <c>&lt;script&gt;</c> element that holds
    /// the initial page object.
    /// </summary>
    public static string RootElement(PageObject page, InertiaOptions options)
    {
        var id = HtmlEncoder.Default.Encode(options.RootElementId);
        var json = PageSerializer.SerializeForHtml(page, options.JsonSerializerOptions);
        return $"<script data-page=\"{id}\" type=\"application/json\">{json}</script><div id=\"{id}\"></div>";
    }
}
