using System.IO;
using AltKey.Services;

namespace AltKey.Tests;

public class AppErrorLogTests : IDisposable
{
    private readonly string _tempDir;

    public AppErrorLogTests()
    {
        _tempDir = Directory.CreateTempSubdirectory("altkey-log-test").FullName;
        PathResolver.OverrideDataDir(_tempDir);
    }

    public void Dispose()
    {
        PathResolver.OverrideDataDir(null);
        TryDeleteDirectory(_tempDir);
    }

    [Fact]
    public void LogError_AppendsEntry_ToLogFile()
    {
        App.LogError(new InvalidOperationException("테스트 오류"));

        var logPath = Path.Combine(_tempDir, "altkey-error.log");
        Assert.True(File.Exists(logPath));
        var content = File.ReadAllText(logPath);
        Assert.Contains("테스트 오류", content);
    }

    [Fact]
    public void LogError_RotatesWhenLogExceedsSizeLimit()
    {
        var logPath = Path.Combine(_tempDir, "altkey-error.log");
        File.WriteAllText(logPath, new string('x', 6 * 1024 * 1024));

        App.LogError(new InvalidOperationException("회전 테스트"));

        Assert.True(File.Exists(logPath + ".old"));
        var content = File.ReadAllText(logPath);
        Assert.Contains("회전 테스트", content);
        Assert.True(content.Length < 1024 * 1024);
    }

    [Fact]
    public void LogError_KeepsOnlyOneOldGeneration()
    {
        var logPath = Path.Combine(_tempDir, "altkey-error.log");
        var oldPath = logPath + ".old";
        File.WriteAllText(logPath, new string('x', 6 * 1024 * 1024));
        File.WriteAllText(oldPath, new string('y', 6 * 1024 * 1024));

        App.LogError(new InvalidOperationException("세대 테스트"));

        Assert.Equal(new string('x', 6 * 1024 * 1024), File.ReadAllText(oldPath));
    }

    private static void TryDeleteDirectory(string path)
    {
        try { Directory.Delete(path, recursive: true); }
        catch {  }
    }
}
