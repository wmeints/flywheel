using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Renders the root document from a static HTML template, so apps without MVC can use Inertia. Placeholders:
/// <list type="bullet">
/// <item><c>{{ inertia }}</c> – the page object and the element the app is mounted in.</item>
/// <item><c>{{ vite }}</c> – tags for the configured Vite entries; <c>{{ vite:src/a.ts,src/b.css }}</c> for specific ones.</item>
/// <item><c>{{ vite-react-refresh }}</c> – the React refresh preamble (development only).</item>
/// <item><c>{{ viewData.key }}</c> – HTML encoded view data passed with <see cref="InertiaResult.WithViewData"/>.</item>
/// </list>
/// </summary>
public sealed partial class HtmlTemplateRootViewRenderer(string template, IOptions<InertiaOptions> options, ViteAssets? vite)
    : IRootViewRenderer
{
    /// <inheritdoc />
    public Task RenderAsync(HttpContext context, PageObject page, IReadOnlyDictionary<string, object?> viewData)
    {
        var html = Placeholder().Replace(template, match => Replace(match.Groups[1].Value, page, viewData));
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync(html, context.RequestAborted);
    }

    private string Replace(string token, PageObject page, IReadOnlyDictionary<string, object?> viewData)
    {
        if (token == "inertia")
        {
            return InertiaHtml.RootElement(page, options.Value);
        }

        if (token.StartsWith("viewData.", StringComparison.Ordinal))
        {
            var value = viewData.GetValueOrDefault(token["viewData.".Length..]);
            return HtmlEncoder.Default.Encode(value?.ToString() ?? "");
        }

        return token switch
        {
            "vite" => Vite(token).RenderTags(),
            "vite-react-refresh" => Vite(token).RenderReactRefresh(),
            _ when token.StartsWith("vite:", StringComparison.Ordinal) => Vite(token).RenderTags(
                token["vite:".Length..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)),
            _ => throw new InvalidOperationException($"Unknown placeholder '{{{{ {token} }}}}' in the Inertia root template."),
        };
    }

    private ViteAssets Vite(string token) => vite ?? throw new InvalidOperationException(
        $"The placeholder '{{{{ {token} }}}}' needs Vite. Call AddVite() on the builder returned by AddInertia().");

    [GeneratedRegex(@"\{\{\s*([A-Za-z][\w.:/,\- ]*?)\s*\}\}")]
    private static partial Regex Placeholder();
}
