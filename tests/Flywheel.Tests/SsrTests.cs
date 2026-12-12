using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

/// <summary>Answers every request with a canned response and records what was sent.</summary>
internal sealed class FakeSsrHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public List<(Uri Uri, string Body)> Requests { get; } = [];

    public static FakeSsrHandler Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_ => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") }));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.RequestUri!, await request.Content!.ReadAsStringAsync(cancellationToken)));
        return await respond(cancellationToken);
    }
}

internal sealed class FakeClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}

public class SsrOptionsTests
{
    [Theory]
    [InlineData("/admin", true)]
    [InlineData("/admin/users/1", true)]
    [InlineData("/dashboard", true)]
    [InlineData("/dashboard/", true)]
    [InlineData("/dashboards", false)]
    [InlineData("/administrator", false)]
    [InlineData("/", false)]
    public void ExcludePaths_MatchesWildcardsWithOptionalSlashes(string path, bool excluded)
    {
        var options = new SsrOptions().ExcludePaths("admin", "/admin/*", "dashboard");

        Assert.Equal(excluded, options.IsExcluded(path));
    }

    [Fact]
    public void NoExcludedPaths_ExcludesNothing() => Assert.False(new SsrOptions().IsExcluded("/anything"));
}

public class HttpSsrGatewayTests : IDisposable
{
    private const string Rendered = """{"head":["<title inertia>Home</title>"],"body":"<div data-server-rendered=\"true\" id=\"app\">hi</div>"}""";
    private static readonly PageObject Page = new() { Component = "Home", Props = new Dictionary<string, object?> { ["n"] = 1 }, Url = "/" };

    private readonly TempWebRoot _root = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public HttpSsrGatewayTests() => _root.Write("ssr/ssr.mjs", "// bundle");

    public void Dispose() => _root.Dispose();

    private HttpSsrGateway Gateway(FakeSsrHandler handler, Action<SsrOptions>? configure = null, ViteAssets? vite = null)
    {
        var options = new SsrOptions();
        configure?.Invoke(options);
        return new HttpSsrGateway(
            new FakeClientFactory(handler), Options.Create(options), Options.Create(new InertiaOptions()), _root,
            NullLogger<HttpSsrGateway>.Instance, vite);
    }

    private static DefaultHttpContext Request(string path = "/") => new() { Request = { Path = path } };

    [Fact]
    public async Task PostsPageToRenderEndpoint_AndReturnsHeadAndBody()
    {
        var handler = FakeSsrHandler.Json(Rendered);

        var result = await Gateway(handler).RenderAsync(Request(), Page, _ct);

        Assert.NotNull(result);
        Assert.Equal(["<title inertia>Home</title>"], result.Head);
        Assert.Contains("data-server-rendered", result.Body);
        var (uri, body) = Assert.Single(handler.Requests);
        Assert.Equal("http://127.0.0.1:13714/render", uri.ToString());
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Home", json.RootElement.GetProperty("component").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("props").GetProperty("n").GetInt32());
    }

    [Fact]
    public async Task WithViteDevServer_PostsToThePluginEndpoint_WithoutNeedingTheBundle()
    {
        File.Delete(Path.Combine(_root.ContentRootPath, "ssr/ssr.mjs"));
        var handler = FakeSsrHandler.Json(Rendered);
        var vite = new ViteAssets(new ViteOptions { UseDevServer = true, DevServerUrl = "http://localhost:5173/" }, _root);

        var result = await Gateway(handler, vite: vite).RenderAsync(Request(), Page, _ct);

        Assert.NotNull(result);
        Assert.Equal("http://localhost:5173/__inertia_ssr", Assert.Single(handler.Requests).Uri.ToString());
    }

    [Fact]
    public async Task CustomUrl_IsUsed()
    {
        var handler = FakeSsrHandler.Json(Rendered);

        await Gateway(handler, o => o.Url = "http://ssr:9000/").RenderAsync(Request(), Page, _ct);

        Assert.Equal("http://ssr:9000/render", Assert.Single(handler.Requests).Uri.ToString());
    }

    [Fact]
    public async Task NullAnswer_RendersOnTheClient()
    {
        var result = await Gateway(FakeSsrHandler.Json("null")).RenderAsync(Request(), Page, _ct);

        Assert.Null(result);
    }

    [Fact]
    public async Task ErrorAnswer_RendersOnTheClient()
    {
        var handler = FakeSsrHandler.Json("""{"error":"window is not defined","hint":"Use onMounted."}""", HttpStatusCode.InternalServerError);

        Assert.Null(await Gateway(handler).RenderAsync(Request(), Page, _ct));
    }

