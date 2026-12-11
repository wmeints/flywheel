using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Flywheel.IntegrationTests.Hosts;

public sealed class CreateUser
{
    [Required(ErrorMessage = "Name is required.")]
    public string? Name { get; set; }
}

/// <summary>Props used by both hosts, so minimal API and MVC behave identically.</summary>
public static class UserPages
{
    public static object IndexProps() => new
    {
        Users = new[] { new { Id = 1, Name = "Ada" } },
        Filters = Inertia.Optional(() => new { Search = "" }),
        Stats = Inertia.Defer(async () =>
        {
            await Task.Delay(1);
            return new { Total = 1 };
        }),
        Posts = Inertia.Merge(new[] { 1, 2 }).MatchOn("id"),
    };
}

/// <summary>Shares the app name with every page.</summary>
public sealed class AppNameProvider : ISharedPropsProvider
{
    public ValueTask<object?> GetSharedPropsAsync(HttpContext context) => ValueTask.FromResult<object?>(new { AppName = "Flywheel" });
}
