using Microsoft.Extensions.Options;

namespace Flywheel.Tests;

public class VersionProviderTests
{
    [Fact]
    public void StaticVersionProvider_UsesOptions()
    {
        var provider = new StaticVersionProvider(Options.Create(new InertiaOptions { Version = "42" }));

        Assert.Equal("42", provider.GetVersion());
    }

    [Fact]
    public void FileHashVersionProvider_HashesFileContents()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(path, "{\"a\":1}");
            var first = new FileHashVersionProvider(path).GetVersion();
            File.WriteAllText(path, "{\"a\":2}");
            var second = new FileHashVersionProvider(path).GetVersion();

            Assert.NotNull(first);
            Assert.Matches("^[0-9a-f]{16}$", first);
            Assert.NotEqual(first, second);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FileHashVersionProvider_MissingFile_IsNull()
    {
        Assert.Null(new FileHashVersionProvider("/does/not/exist.json").GetVersion());
    }
}
