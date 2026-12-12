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

    /// <summary>
    /// The page rendered on the server when there is one (<paramref name="ssr"/>), otherwise the empty element
    /// the client side app is mounted in. Both are preceded by the page object script.
    /// </summary>
    public static string RootElement(PageObject page, InertiaOptions options, SsrResponse? ssr) =>
        ssr?.Body ?? RootElement(page, options);

    /// <summary>
    /// The <c>&lt;head&gt;</c> elements of a page rendered on the server, such as its title; empty when the page
    /// is rendered on the client.
    /// </summary>
    public static string Head(SsrResponse? ssr) => ssr?.HeadHtml ?? "";
}
