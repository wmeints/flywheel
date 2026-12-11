using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class TagHelperTests : IDisposable
{
    private readonly TempWebRoot _root = new();

    public void Dispose() => _root.Dispose();

    private static (TagHelperContext, TagHelperOutput) Tag(string name)
    {
        var context = new TagHelperContext([], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput(name, [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        return (context, output);
    }

    [Fact]
    public void InertiaTagHelper_RendersRootElementForPageModel()
    {
        var page = new PageObject { Component = "Home", Props = new Dictionary<string, object?>(), Url = "/" };
        var viewData = new ViewDataDictionary<PageObject>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = page };
        var helper = new InertiaTagHelper(Options.Create(new InertiaOptions()))
        {
            ViewContext = new ViewContext { ViewData = viewData },
        };
        var (context, output) = Tag("inertia");

        helper.Process(context, output);

        Assert.Null(output.TagName);
        Assert.StartsWith("<script data-page=\"app\"", output.Content.GetContent());
    }

    [Fact]
    public void InertiaTagHelper_WithoutPageModel_Throws()
    {
        var helper = new InertiaTagHelper(Options.Create(new InertiaOptions()))
        {
            ViewContext = new ViewContext { ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()) },
        };
        var (context, output) = Tag("inertia");

        Assert.Throws<InvalidOperationException>(() => helper.Process(context, output));
    }

    [Fact]
    public void ViteTagHelper_RendersEntryTags()
    {
        var helper = new ViteTagHelper(new ViteAssets(new ViteOptions { UseDevServer = true }, _root)) { Entry = "src/a.ts, src/b.ts" };
        var (context, output) = Tag("vite");

        helper.Process(context, output);

        Assert.Null(output.TagName);
        Assert.Contains("src/a.ts", output.Content.GetContent());
        Assert.Contains("src/b.ts", output.Content.GetContent());
    }

    [Fact]
    public void ViteReactRefreshTagHelper_RendersPreamble()
    {
        var helper = new ViteReactRefreshTagHelper(new ViteAssets(new ViteOptions { UseDevServer = true }, _root));
        var (context, output) = Tag("vite-react-refresh");

        helper.Process(context, output);

        Assert.Null(output.TagName);
        Assert.Contains("@react-refresh", output.Content.GetContent());
    }
}
