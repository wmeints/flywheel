namespace Flywheel;

/// <summary>
/// Per-response overrides of page settings.
/// </summary>
/// <param name="EncryptHistory">Overrides whether the page is encrypted in the browser history.</param>
/// <param name="ClearHistory">Clears the encrypted browser history when <c>true</c>.</param>
public sealed record PageOverrides(bool? EncryptHistory = null, bool? ClearHistory = null);
