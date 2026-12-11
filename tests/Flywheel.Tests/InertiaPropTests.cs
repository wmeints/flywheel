namespace Flywheel.Tests;

public class InertiaPropTests
{
    [Fact]
    public async Task Optional_IsLazyAndOptional()
    {
        var calls = 0;
        var prop = Inertia.Optional(() => ++calls);

        Assert.True(prop.IsOptional);
        Assert.False(prop.IsDeferred);
        Assert.Equal(0, calls);
        Assert.Equal(1, await prop.ResolveAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Optional_SupportsAsyncResolvers()
    {
        var prop = Inertia.Optional(async () =>
        {
            await Task.Yield();
            return "async";
        });

        Assert.Equal("async", await prop.ResolveAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Optional_PassesCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        CancellationToken seen = default;
        var prop = Inertia.Optional(ct =>
        {
            seen = ct;
            return Task.FromResult(1);
        });

        await prop.ResolveAsync(cts.Token);

        Assert.Equal(cts.Token, seen);
    }

    [Fact]
    public async Task Always_WrapsValue()
    {
        var prop = Inertia.Always("x");

        Assert.True(prop.IsAlways);
        Assert.False(prop.IsOptional);
        Assert.Equal("x", await prop.ResolveAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Defer_UsesDefaultGroup()
    {
        var prop = Inertia.Defer(() => 1);

        Assert.True(prop.IsDeferred);
        Assert.Equal("default", prop.DeferredGroup);
    }

    [Fact]
    public void Defer_WithGroup()
    {
        Assert.Equal("sidebar", Inertia.Defer(() => Task.FromResult(1), "sidebar").DeferredGroup);
    }

    [Fact]
    public void Merge_Factories_SetStrategy()
    {
        Assert.Equal(MergeStrategy.Append, Inertia.Merge(new[] { 1 }).MergeStrategy);
        Assert.Equal(MergeStrategy.Deep, Inertia.DeepMerge(new { a = 1 }).MergeStrategy);
        Assert.Equal(MergeStrategy.None, Inertia.Always(1).MergeStrategy);
    }

    [Fact]
    public void FluentModifiers_ReturnNewInstances()
    {
        var deferred = Inertia.Defer(() => new[] { 1 });

        var merged = deferred.Merge().MatchOn("id");
        var prepended = deferred.Prepend();

        Assert.Equal(MergeStrategy.None, deferred.MergeStrategy);
        Assert.True(merged.IsDeferred);
        Assert.Equal(MergeStrategy.Append, merged.MergeStrategy);
        Assert.Equal(["id"], merged.MatchOnKeys);
        Assert.Equal(MergeStrategy.Prepend, prepended.MergeStrategy);
        Assert.Equal(MergeStrategy.Deep, deferred.DeepMerge().MergeStrategy);
    }
}
