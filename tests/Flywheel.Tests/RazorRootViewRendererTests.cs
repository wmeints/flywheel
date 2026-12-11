using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class RazorRootViewRendererTests
{
    [Fact]
    public void CreatesViewResultForRootViewWithPageModelAndViewData()
    {
        var renderer = new RazorRootViewRenderer(Options.Create(new InertiaOptions { RootView = "Shell" }), new EmptyModelMetadataProvider());
        var page = new PageObject { Component = "Home", Props = new Dictionary<string, object?>(), Url = "/" };

        ViewResult result = renderer.CreateViewResult(page, new Dictionary<string, object?> { ["title"] = "Hi" });

        Assert.Equal("Shell", result.ViewName);
        Assert.Same(page, result.ViewData!.Model);
        Assert.Equal("Hi", result.ViewData["title"]);
    }
}
