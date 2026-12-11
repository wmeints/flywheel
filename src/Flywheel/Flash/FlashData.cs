namespace Flywheel;

/// <summary>
/// Validation errors and flash messages that survive exactly one redirect.
/// </summary>
/// <param name="Errors">Validation errors by field.</param>
/// <param name="Flash">One-time flash data.</param>
public sealed record FlashData(IReadOnlyDictionary<string, object?> Errors, IReadOnlyDictionary<string, object?> Flash)
{
    /// <summary>No errors and no flash data.</summary>
    public static FlashData Empty { get; } = new(new Dictionary<string, object?>(), new Dictionary<string, object?>());

    /// <summary>Whether there are neither errors nor flash data.</summary>
    public bool IsEmpty => Errors.Count == 0 && Flash.Count == 0;
}
