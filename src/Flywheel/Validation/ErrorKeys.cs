using System.Text.Json;

namespace Flywheel;

internal static class ErrorKeys
{
    /// <summary>Converts a property path like <c>Address.Street</c> to the client's naming: <c>address.street</c>.</summary>
    public static string Convert(string key, JsonNamingPolicy? namingPolicy) =>
        namingPolicy is null ? key : string.Join('.', key.Split('.').Select(namingPolicy.ConvertName));
}
