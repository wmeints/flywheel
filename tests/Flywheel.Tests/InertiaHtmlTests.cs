using System.Text.Json;

namespace Flywheel.Tests;

public class InertiaHtmlTests
{
    [Fact]
    public void RootElement_EmbedsPageInScriptAndAddsMountElement()
    {
        var page = new PageObject { Component = "Home", Props = new Dictionary<string, object?> { ["x"] = "</script>" }, Url = "/" };
        var options = new InertiaOptions { RootElementId = "root" };

        var html = InertiaHtml.RootElement(page, options);

        Assert.StartsWith("<script data-page=\"root\" type=\"application/json\">{", html);
        Assert.EndsWith("</script><div id=\"root\"></div>", html);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "</script>"));
        var json = html["<script data-page=\"root\" type=\"application/json\">".Length..html.IndexOf("</script>", StringComparison.Ordinal)];
        Assert.Equal("Home", JsonDocument.Parse(json).RootElement.GetProperty("component").GetString());
    }
}
