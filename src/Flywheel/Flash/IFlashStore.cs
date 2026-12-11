using Microsoft.AspNetCore.Http;

namespace Flywheel;

/// <summary>
/// Keeps <see cref="FlashData"/> between a redirect and the request that follows it.
/// </summary>
public interface IFlashStore
{
    /// <summary>Stores flash data for the next request.</summary>
    Task SaveAsync(HttpContext context, FlashData data, CancellationToken cancellationToken);

    /// <summary>Returns and removes the stored flash data, or <c>null</c> when there is none.</summary>
    Task<FlashData?> LoadAsync(HttpContext context, CancellationToken cancellationToken);
}
