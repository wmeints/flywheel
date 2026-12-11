using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class PageFactoryTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static PageFactory CreateFactory(InertiaOptions? options = null, params ISharedPropsProvider[] providers)
    {
        var wrapped = Options.Create(options ?? new InertiaOptions());
        return new PageFactory(wrapped, new StaticVersionProvider(wrapped), new SessionFlashStore(), providers);
    }

    private static DefaultHttpContext Context(string path = "/users", string query = "")
    {
        var context = new DefaultHttpContext();
        context.Request.PathBase = "/app";
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        return context;
    }

    private sealed class Provider(object props) : ISharedPropsProvider
    {
        public ValueTask<object?> GetSharedPropsAsync(HttpContext context) => ValueTask.FromResult<object?>(props);
    }

    [Fact]
    public async Task CreatesPageWithComponentUrlVersionAndProps()
    {
        var factory = CreateFactory(new InertiaOptions { Version = "v7" });

        var page = await factory.CreateAsync(Context(query: "?page=2"), "Users/Index", new { Users = new[] { "Ada" } }, null, _ct);

        Assert.Equal("Users/Index", page.Component);
        Assert.Equal("/app/users?page=2", page.Url);
        Assert.Equal("v7", page.Version);
        Assert.Equal(new[] { "Ada" }, page.Props["users"]);
    }

    [Fact]
    public async Task ErrorsPropIsAlwaysPresent()
    {
        var page = await CreateFactory().CreateAsync(Context(), "Home", null, null, _ct);

        var errors = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(page.Props["errors"]);
        Assert.Empty(errors);
    }

    [Fact]
    public async Task ErrorsPropIsIncludedInPartialReloads()
    {
        var context = Context();
        context.Request.Headers[InertiaHeaders.Inertia] = "true";
        context.Request.Headers[InertiaHeaders.PartialComponent] = "Home";
        context.Request.Headers[InertiaHeaders.PartialData] = "other";

        var page = await CreateFactory().CreateAsync(context, "Home", new { Title = "x", Other = 1 }, null, _ct);

        Assert.Equal(["errors", "other"], page.Props.Keys.Order());
    }

    [Fact]
    public async Task Errors_FromContext_AreScopedToErrorBag()
    {
        var context = Context();
        context.Request.Headers[InertiaHeaders.ErrorBag] = "createUser";
        context.Inertia().WithError("name", "Required");

        var page = await CreateFactory().CreateAsync(context, "Home", null, null, _ct);

        var errors = (IReadOnlyDictionary<string, object?>)page.Props["errors"]!;
        var bag = (IReadOnlyDictionary<string, object?>)errors["createUser"]!;
        Assert.Equal("Required", bag["name"]);
    }

    [Fact]
    public async Task SharedProps_AreMergedInOrder_PageWins()
    {
        var options = new InertiaOptions().Share("app", "global").Share("user", "global");
        var factory = CreateFactory(options, new Provider(new { User = "provider", Theme = "dark" }));
        var context = Context();
        context.Inertia().Share("theme", "context");

        var page = await factory.CreateAsync(context, "Home", new { App = "page" }, null, _ct);

        Assert.Equal("page", page.Props["app"]);
        Assert.Equal("provider", page.Props["user"]);
        Assert.Equal("context", page.Props["theme"]);
    }

    [Fact]
    public async Task FlashData_IsIncludedWhenPresent()
    {
        var context = Context();
        context.Inertia().Flash("message", "Saved");

        var page = await CreateFactory().CreateAsync(context, "Home", null, null, _ct);

        Assert.Equal("Saved", page.Flash!["message"]);
    }

    [Fact]
    public async Task FlashData_IsNullWhenEmpty()
    {
        var page = await CreateFactory().CreateAsync(Context(), "Home", null, null, _ct);

        Assert.Null(page.Flash);
    }

    [Fact]
    public async Task HistoryEncryption_FromOptions_ContextAndResultOverride()
    {
        var factory = CreateFactory(new InertiaOptions { EncryptHistory = true });

        Assert.True((await factory.CreateAsync(Context(), "Home", null, null, _ct)).EncryptHistory);

        var context = Context();
        context.Inertia().EncryptHistory(false).ClearHistory();
        var page = await factory.CreateAsync(context, "Home", null, null, _ct);
        Assert.False(page.EncryptHistory);
        Assert.True(page.ClearHistory);

        var overridden = await factory.CreateAsync(Context(), "Home", null, new PageOverrides(EncryptHistory: false, ClearHistory: true), _ct);
        Assert.False(overridden.EncryptHistory);
        Assert.True(overridden.ClearHistory);
    }

    [Fact]
    public async Task MetadataIsCopiedFromResolvedProps()
    {
        var page = await CreateFactory().CreateAsync(Context(), "Home", new
        {
            Stats = Inertia.Defer(() => 1),
            Posts = Inertia.Merge(new[] { 1 }),
        }, null, _ct);

        Assert.Equal(["stats"], page.DeferredProps!["default"]);
        Assert.Equal(["posts"], page.MergeProps!);
        Assert.Null(page.PrependProps);
    }
}
