using Flywheel;

namespace Microsoft.AspNetCore.Builder;

/// <summary>
/// Adds the Inertia middleware to the request pipeline.
/// </summary>
public static class InertiaApplicationBuilderExtensions
{
    /// <summary>
    /// Adds <see cref="InertiaMiddleware"/>. Call it after <c>UseSession()</c> (flash data and validation errors
    /// are kept in the session) and before the endpoints that render Inertia pages.
    /// </summary>
    public static IApplicationBuilder UseInertia(this IApplicationBuilder app) => app.UseMiddleware<InertiaMiddleware>();
}