    [Fact]
    public async Task ErrorAnswer_WithThrowOnError_Throws()
    {
        var handler = FakeSsrHandler.Json("""{"error":"window is not defined","hint":"Use onMounted."}""", HttpStatusCode.InternalServerError);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Gateway(handler, o => o.ThrowOnError = true).RenderAsync(Request(), Page, _ct));

        Assert.Contains("Home", error.Message);
        Assert.Contains("window is not defined", error.Message);
    }

    [Fact]
    public async Task UnreachableServer_RendersOnTheClient()
    {
        var handler = new FakeSsrHandler(_ => throw new HttpRequestException("Connection refused"));

        Assert.Null(await Gateway(handler).RenderAsync(Request(), Page, _ct));
    }

    [Fact]
    public async Task SlowServer_TimesOut_AndRendersOnTheClient()
    {
        var gateway = Gateway(Slow(), o => o.Timeout = TimeSpan.FromMilliseconds(50));

        Assert.Null(await gateway.RenderAsync(Request(), Page, _ct));
    }

    [Fact]
    public async Task AbortedRequest_IsNotSwallowed()
    {
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Gateway(Slow()).RenderAsync(Request(), Page, aborted.Token));
    }

    [Fact]
    public async Task Disabled_DoesNotCallTheServer()
    {
        var handler = FakeSsrHandler.Json(Rendered);

        Assert.Null(await Gateway(handler, o => o.Enabled = false).RenderAsync(Request(), Page, _ct));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ExcludedPath_DoesNotCallTheServer()
    {
        var handler = FakeSsrHandler.Json(Rendered);

        Assert.Null(await Gateway(handler, o => o.ExcludePaths("admin/*")).RenderAsync(Request("/admin/users"), Page, _ct));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task MissingBundle_DoesNotCallTheServer_UnlessTheCheckIsOff()
    {
        File.Delete(Path.Combine(_root.ContentRootPath, "ssr/ssr.mjs"));
        var handler = FakeSsrHandler.Json(Rendered);

        Assert.Null(await Gateway(handler).RenderAsync(Request(), Page, _ct));
        Assert.Empty(handler.Requests);

        Assert.NotNull(await Gateway(handler, o => o.EnsureBundleExists = false).RenderAsync(Request(), Page, _ct));
    }

    private static FakeSsrHandler Slow() => new(async cancellationToken =>
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK);
    });
}

public class SsrRenderingTests
{
    private static readonly SsrResponse Ssr = new()
    {
        Head = ["<title inertia>Home</title>", "<meta name=\"description\" content=\"x\">"],
        Body = "<script data-page=\"app\" type=\"application/json\">{}</script><div data-server-rendered=\"true\" id=\"app\">hi</div>",
    };

    private static readonly PageObject Page = new() { Component = "Home", Props = new Dictionary<string, object?>(), Url = "/" };

    private sealed class FixedGateway(SsrResponse? response) : ISsrGateway
    {
        public int Calls { get; private set; }

        public Task<SsrResponse?> RenderAsync(HttpContext context, PageObject page, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(response);
        }
    }

    [Fact]
    public void RootElement_UsesServerRenderedBody_WhenThereIsOne()
    {
        var options = new InertiaOptions();

        Assert.Equal(Ssr.Body, InertiaHtml.RootElement(Page, options, Ssr));
        Assert.Equal(InertiaHtml.RootElement(Page, options), InertiaHtml.RootElement(Page, options, null));
    }

    [Fact]
    public void Head_JoinsElements_OrIsEmpty()
    {
        Assert.Equal("<title inertia>Home</title>\n<meta name=\"description\" content=\"x\">", InertiaHtml.Head(Ssr));
        Assert.Equal("", InertiaHtml.Head(null));
    }

    [Fact]
    public async Task FirstVisit_RendersWithTheGateway_BeforeTheRootView()
    {
        var gateway = new FixedGateway(Ssr);
        var context = TestHttp.Context(b => b.Services.AddSingleton<ISsrGateway>(gateway));

        await Inertia.Render("Home").ExecuteAsync(context);

        Assert.Equal(1, gateway.Calls);
        Assert.Same(Ssr, context.Inertia().SsrResponse);
    }

