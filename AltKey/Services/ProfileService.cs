using System.Diagnostics;
using System.Runtime.InteropServices;
using AltKey.Platform;

namespace AltKey.Services;

/// <summary>
/// [역할] 사용자가 현재 어떤 프로그램(메모장, 게임 등)을 쓰고 있는지 감시하는 서비스입니다.
/// [기능] 활성화된 창이 바뀌면 이를 감지하여 해당 앱에 맞는 레이아웃으로 자동 전환하거나, 관리자 권한 앱 여부를 확인합니다.
/// </summary>
public class ProfileService : IDisposable
{
    private static readonly uint OwnProcessId = (uint)Environment.ProcessId;

    private IntPtr _hook;
    private Win32.WinEventDelegate? _delegateRef; // GC 방지용 참조 보관

    public event Action<string>? ForegroundAppChanged;

    /// <summary>포그라운드 창이 바뀔 때마다 발화 — IME 감지 갱신 트리거로 쓴다.</summary>
    public event Action? ForegroundChanged;

    /// <summary>
    /// AltKey가 아닌 마지막 포그라운드 창 핸들입니다.
    /// [용도] 상단바 버튼 클릭 후 포커스가 AltKey로 옮겨진 경우, Ctrl+C 대상 앱으로 되돌릴 때 사용합니다.
    /// </summary>
    public IntPtr LastExternalForegroundHwnd { get; private set; }

    /// <summary>외부 창이 포그라운드가 된 횟수 — 패드가 실제 입력 대상인지 판별할 때 쓴다.</summary>
    public long ExternalForegroundSequence { get; private set; }
    
    /// T-2.10b: 포그라운드 앱이 관리자 권한(고 무결성 수준)일 때 발생
    public event Action? ElevatedAppDetected;

    public void Start()
    {
        _delegateRef = OnWinEvent;
        _hook = Win32.SetWinEventHook(
            0x0003,         // EVENT_SYSTEM_FOREGROUND
            0x0003,
            IntPtr.Zero,
            _delegateRef,
            0, 0,
            0x0000);        // WINEVENT_OUTOFCONTEXT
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
            
            // T-2.10b: 포그라운드 앱의 무결성 수준 확인
            if (IsProcessElevated((uint)pid))
            {
                ElevatedAppDetected?.Invoke();
            }
        }
        catch { /* 프로세스가 종료된 경우 무시 */ }
    }

    /// T-2.10b: 프로세스가 관리자 권한(고 무결성 수준)인지 확인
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
                // TokenIntegrityLevel 정보 조회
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

                    // SID의 SubAuthority에서 RID(Relative ID) 추출
                    IntPtr pSubAuthority = Win32.GetSidSubAuthority(tokenLabel.Label.Sid, 0);
                    if (pSubAuthority == IntPtr.Zero)
                        return false;

                    int integrityLevel = Marshal.ReadInt32(pSubAuthority);
                    
                    // SECURITY_MANDATORY_HIGH_RID (0x3000) 이상이면 관리자 권한으로 간주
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
