using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// <c>&lt;inertia /&gt;</c>: renders the initial page object and the element the client side app is mounted in,
/// with the page rendered on the server inside it when server-side rendering is on.
/// </summary>
[HtmlTargetElement("inertia", TagStructure = TagStructure.WithoutEndTag)]
public sealed class InertiaTagHelper(IOptions<InertiaOptions> options) : TagHelper
{
    /// <summary>The view context, set by Razor.</summary>
    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (ViewContext.ViewData.Model is not PageObject page)
        {
            throw new InvalidOperationException(
                "<inertia /> can only be used in the Inertia root view, whose model is the Inertia PageObject.");
        }

        output.TagName = null;
        output.Content.SetHtmlContent(InertiaHtml.RootElement(page, options.Value, ViewContext.SsrResponse()));
    }
}

/// <summary>
/// <c>&lt;inertia-head /&gt;</c>: renders the <c>&lt;head&gt;</c> elements (title, meta tags) of a page rendered on
/// the server. Renders nothing when the page is rendered on the client. Place it in the root view's
/// <c>&lt;head&gt;</c>.
/// </summary>
[HtmlTargetElement("inertia-head", TagStructure = TagStructure.WithoutEndTag)]
public sealed class InertiaHeadTagHelper : TagHelper
{
    /// <summary>The view context, set by Razor.</summary>
    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        output.Content.SetHtmlContent(InertiaHtml.Head(ViewContext.SsrResponse()));
    }
}

file static class ViewContextExtensions
{
    public static SsrResponse? SsrResponse(this ViewContext view) =>
        view.HttpContext?.Features.Get<InertiaContext>()?.SsrResponse;
}
