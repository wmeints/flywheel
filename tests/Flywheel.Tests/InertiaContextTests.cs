using Microsoft.AspNetCore.Http;

namespace Flywheel.Tests;

public class InertiaContextTests
{
    [Fact]
    public void Inertia_ReturnsSameInstancePerRequest()
    {
        var context = new DefaultHttpContext();

        Assert.Same(context.Inertia(), context.Inertia());
        Assert.NotSame(context.Inertia(), new DefaultHttpContext().Inertia());
    }

    [Fact]
    public void Request_ReflectsHeaders()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[InertiaHeaders.Inertia] = "true";

        Assert.True(context.Inertia().Request.IsInertia);
    }

    [Fact]
    public void Share_AddsAndOverwritesSharedProps()
    {
        var inertia = new DefaultHttpContext().Inertia();

        inertia.Share("user", "Ada").Share("user", "Grace").Share("app", "Flywheel");

        Assert.Equal("Grace", inertia.SharedProps["user"]);
        Assert.Equal("Flywheel", inertia.SharedProps["app"]);
    }

    [Fact]
    public void Flash_AndErrors_Accumulate()
    {
        var inertia = new DefaultHttpContext().Inertia();

        inertia.Flash("message", "Saved")
            .WithErrors(new Dictionary<string, string> { ["name"] = "Required" })
            .WithError("email", "Invalid");

        Assert.Equal("Saved", inertia.FlashData.Flash["message"]);
        Assert.Equal("Required", inertia.FlashData.Errors["name"]);
        Assert.Equal("Invalid", inertia.FlashData.Errors["email"]);
    }

    [Fact]
    public void Restore_MergesPreviouslyStoredFlashData()
    {
        var inertia = new DefaultHttpContext().Inertia();
        inertia.Flash("now", 1);

        inertia.Restore(new FlashData(
            new Dictionary<string, object?> { ["name"] = "Required" },
            new Dictionary<string, object?> { ["before"] = 0 }));

        Assert.Equal(0, inertia.FlashData.Flash["before"]);
        Assert.Equal(1, inertia.FlashData.Flash["now"]);
        Assert.Equal("Required", inertia.FlashData.Errors["name"]);
    }

    [Fact]
    public void HistoryFlags()
    {
        var inertia = new DefaultHttpContext().Inertia();

        Assert.Null(inertia.EncryptHistoryOverride);
        Assert.False(inertia.ShouldClearHistory);

        inertia.EncryptHistory().ClearHistory();

        Assert.True(inertia.EncryptHistoryOverride);
        Assert.True(inertia.ShouldClearHistory);
    }
}
