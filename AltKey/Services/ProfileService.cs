using System.Diagnostics;
using System.Runtime.InteropServices;
using AltKey.Platform;

namespace AltKey.Services;

public class ProfileService : IDisposable
{
    private static readonly uint OwnProcessId = (uint)Environment.ProcessId;

    private IntPtr _hook;
    private Win32.WinEventDelegate? _delegateRef;

    public event Action<string>? ForegroundAppChanged;

    public event Action? ForegroundChanged;

    public IntPtr LastExternalForegroundHwnd { get; private set; }

    public long ExternalForegroundSequence { get; private set; }
    
    public event Action? ElevatedAppDetected;

    public void Start()
    {
        _delegateRef = OnWinEvent;
        _hook = Win32.SetWinEventHook(
            0x0003,
            0x0003,
            IntPtr.Zero,
            _delegateRef,
            0, 0,
            0x0000);
    }

    private void OnWinEvent(IntPtr hook, uint evt, IntPtr hwnd,
        int idObj, int idChild, uint thread, uint time)
    {
        if (hwnd == IntPtr.Zero) return;
        ForegroundChanged?.Invoke();
        Win32.GetWindowThreadProcessId(hwnd, out var pid);
        try
        {
            if (pid != OwnProcessId)
            {
                LastExternalForegroundHwnd = hwnd;
                ExternalForegroundSequence++;
            }

            using var proc = Process.GetProcessById((int)pid);
            ForegroundAppChanged?.Invoke(proc.ProcessName.ToLower() + ".exe");
            
            if (IsProcessElevated((uint)pid))
            {
                ElevatedAppDetected?.Invoke();
            }
        }
        catch {  }
    }

    private static bool IsProcessElevated(uint processId)
    {
        IntPtr hProcess = Win32.OpenProcess(Win32.PROCESS_QUERY_INFORMATION, false, processId);
        if (hProcess == IntPtr.Zero)
            return false;

        try
        {
            if (!Win32.OpenProcessToken(hProcess, Win32.TOKEN_QUERY, out IntPtr hToken))
                return false;

            try
            {
                uint dwLength = 0;
                Win32.GetTokenInformation(hToken, Win32.TOKEN_INFORMATION_CLASS.TokenIntegrityLevel, IntPtr.Zero, 0, out dwLength);
                
                if (dwLength == 0 || dwLength > 1024)
                    return false;

                IntPtr pTokenInfo = Marshal.AllocHGlobal((int)dwLength);
                try
                {
                    if (!Win32.GetTokenInformation(hToken, Win32.TOKEN_INFORMATION_CLASS.TokenIntegrityLevel, pTokenInfo, dwLength, out _))
                        return false;

                    var tokenLabel = Marshal.PtrToStructure<Win32.TOKEN_MANDATORY_LABEL>(pTokenInfo);
                    if (tokenLabel.Label.Sid == IntPtr.Zero)
                        return false;

                    IntPtr pSubAuthority = Win32.GetSidSubAuthority(tokenLabel.Label.Sid, 0);
                    if (pSubAuthority == IntPtr.Zero)
                        return false;

                    int integrityLevel = Marshal.ReadInt32(pSubAuthority);
                    
                    return integrityLevel >= 0x3000;
                }
                finally
                {
                    Marshal.FreeHGlobal(pTokenInfo);
                }
            }
            finally
            {
                Win32.CloseHandle(hToken);
            }
        }
        catch
        {
            return false;
        }
        finally
        {
            Win32.CloseHandle(hProcess);
        }
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
            Win32.UnhookWinEvent(_hook);
    }
}
