using System.Collections;
using System.Reflection;
using System.Text.Json;

namespace Flywheel;

/// <summary>
/// Converts the props passed to <c>Inertia.Render</c> into a dictionary.
/// </summary>
internal static class PropsDictionary
{
    /// <summary>
    /// Dictionaries are copied with their keys unchanged. For other objects every public instance property
    /// becomes a prop, named with <paramref name="namingPolicy"/>.
    /// </summary>
    public static Dictionary<string, object?> From(object? props, JsonNamingPolicy? namingPolicy) => props switch
    {
        null => [],
        IEnumerable<KeyValuePair<string, object?>> pairs => new Dictionary<string, object?>(pairs, StringComparer.Ordinal),
        IDictionary dictionary => FromDictionary(dictionary),
        _ => FromProperties(props, namingPolicy),
    };

    private static Dictionary<string, object?> FromDictionary(IDictionary dictionary)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        var enumerator = dictionary.GetEnumerator();
        while (enumerator.MoveNext())
        {
            result[enumerator.Key.ToString()!] = enumerator.Value;
        }

        return result;
    }

    private static Dictionary<string, object?> FromProperties(object props, JsonNamingPolicy? namingPolicy)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in props.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.CanRead && property.GetIndexParameters().Length == 0)
            {
                result[namingPolicy?.ConvertName(property.Name) ?? property.Name] = property.GetValue(props);
            }
        }

        return result;
    }
}
