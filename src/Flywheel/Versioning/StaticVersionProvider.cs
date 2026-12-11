using Microsoft.Extensions.Options;

namespace Flywheel;

/// <summary>
/// Uses <see cref="InertiaOptions.Version"/> as the asset version.
/// </summary>
public sealed class StaticVersionProvider(IOptions<InertiaOptions> options) : IVersionProvider
{
    /// <inheritdoc />
    public string? GetVersion() => options.Value.Version;
}