    [Fact]
    public async Task InertiaRequest_IsNotRenderedOnTheServer()
    {
        var gateway = new FixedGateway(Ssr);
        var context = TestHttp.Context(b => b.Services.AddSingleton<ISsrGateway>(gateway), inertia: true);

        await Inertia.Render("Home").ExecuteAsync(context);

        Assert.Equal(0, gateway.Calls);
    }

    [Fact]
    public async Task WithoutSsr_OnTheResult_SkipsTheGateway()
    {
        var gateway = new FixedGateway(Ssr);
        var context = TestHttp.Context(b => b.Services.AddSingleton<ISsrGateway>(gateway));

        await Inertia.Render("Home").WithoutSsr().ExecuteAsync(context);

        Assert.Equal(0, gateway.Calls);
        Assert.Null(context.Inertia().SsrResponse);
    }

    [Fact]
    public async Task WithoutSsr_OnTheContext_SkipsTheGateway()
    {
        var gateway = new FixedGateway(Ssr);
        var context = TestHttp.Context(b => b.Services.AddSingleton<ISsrGateway>(gateway));
        context.Inertia().WithoutSsr();

        await Inertia.Render("Home").ExecuteAsync(context);

        Assert.Equal(0, gateway.Calls);
    }

    [Fact]
    public async Task HtmlTemplate_RendersServerRenderedHeadAndBody()
    {
        var context = TestHttp.Context();
        context.Inertia().SsrResponse = Ssr;
        var renderer = new HtmlTemplateRootViewRenderer(
            "<head>{{ inertia-head }}</head><body>{{ inertia }}</body>", Options.Create(new InertiaOptions()), null);

        await renderer.RenderAsync(context, Page, new Dictionary<string, object?>());

        Assert.Equal($"<head>{InertiaHtml.Head(Ssr)}</head><body>{Ssr.Body}</body>", context.Response.Body());
    }

    [Fact]
    public async Task HtmlTemplate_WithoutSsr_RendersEmptyHeadAndMountElement()
    {
        var context = TestHttp.Context();
        var renderer = new HtmlTemplateRootViewRenderer("<head>{{ inertia-head }}</head>{{ inertia }}", Options.Create(new InertiaOptions()), null);

        await renderer.RenderAsync(context, Page, new Dictionary<string, object?>());

        var html = context.Response.Body();
        Assert.StartsWith("<head></head><script data-page", html);
        Assert.EndsWith("<div id=\"app\"></div>", html);
    }

    [Fact]
    public void TagHelpers_RenderServerRenderedHeadAndBody()
    {
        var http = new DefaultHttpContext();
        http.Inertia().SsrResponse = Ssr;
        var viewData = new ViewDataDictionary<PageObject>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = Page };
        var view = new ViewContext { HttpContext = http, ViewData = viewData };

        var body = Run(new InertiaTagHelper(Options.Create(new InertiaOptions())) { ViewContext = view }, "inertia");
        var head = Run(new InertiaHeadTagHelper { ViewContext = view }, "inertia-head");

        Assert.Equal(Ssr.Body, body);
        Assert.Equal(InertiaHtml.Head(Ssr), head);
    }

    [Fact]
    public void InertiaHeadTagHelper_WithoutSsr_RendersNothing()
    {
        var view = new ViewContext { HttpContext = new DefaultHttpContext() };

        Assert.Equal("", Run(new InertiaHeadTagHelper { ViewContext = view }, "inertia-head"));
    }

    private static string Run(TagHelper helper, string name)
    {
        var context = new TagHelperContext([], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput(name, [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        helper.Process(context, output);
        Assert.Null(output.TagName);
        return output.Content.GetContent();
    }
}

public class SsrRegistrationTests : IDisposable
{
    private readonly TempWebRoot _root = new();

    public void Dispose() => _root.Dispose();

    [Fact]
    public void WithSsr_RegistersGatewayAndServer_Once()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>(_root);
        services.AddSingleton<IHostEnvironment>(_root);
        services.AddLogging();
        services.AddInertia().AddVite(o => o.UseDevServer = true).WithSsr(o => o.Url = "http://ssr:1").WithSsr();
        using var provider = services.BuildServiceProvider();

        var gateway = Assert.IsType<HttpSsrGateway>(provider.GetRequiredService<ISsrGateway>());
        Assert.Equal("http://ssr:1", provider.GetRequiredService<IOptions<SsrOptions>>().Value.Url);
        Assert.Single(provider.GetServices<IHostedService>(), s => s is SsrServer);
        Assert.EndsWith(HttpSsrGateway.DevServerEndpoint, gateway.Endpoint.ToString(), StringComparison.Ordinal);
    }
}
