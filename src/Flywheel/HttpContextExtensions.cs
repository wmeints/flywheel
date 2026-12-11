using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Inertia helpers for <see cref="HttpContext"/>.
/// </summary>
public static class HttpContextExtensions
{
    /// <summary>Returns the Inertia state of the request.</summary>
    public static InertiaContext Inertia(this HttpContext context)
    {
        var inertia = context.Features.Get<InertiaContext>();
        if (inertia is null)
        {
            inertia = new InertiaContext(context);
            context.Features.Set(inertia);
        }

        return inertia;
    }
}
