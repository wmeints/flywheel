using System.Security.Cryptography;

namespace Flywheel;

/// <summary>
/// Uses a hash of a file, typically a bundler manifest, as the asset version. The hash is computed once.
/// </summary>
public sealed class FileHashVersionProvider(string path) : IVersionProvider
{
    private readonly Lazy<string?> _version = new(() => Compute(path));

    /// <inheritdoc />
    public string? GetVersion() => _version.Value;

    private static string? Compute(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var hash = SHA256.HashData(File.ReadAllBytes(path));
        return Convert.ToHexStringLower(hash.AsSpan(0, 8));
    }
}
