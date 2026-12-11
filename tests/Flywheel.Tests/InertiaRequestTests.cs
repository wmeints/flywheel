using Microsoft.AspNetCore.Http;

namespace Flywheel.Tests;

public class InertiaRequestTests
{
    [Fact]
    public void PlainRequest_IsNotInertia()
    {
        var request = new DefaultHttpContext().Request;

        var inertia = InertiaRequest.From(request);

        Assert.False(inertia.IsInertia);
        Assert.Null(inertia.Version);
        Assert.Empty(inertia.PartialData);
        Assert.Empty(inertia.PartialExcept);
        Assert.Empty(inertia.Reset);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("True")]
    public void XInertiaHeader_MarksRequestAsInertia(string value)
    {
        var request = new DefaultHttpContext().Request;
        request.Headers[InertiaHeaders.Inertia] = value;

        Assert.True(InertiaRequest.From(request).IsInertia);
        Assert.True(request.IsInertia());
    }

    [Fact]
    public void ReadsVersionAndErrorBag()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers[InertiaHeaders.Inertia] = "true";
        request.Headers[InertiaHeaders.Version] = "abc123";
        request.Headers[InertiaHeaders.ErrorBag] = "createUser";

        var inertia = InertiaRequest.From(request);

        Assert.Equal("abc123", inertia.Version);
        Assert.Equal("createUser", inertia.ErrorBag);
    }

    [Fact]
    public void ReadsPartialReloadHeaders_AsTrimmedSets()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers[InertiaHeaders.Inertia] = "true";
        request.Headers[InertiaHeaders.PartialComponent] = "Users/Index";
        request.Headers[InertiaHeaders.PartialData] = "users, stats ,,";
        request.Headers[InertiaHeaders.PartialExcept] = "filters";
        request.Headers[InertiaHeaders.Reset] = "users";

        var inertia = InertiaRequest.From(request);

        Assert.Equal("Users/Index", inertia.PartialComponent);
        Assert.Equal(["stats", "users"], inertia.PartialData.Order());
        Assert.Equal(["filters"], inertia.PartialExcept);
        Assert.Equal(["users"], inertia.Reset);
    }

    [Fact]
    public void IsPartialFor_RequiresInertiaAndMatchingComponent()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers[InertiaHeaders.Inertia] = "true";
        request.Headers[InertiaHeaders.PartialComponent] = "Users/Index";

        var inertia = InertiaRequest.From(request);

        Assert.True(inertia.IsPartialFor("Users/Index"));
        Assert.False(inertia.IsPartialFor("Users/Show"));
    }

    [Fact]
    public void IsPartialFor_IsFalseWithoutInertiaHeader()
    {
        var request = new DefaultHttpContext().Request;
        request.Headers[InertiaHeaders.PartialComponent] = "Users/Index";

        Assert.False(InertiaRequest.From(request).IsPartialFor("Users/Index"));
    }
}
