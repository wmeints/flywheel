using System.Text.Json;
using System.Text.Encodings.Web;

namespace Flywheel.Tests;

public class PageSerializerTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private static PageObject Page(Dictionary<string, object?>? props = null) => new()
    {
        Component = "Users/Index",
        Props = props ?? new() { ["errors"] = new Dictionary<string, string>() },
        Url = "/users?page=2",
        Version = "v1",
    };

    [Fact]
    public void Serialize_WritesProtocolFieldsInCamelCase()
    {
        using var json = JsonDocument.Parse(PageSerializer.Serialize(Page(), Web));
        var root = json.RootElement;

        Assert.Equal("Users/Index", root.GetProperty("component").GetString());
        Assert.Equal("/users?page=2", root.GetProperty("url").GetString());
        Assert.Equal("v1", root.GetProperty("version").GetString());
        Assert.False(root.GetProperty("encryptHistory").GetBoolean());
        Assert.False(root.GetProperty("clearHistory").GetBoolean());
        Assert.Equal(JsonValueKind.Object, root.GetProperty("props").GetProperty("errors").ValueKind);
    }

    [Fact]
    public void Serialize_WritesNullVersion()
    {
        var page = Page() with { Version = null };

        using var json = JsonDocument.Parse(PageSerializer.Serialize(page, Web));

        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("version").ValueKind);
    }

    [Fact]
    public void Serialize_OmitsEmptyOptionalMetadata()
    {
        using var json = JsonDocument.Parse(PageSerializer.Serialize(Page(), Web));
        var root = json.RootElement;

        foreach (var name in new[] { "deferredProps", "mergeProps", "prependProps", "deepMergeProps", "matchPropsOn", "flash" })
        {
            Assert.False(root.TryGetProperty(name, out _), $"{name} should be omitted");
        }
    }

    [Fact]
    public void Serialize_WritesMetadataWhenPresent()
    {
        var page = Page() with
        {
            DeferredProps = new Dictionary<string, List<string>> { ["default"] = ["stats"] },
            MergeProps = ["posts"],
            MatchPropsOn = ["posts.id"],
            Flash = new Dictionary<string, object?> { ["message"] = "Saved" },
        };

        using var json = JsonDocument.Parse(PageSerializer.Serialize(page, Web));
        var root = json.RootElement;

        Assert.Equal("stats", root.GetProperty("deferredProps").GetProperty("default")[0].GetString());
        Assert.Equal("posts", root.GetProperty("mergeProps")[0].GetString());
        Assert.Equal("posts.id", root.GetProperty("matchPropsOn")[0].GetString());
        Assert.Equal("Saved", root.GetProperty("flash").GetProperty("message").GetString());
    }

    [Fact]
    public void Serialize_PropKeysAreKeptAsIs_ButNestedObjectsFollowSerializerOptions()
    {
        var page = Page(new() { ["UserList"] = new[] { new { FirstName = "Ada" } } });

        var json = PageSerializer.Serialize(page, Web);

        Assert.Contains("\"UserList\":[{\"firstName\":\"Ada\"}]", json);
    }

    [Fact]
    public void SerializeForHtml_EscapesScriptBreakingCharacters_EvenWithRelaxedEncoder()
    {
        var relaxed = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var page = Page(new() { ["bio"] = "</script><script>alert(1)</script>" });

        var html = PageSerializer.SerializeForHtml(page, relaxed);

        Assert.DoesNotContain("<", html);
        using var json = JsonDocument.Parse(html);
        Assert.Equal("</script><script>alert(1)</script>", json.RootElement.GetProperty("props").GetProperty("bio").GetString());
    }
}
