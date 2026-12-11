using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace Flywheel;

/// <summary>
/// Stores flash data in the ASP.NET Core session. Does nothing when the session middleware is not used.
/// </summary>
public sealed class SessionFlashStore : IFlashStore
{
    private const string Key = "__flywheel.flash";

    /// <inheritdoc />
    public async Task SaveAsync(HttpContext context, FlashData data, CancellationToken cancellationToken)
    {
        if (data.IsEmpty || GetSession(context) is not { } session)
        {
            return;
        }

        await session.LoadAsync(cancellationToken).ConfigureAwait(false);
        session.Set(Key, JsonSerializer.SerializeToUtf8Bytes(data));
    }

    /// <inheritdoc />
    public async Task<FlashData?> LoadAsync(HttpContext context, CancellationToken cancellationToken)
    {
        if (GetSession(context) is not { } session)
        {
            return null;
        }

        await session.LoadAsync(cancellationToken).ConfigureAwait(false);
        if (!session.TryGetValue(Key, out var bytes))
        {
            return null;
        }

        session.Remove(Key);
        return JsonSerializer.Deserialize<FlashData>(bytes);
    }

    private static ISession? GetSession(HttpContext context) => context.Features.Get<ISessionFeature>()?.Session;
}
