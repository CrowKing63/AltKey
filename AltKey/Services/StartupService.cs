using Microsoft.Win32;
using System.Diagnostics;

namespace AltKey.Services;

public class StartupService
{
    private const string RegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "AltKey";

    public static bool IsPackaged
    {
        get
        {
            return Environment.ProcessPath?.Contains("WindowsApps", StringComparison.OrdinalIgnoreCase) == true;
        }
    }

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegPath, writable: false);
            if (key?.GetValue(AppName) is not string rawValue) return false;
            var normalizedValue = rawValue.Trim('"');
            return normalizedValue.Equals(ExePath, StringComparison.OrdinalIgnoreCase);
        }
    }

    public void Enable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegPath, writable: true)
            ?? throw new InvalidOperationException("레지스트리 키를 열 수 없습니다.");
        key.SetValue(AppName, $"\"{ExePath}\"");
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RegPath, writable: true);
        key?.DeleteValue(AppName, throwOnMissingValue: false);
    }

    private static string ExePath
    {
        get
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath))
                return processPath;

            try
            {
                return Process.GetCurrentProcess().MainModule?.FileName
                    ?? throw new InvalidOperationException("실행 파일 경로를 확인할 수 없습니다.");
            }
            catch
            {
                throw new InvalidOperationException("실행 파일 경로를 확인할 수 없습니다.");
            }
        }
    }
}
