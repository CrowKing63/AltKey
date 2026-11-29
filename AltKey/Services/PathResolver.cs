using System.IO;

namespace AltKey.Services;

public static class PathResolver
{
    private static readonly string _exeDir =
        Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? "";
    private static string? _overrideDataDir;

    public static string ExeDir => _exeDir;

    public static bool IsPortable => IsPortablePath(_exeDir);

    internal static bool IsPortablePath(string exeDir) =>
        !IsMsixPath(exeDir) && File.Exists(Path.Combine(exeDir, "config.json"));

    public static bool IsMsix => IsMsixPath(_exeDir);

    internal static bool IsMsixPath(string exeDir) =>
        exeDir.Contains(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase);

    public static void OverrideDataDir(string? dataDir)
    {
        _overrideDataDir = string.IsNullOrWhiteSpace(dataDir) ? null : dataDir;
    }

    public static string DataDir => !string.IsNullOrWhiteSpace(_overrideDataDir)
        ? _overrideDataDir
        : IsPortable
            ? _exeDir
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "AltKey");

    public static string LayoutsDir => Path.Combine(DataDir, "layouts");
    public static string ConfigPath  => Path.Combine(DataDir, "config.json");

    public static string ToolsExePath
    {
        get
        {
            var sameDirectory = Path.Combine(_exeDir, "AltKey.Tools.exe");
            if (File.Exists(sameDirectory))
            {
                return sameDirectory;
            }

            var toolsSubDirectory = Path.Combine(_exeDir, "Tools", "AltKey.Tools.exe");
            if (File.Exists(toolsSubDirectory))
            {
                return toolsSubDirectory;
            }

            var projectRoot = Directory.GetParent(_exeDir)?.Parent?.Parent?.Parent?.FullName;
            if (!string.IsNullOrEmpty(projectRoot))
            {
                var configurationName = new DirectoryInfo(_exeDir).Parent?.Parent?.Name;
                var tfmName = new DirectoryInfo(_exeDir).Parent?.Name;
                if (!string.IsNullOrEmpty(configurationName) && !string.IsNullOrEmpty(tfmName))
                {
                    var developmentPath = Path.Combine(
                        projectRoot,
                        "AltKey.Tools",
                        "bin",
                        configurationName,
                        tfmName,
                        "AltKey.Tools.exe");

                    if (File.Exists(developmentPath))
                    {
                        return developmentPath;
                    }
                }
            }

            return sameDirectory;
        }
    }
}
