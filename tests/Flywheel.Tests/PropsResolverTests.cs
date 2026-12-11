using Microsoft.AspNetCore.Http;

namespace Flywheel.Tests;

public class PropsResolverTests
{
    private const string Component = "Users/Index";

    private static InertiaRequest FullVisit() => InertiaRequest.From(new DefaultHttpContext().Request);

    private static InertiaRequest Partial(
        string component = Component, string? only = null, string? except = null, string? reset = null)
    {
        var request = new DefaultHttpContext().Request;
        request.Headers[InertiaHeaders.Inertia] = "true";
        request.Headers[InertiaHeaders.PartialComponent] = component;
        if (only is not null) request.Headers[InertiaHeaders.PartialData] = only;
        if (except is not null) request.Headers[InertiaHeaders.PartialExcept] = except;
        if (reset is not null) request.Headers[InertiaHeaders.Reset] = reset;
        return InertiaRequest.From(request);
    }

    private static Task<ResolvedProps> Resolve(Dictionary<string, object?> props, InertiaRequest request) =>
        PropsResolver.ResolveAsync(Component, props, request, TestContext.Current.CancellationToken);

    [Fact]
    public async Task FullVisit_IncludesPlainProps_AndExcludesOptionalAndDeferred()
    {
        var resolved = await Resolve(new()
        {
            ["name"] = "Ada",
            ["optional"] = Inertia.Optional(() => "lazy"),
            ["deferred"] = Inertia.Defer(() => "later"),
            ["always"] = Inertia.Always("yes"),
        }, FullVisit());

        Assert.Equal(["name", "always"], resolved.Props.Keys);
        Assert.Equal("yes", resolved.Props["always"]);
    }

    [Fact]
    public async Task FullVisit_ReportsDeferredPropsByGroup()
    {
        var resolved = await Resolve(new()
        {
            ["a"] = Inertia.Defer(() => 1),
            ["b"] = Inertia.Defer(() => 2, "sidebar"),
            ["c"] = Inertia.Defer(() => 3),
        }, FullVisit());

        Assert.Equal(["a", "c"], resolved.DeferredProps["default"]);
        Assert.Equal(["b"], resolved.DeferredProps["sidebar"]);
    }

    [Fact]
    public async Task ResolvesDelegatesAndTasks()
    {
        var resolved = await Resolve(new()
        {
            ["sync"] = new Func<int>(() => 1),
            ["async"] = new Func<Task<string>>(() => Task.FromResult("two")),
            ["withToken"] = new Func<CancellationToken, Task<int>>(_ => Task.FromResult(3)),
            ["task"] = Task.FromResult(4),
            ["nested"] = Inertia.Always(new Func<int>(() => 5)),
        }, FullVisit());

        Assert.Equal(1, resolved.Props["sync"]);
        Assert.Equal("two", resolved.Props["async"]);
        Assert.Equal(3, resolved.Props["withToken"]);
        Assert.Equal(4, resolved.Props["task"]);
        Assert.Equal(5, resolved.Props["nested"]);
    }

    [Fact]
    public async Task PartialReload_Only_IncludesRequestedOptionalDeferredAndAlwaysProps()
    {
        var resolved = await Resolve(new()
        {
            ["name"] = "Ada",
            ["optional"] = Inertia.Optional(() => "lazy"),
            ["deferred"] = Inertia.Defer(() => "later"),
            ["always"] = Inertia.Always("yes"),
        }, Partial(only: "optional,deferred"));

        Assert.Equal(["optional", "deferred", "always"], resolved.Props.Keys);
        Assert.Equal("lazy", resolved.Props["optional"]);
        Assert.Equal("later", resolved.Props["deferred"]);
        Assert.Empty(resolved.DeferredProps);
    }

    [Fact]
    public async Task PartialReload_Except_ExcludesPropsButKeepsAlwaysProps()
    {
        var resolved = await Resolve(new()
        {
            ["name"] = "Ada",
            ["stats"] = 1,
            ["always"] = Inertia.Always("yes"),
        }, Partial(except: "stats,always"));

        Assert.Equal(["name", "always"], resolved.Props.Keys);
    }

    [Fact]
    public async Task PartialReload_OnlyAndExcept_ExceptWins()
    {
        var resolved = await Resolve(new() { ["a"] = 1, ["b"] = 2 }, Partial(only: "a,b", except: "b"));

        Assert.Equal(["a"], resolved.Props.Keys);
    }

    [Fact]
    public async Task PartialReload_ForOtherComponent_IsTreatedAsFullVisit()
    {
        var resolved = await Resolve(new()
        {
            ["name"] = "Ada",
            ["optional"] = Inertia.Optional(() => "lazy"),
        }, Partial(component: "Other", only: "optional"));

        Assert.Equal(["name"], resolved.Props.Keys);
    }

    [Fact]
    public async Task ExcludedProps_AreNeverEvaluated()
    {
        var evaluated = false;
        await Resolve(new()
        {
            ["a"] = 1,
            ["expensive"] = new Func<int>(() => { evaluated = true; return 1; }),
        }, Partial(only: "a"));

        Assert.False(evaluated);
    }

    [Fact]
    public async Task MergeProps_AreReportedPerStrategy()
    {
        var resolved = await Resolve(new()
        {
            ["posts"] = Inertia.Merge(new[] { 1 }).MatchOn("id"),
            ["feed"] = Inertia.Merge(new[] { 2 }).Prepend(),
            ["settings"] = Inertia.DeepMerge(new { a = 1 }),
            ["plain"] = 1,
        }, FullVisit());

        Assert.Equal(["posts"], resolved.MergeProps);
        Assert.Equal(["feed"], resolved.PrependProps);
        Assert.Equal(["settings"], resolved.DeepMergeProps);
        Assert.Equal(["posts.id"], resolved.MatchPropsOn);
    }

    [Fact]
    public async Task MergeProps_InResetHeader_AreNotReportedAsMergeable()
    {
        var resolved = await Resolve(new()
        {
            ["posts"] = Inertia.Merge(new[] { 1 }),
        }, Partial(only: "posts", reset: "posts"));

        Assert.Equal([1], (int[])resolved.Props["posts"]!);
        Assert.Empty(resolved.MergeProps);
    }

    [Fact]
    public async Task MergeProps_NotPartOfPartialReload_AreNotReported()
    {
        var resolved = await Resolve(new()
        {
            ["posts"] = Inertia.Merge(new[] { 1 }),
            ["other"] = 1,
        }, Partial(only: "other"));

        Assert.Empty(resolved.MergeProps);
    }

    [Fact]
    public async Task DeferredMergeProps_AreReportedOnInitialLoad()
    {
        var resolved = await Resolve(new()
        {
            ["posts"] = Inertia.Defer(() => new[] { 1 }).Merge(),
        }, FullVisit());

        Assert.Equal(["posts"], resolved.MergeProps);
        Assert.Equal(["posts"], resolved.DeferredProps["default"]);
    }
}
