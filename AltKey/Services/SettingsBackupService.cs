using System;
using System.IO;
using System.IO.Compression;

namespace AltKey.Services;

public sealed class SettingsBackupService
{
    private readonly string _dataDir;

    public SettingsBackupService(string? dataDir = null) =>
        _dataDir = dataDir ?? PathResolver.DataDir;

    private static readonly string[] RootFilePatterns =
    [
        "config.json",
        "scratchpad.json",
        "clipboard_history.json",
        "user-words.*.json",
        "user-bigrams.*.json",
    ];

    private static readonly string[] ResetDeletionPatterns =
    [
        "scratchpad.json",
        "clipboard_history.json",
        "user-words.*.json",
        "user-bigrams.*.json",
    ];

    public string CreateBackup(string destZipPath)
    {
        Directory.CreateDirectory(_dataDir);
        if (File.Exists(destZipPath)) File.Delete(destZipPath);

        using var stream = new FileStream(destZipPath, FileMode.Create);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
        foreach (var pattern in RootFilePatterns)
        {
            foreach (var file in Directory.EnumerateFiles(_dataDir, pattern))
                zip.CreateEntryFromFile(file, ToEntryName(file));
        }

        var layoutsDir = Path.Combine(_dataDir, "layouts");
        if (Directory.Exists(layoutsDir))
        {
            foreach (var file in Directory.EnumerateFiles(layoutsDir, "*", SearchOption.AllDirectories))
                zip.CreateEntryFromFile(file, ToEntryName(file));
        }

        return destZipPath;
    }

    public void RestoreFromZip(string zipPath)
    {
        ValidateBackup(zipPath);

        Directory.CreateDirectory(_dataDir);

        DeleteCustomLayouts();

        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var entry in zip.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            var target = SafeTargetPath(entry.FullName);
            var dir = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            entry.ExtractToFile(target, overwrite: true);
        }
    }

    public static void ValidateBackup(string zipPath)
    {
        if (!File.Exists(zipPath))
            throw new InvalidDataException("파일을 찾을 수 없습니다.");

        ZipArchive zip;
        try
        {
            zip = ZipFile.OpenRead(zipPath);
        }
        catch (InvalidDataException)
        {
            throw new InvalidDataException("압축 파일을 열 수 없습니다(파일이 손상된 것 같습니다).");
        }
        catch (InvalidOperationException)
        {
            throw new InvalidDataException("ZIP 압축 파일이 아닙니다.");
        }

        using (zip)
        {
            var entries = zip.Entries;
            if (!entries.Any(e => IsEntry(e, "config.json")) &&
                !entries.Any(e => EntryDir(e) == "layouts"))
            {
                throw new InvalidDataException("AltKey 백업 파일이 아닙니다. '사용자 설정 백업'으로 만든 ZIP 파일을 선택해주세요.");
            }
        }
    }

    public void ResetUserSettings()
    {
        foreach (var pattern in ResetDeletionPatterns)
        {
            foreach (var file in Directory.EnumerateFiles(_dataDir, pattern))
                File.Delete(file);
        }

        DeleteCustomLayouts();
    }

    private void DeleteCustomLayouts()
    {
        var layoutsDir = Path.Combine(_dataDir, "layouts");
        if (!Directory.Exists(layoutsDir)) return;

        foreach (var file in Directory.EnumerateFiles(layoutsDir, "*.json"))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (!LayoutService.IsBuiltin(name)) File.Delete(file);
        }
    }


    private string ToEntryName(string filePath) =>
        Path.GetRelativePath(_dataDir, filePath).Replace('\\', '/');

    private static string EntryDir(ZipArchiveEntry entry)
    {
        var name = entry.FullName.Replace('\\', '/').TrimStart('/');
        var slash = name.LastIndexOf('/');
        return slash < 0 ? "" : name[..slash];
    }

    private static bool IsEntry(ZipArchiveEntry entry, string relativeName) =>
        EntryDir(entry) == "" &&
        string.Equals(Path.GetFileName(entry.FullName), relativeName, StringComparison.OrdinalIgnoreCase);

    private string SafeTargetPath(string entryName)
    {
        var normalized = entryName.Replace('\\', '/').TrimStart('/');
        if (string.IsNullOrEmpty(normalized))
            throw new InvalidDataException($"백업 파일에 허용되지 않는 경로가 포함되어 있습니다: {entryName}");

        var root = Path.GetFullPath(_dataDir) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(Path.Combine(root, normalized));
        if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"백업 파일에 허용되지 않는 경로가 포함되어 있습니다: {entryName}");

        return target;
    }
}
