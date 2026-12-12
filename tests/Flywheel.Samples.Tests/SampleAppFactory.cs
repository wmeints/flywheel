using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Flywheel.Samples.Tests;

/// <summary>
/// Runs a sample in memory without starting the Vite dev server: the tests only check the rendered tags.
/// Server-side rendering is off, so the result doesn't depend on a dev server that happens to be running.
/// </summary>
public sealed class SampleAppFactory<TEntryPoint> : WebApplicationFactory<TEntryPoint>
    where TEntryPoint : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<ViteOptions>(o => o.StartDevServer = false);
            services.PostConfigure<SsrOptions>(o => o.Enabled = false);
        });
}
