using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Flywheel;

/// <summary>
/// <c>&lt;vite entry="src/main.tsx" /&gt;</c>: renders the script and stylesheet tags of Vite entry points.
/// Without <c>entry</c> the entries from <see cref="ViteOptions.Entries"/> are used.
/// </summary>
[HtmlTargetElement("vite", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ViteTagHelper(ViteAssets vite) : TagHelper
{
    /// <summary>Comma separated entry points, relative to the Vite root.</summary>
    public string? Entry { get; set; }

    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var entries = Entry?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        output.TagName = null;
        output.Content.SetHtmlContent(vite.RenderTags(entries));
    }
}

/// <summary>
/// <c>&lt;vite-react-refresh /&gt;</c>: renders the React refresh preamble during development. Place it before
/// <c>&lt;vite /&gt;</c> in apps that use <c>@vitejs/plugin-react</c>.
/// </summary>
[HtmlTargetElement("vite-react-refresh", TagStructure = TagStructure.WithoutEndTag)]
public sealed class ViteReactRefreshTagHelper(ViteAssets vite) : TagHelper
{
    /// <inheritdoc />
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = null;
        output.Content.SetHtmlContent(vite.RenderReactRefresh());
    }
}
