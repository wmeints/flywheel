using System.Text.Json;

namespace Flywheel.Tests;

public class PropsDictionaryTests
{
    private sealed class UserProps
    {
        public string Name { get; init; } = "Ada";
        public int LoginCount { get; init; } = 3;
        private string Secret { get; } = "hidden";
        public static string Shared => "static";
    }

    [Fact]
    public void Null_GivesEmptyDictionary()
    {
        Assert.Empty(PropsDictionary.From(null, JsonNamingPolicy.CamelCase));
    }

    [Fact]
    public void AnonymousObject_UsesNamingPolicyForTopLevelKeys()
    {
        var props = PropsDictionary.From(new { UserName = "Ada", Count = 2 }, JsonNamingPolicy.CamelCase);

        Assert.Equal(["userName", "count"], props.Keys);
        Assert.Equal("Ada", props["userName"]);
        Assert.Equal(2, props["count"]);
    }

    [Fact]
    public void WithoutNamingPolicy_KeepsPropertyNames()
    {
        var props = PropsDictionary.From(new { UserName = "Ada" }, null);

        Assert.Equal(["UserName"], props.Keys);
    }

    [Fact]
    public void Poco_OnlyPublicInstanceProperties()
    {
        var props = PropsDictionary.From(new UserProps(), JsonNamingPolicy.CamelCase);

        Assert.Equal(["name", "loginCount"], props.Keys);
    }

    [Fact]
    public void Dictionary_KeysAreKeptAsIs()
    {
        var source = new Dictionary<string, object?> { ["UserName"] = "Ada", ["count"] = 1 };

        var props = PropsDictionary.From(source, JsonNamingPolicy.CamelCase);

        Assert.Equal(["UserName", "count"], props.Keys);
        Assert.NotSame(source, props);
    }

    [Fact]
    public void ReadOnlyDictionary_IsCopied()
    {
        IReadOnlyDictionary<string, object?> source = new Dictionary<string, object?> { ["a"] = 1 };

        Assert.Equal(1, PropsDictionary.From(source, null)["a"]);
    }

    [Fact]
    public void GenericDictionaryOfOtherValueType_IsSupported()
    {
        var source = new Dictionary<string, string> { ["title"] = "Hello" };

        Assert.Equal("Hello", PropsDictionary.From(source, null)["title"]);
    }
}
