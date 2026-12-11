using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Renders the root document with a Razor view (<see cref="InertiaOptions.RootView"/>, by default
/// <c>Views/Shared/App.cshtml</c>). The view's model is the <see cref="PageObject"/>; render it with the
/// <c>&lt;inertia /&gt;</c> tag helper. Works for MVC controllers and minimal API endpoints alike.
/// </summary>
public sealed class RazorRootViewRenderer(IOptions<InertiaOptions> options, IModelMetadataProvider metadataProvider)
    : IRootViewRenderer
{
    /// <inheritdoc />
    public Task RenderAsync(HttpContext context, PageObject page, IReadOnlyDictionary<string, object?> viewData)
    {
        var actionContext = new ActionContext(context, context.GetRouteData(), new ActionDescriptor());
        return CreateViewResult(page, viewData).ExecuteResultAsync(actionContext);
    }

    internal ViewResult CreateViewResult(PageObject page, IReadOnlyDictionary<string, object?> viewData)
    {
        var data = new ViewDataDictionary<PageObject>(metadataProvider, new ModelStateDictionary()) { Model = page };
        foreach (var (key, value) in viewData)
        {
            data[key] = value;
        }

        return new ViewResult { ViewName = options.Value.RootView, ViewData = data };
    }
}
