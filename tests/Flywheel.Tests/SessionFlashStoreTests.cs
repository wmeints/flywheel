using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace Flywheel.Tests;

public class SessionFlashStoreTests
{
    private readonly SessionFlashStore _store = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task SavedData_IsLoadedOnce()
    {
        var session = new FakeSession();
        var data = new FlashData(
            Errors: new Dictionary<string, object?> { ["name"] = "Required" },
            Flash: new Dictionary<string, object?> { ["message"] = "Saved" });

        await _store.SaveAsync(FakeSession.AttachTo(new DefaultHttpContext(), session), data, _ct);

        var loaded = await _store.LoadAsync(FakeSession.AttachTo(new DefaultHttpContext(), session), _ct);
        Assert.NotNull(loaded);
        Assert.Equal("Required", ((JsonElement)loaded.Errors["name"]!).GetString());
        Assert.Equal("Saved", ((JsonElement)loaded.Flash["message"]!).GetString());

        Assert.Null(await _store.LoadAsync(FakeSession.AttachTo(new DefaultHttpContext(), session), _ct));
    }

    [Fact]
    public async Task EmptyData_IsNotStored()
    {
        var session = new FakeSession();

        await _store.SaveAsync(FakeSession.AttachTo(new DefaultHttpContext(), session), FlashData.Empty, _ct);

        Assert.Empty(session.Keys);
    }

    [Fact]
    public async Task WithoutSession_DoesNothing()
    {
        var context = new DefaultHttpContext();
        var data = new FlashData(new Dictionary<string, object?> { ["a"] = "b" }, new Dictionary<string, object?>());

        await _store.SaveAsync(context, data, _ct);

        Assert.Null(await _store.LoadAsync(context, _ct));
    }
}
