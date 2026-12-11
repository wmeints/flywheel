using Microsoft.AspNetCore.Http;

namespace Flywheel.Samples.Shared;

/// <summary>Props every page of the samples gets.</summary>
public sealed class SampleSharedProps(string frontend) : ISharedPropsProvider
{
    public ValueTask<object?> GetSharedPropsAsync(HttpContext context) =>
        ValueTask.FromResult<object?>(new { App = new { Name = "Flywheel", Frontend = frontend } });
}
