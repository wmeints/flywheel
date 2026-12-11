using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Flywheel;

/// <summary>
/// Converts MVC validation results to Inertia validation errors.
/// </summary>
public static class ModelStateExtensions
{
    /// <summary>
    /// Returns the first error message of every invalid field, keyed by the field name converted with
    /// <paramref name="namingPolicy"/> (camelCase by default) so it matches the client side form fields.
    /// </summary>
    public static Dictionary<string, string> ToInertiaErrors(this ModelStateDictionary modelState, JsonNamingPolicy? namingPolicy = null)
    {
        namingPolicy ??= JsonNamingPolicy.CamelCase;
        return modelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .ToDictionary(
                entry => ErrorKeys.Convert(entry.Key, namingPolicy),
                entry => entry.Value!.Errors[0].ErrorMessage,
                StringComparer.Ordinal);
    }
}
