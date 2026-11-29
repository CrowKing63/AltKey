using AltKey.Services;

namespace AltKey.Tests;

public class PathResolverMsixTests
{
    [Fact]
    public void IsMsixPath_store_path_returns_true()
    {
        var storeExeDir = @"C:\Program Files\WindowsApps\CrowKing63.AltKey_1.1.12.0_x64__pqr5k4m8wqz7j";
        Assert.True(PathResolver.IsMsixPath(storeExeDir));
    }

    [Fact]
    public void IsMsixPath_regular_program_files_path_returns_false()
    {
        var installedExeDir = @"C:\Program Files\AltKey";
        Assert.False(PathResolver.IsMsixPath(installedExeDir));
    }

    [Fact]
    public void IsMsixPath_portable_path_returns_false()
    {
        var portableExeDir = @"C:\Users\uitaek\AltKey-Portable";
        Assert.False(PathResolver.IsMsixPath(portableExeDir));
    }

    [Fact]
    public void IsMsixPath_is_case_insensitive()
    {
        var lowerCaseStoreExeDir = @"c:\program files\windowsapps\CrowKing63.AltKey_1.0_x64__abc";
        Assert.True(PathResolver.IsMsixPath(lowerCaseStoreExeDir));
    }

    [Fact]
    public void IsMsixPath_bare_windowsapps_substring_is_not_enough()
    {
        var path = @"C:\Users\uitaek\MyWindowsAppsBackup";
        Assert.False(PathResolver.IsMsixPath(path));
    }

    [Fact]
    public void IsPortablePath_store_like_path_with_config_json_returns_false()
    {
        var dir = Path.Combine(Path.GetTempPath(), "WindowsApps", "altkey-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "config.json"), "{}");
        try
        {
            Assert.True(PathResolver.IsMsixPath(dir));
            Assert.False(PathResolver.IsPortablePath(dir));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void IsPortablePath_regular_path_with_config_json_returns_true()
    {
        var dir = CreateTempDirWithConfig();
        try
        {
            Assert.True(PathResolver.IsPortablePath(dir));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void IsPortablePath_regular_path_without_config_json_returns_false()
    {
        var dir = Path.Combine(Path.GetTempPath(), "altkey-portable-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            Assert.False(PathResolver.IsPortablePath(dir));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    private static string CreateTempDirWithConfig()
    {
        var dir = Path.Combine(Path.GetTempPath(), "altkey-portable-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "config.json"), "{}");
        return dir;
    }
}
