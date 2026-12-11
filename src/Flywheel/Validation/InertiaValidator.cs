using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Flywheel;

/// <summary>
/// Validates models with data annotations and returns the result as Inertia validation errors. Useful in
/// minimal API endpoints, which have no <c>ModelState</c>.
/// </summary>
public static class InertiaValidator
{
    /// <summary>
    /// Validates all properties of <paramref name="model"/>. <paramref name="errors"/> holds the first message per
    /// invalid field, keyed by the field name converted with <paramref name="namingPolicy"/> (camelCase by default).
    /// </summary>
    [RequiresUnreferencedCode("Data annotations validation uses reflection.")]
    public static bool TryValidate(object model, out Dictionary<string, string> errors, JsonNamingPolicy? namingPolicy = null)
    {
        namingPolicy ??= JsonNamingPolicy.CamelCase;
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        errors = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var result in results)
        {
            foreach (var member in result.MemberNames.DefaultIfEmpty(""))
            {
                errors.TryAdd(ErrorKeys.Convert(member, namingPolicy), result.ErrorMessage ?? "Invalid value.");
            }
        }

        return errors.Count == 0;
    }
}
