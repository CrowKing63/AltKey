using System.Diagnostics;
using System.IO;

namespace AltKey.Services;

public class OskLauncherService
{
    public virtual bool IsRunning()
        => Platform.Win32.FindWindow("OSKMainClass", null) != IntPtr.Zero;

    public virtual OskToggleResult Toggle(Action sendToggleHotkey)
    {
        if (IsRunning())
        {
            sendToggleHotkey();
            return OskToggleResult.Close;
        }

        if (!TryLaunch())
            sendToggleHotkey();
        return OskToggleResult.Open;
    }

    public virtual bool TryLaunch()
    {
        foreach (var candidate in EnumerateCandidates())
        {
            if (TryLaunchCandidate(candidate))
                return true;
        }

        return false;
    }

    protected virtual IEnumerable<string> EnumerateCandidates()
    {
        var systemDirectory = Environment.SystemDirectory;
        if (!string.IsNullOrWhiteSpace(systemDirectory))
            yield return Path.Combine(systemDirectory, "osk.exe");

        var windowsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (!string.IsNullOrWhiteSpace(windowsDirectory))
            yield return Path.Combine(windowsDirectory, "System32", "osk.exe");

        yield return "osk.exe";
    }

    protected virtual bool TryLaunchCandidate(string candidate)
    {
        try
        {
            Process.Start(new ProcessStartInfo(candidate)
            {
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[OskLauncher] 실행 실패: {candidate} / {ex.Message}");
            return false;
        }
    }
}

public enum OskToggleResult
{
    Open,
    Close
}
