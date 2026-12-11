namespace Flywheel;

/// <summary>
/// How the client combines a prop with the value it already has.
/// </summary>
public enum MergeStrategy
{
    /// <summary>The prop replaces the client side value.</summary>
    None,

    /// <summary>Arrays are appended to the client side value.</summary>
    Append,

    /// <summary>Arrays are prepended to the client side value.</summary>
    Prepend,

    /// <summary>Objects are merged recursively with the client side value.</summary>
    Deep,
}
