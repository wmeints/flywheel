using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Flywheel.Tests;

public class ValidationTests
{
    private sealed class CreateUser
    {
        [Required(ErrorMessage = "Name is required.")]
        public string? FullName { get; set; }

        [EmailAddress(ErrorMessage = "Email is invalid.")]
        public string? Email { get; set; }
    }

    [Fact]
    public void ModelState_ToInertiaErrors_FirstMessagePerFieldInCamelCase()
    {
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("FullName", "Name is required.");
        modelState.AddModelError("FullName", "Second message.");
        modelState.AddModelError("Address.Street", "Street is required.");

        var errors = modelState.ToInertiaErrors();

        Assert.Equal("Name is required.", errors["fullName"]);
        Assert.Equal("Street is required.", errors["address.street"]);
        Assert.Equal(2, errors.Count);
    }

    [Fact]
    public void ModelState_WithoutErrors_IsEmpty()
    {
        Assert.Empty(new ModelStateDictionary().ToInertiaErrors());
    }

    [Fact]
    public void TryValidate_ValidModel()
    {
        Assert.True(InertiaValidator.TryValidate(new CreateUser { FullName = "Ada" }, out var errors));
        Assert.Empty(errors);
    }

    [Fact]
    public void TryValidate_InvalidModel_ReturnsCamelCasedErrors()
    {
        Assert.False(InertiaValidator.TryValidate(new CreateUser { Email = "nope" }, out var errors));

        Assert.Equal("Name is required.", errors["fullName"]);
        Assert.Equal("Email is invalid.", errors["email"]);
    }
}
