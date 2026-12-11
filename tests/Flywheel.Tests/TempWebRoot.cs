using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Flywheel.Tests;

/// <summary>A throw-away content root with a wwwroot folder, plus a matching <see cref="IWebHostEnvironment"/>.</summary>
internal sealed class TempWebRoot : IDisposable, IWebHostEnvironment
{
    public TempWebRoot(string environment = "Production")
    {
        ContentRootPath = Directory.CreateTempSubdirectory("flywheel-").FullName;
        WebRootPath = Path.Combine(ContentRootPath, "wwwroot");
        Directory.CreateDirectory(WebRootPath);
        EnvironmentName = environment;
    }

    public string WebRootPath { get; set; }
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string ApplicationName { get; set; } = typeof(TempWebRoot).Assembly.GetName().Name!;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string ContentRootPath { get; set; }
    public string EnvironmentName { get; set; }

    public string Write(string relativePath, string content)
    {
        var path = Path.Combine(ContentRootPath, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose() => Directory.Delete(ContentRootPath, recursive: true);
}
