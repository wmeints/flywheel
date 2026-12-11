namespace Flywheel;

/// <summary>
/// Provides the current asset version. When the client reports another version, it reloads the page.
/// </summary>
public interface IVersionProvider
{
    /// <summary>Returns the current asset version, or <c>null</c> when assets are not versioned.</summary>
    string? GetVersion();
}
