using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using AltKey.Platform;

namespace AltKey.Services;

public enum ImeState
{
    Unknown,
    Korean,
    English
}

public class ImeStateService : IDisposable
{
    private const uint QueryTimeoutMs = 50;

    private const int ToggleSettleTimeoutMs = 300;

    private const int LangIdKoKr = 0x0412;


    private ImeState _currentState = ImeState.Unknown;

    public bool LastRefreshWasOwnProcess { get; private set; }

    public ImeState CurrentState => _currentState;

    public event Action<ImeState>? StateChanged;

    private const int RefreshThrottleMs = 100;
    private DateTime _lastRefreshUtc = DateTime.MinValue;
    private DispatcherTimer? _trailingRefreshTimer;

    protected virtual int RefreshThrottleMilliseconds => RefreshThrottleMs;

    protected virtual int StabilityMatchesRequired => 2;

    private ImeState _pendingState = ImeState.Unknown;
    private int _consecutivePending = 0;

    public void Refresh() => RefreshCore(force: false);

    public void ForceRefresh() => RefreshCore(force: true);

    private void RefreshCore(bool force)
    {
        var now = DateTime.UtcNow;
        var elapsed = (now - _lastRefreshUtc).TotalMilliseconds;
        if (!force && elapsed < RefreshThrottleMilliseconds)
        {
            ScheduleTrailingRefresh(RefreshThrottleMilliseconds - elapsed);
            return;
        }
        _lastRefreshUtc = now;
        _trailingRefreshTimer?.Stop();

        var own = IsOwnProcessForeground();
        LastRefreshWasOwnProcess = own;
        if (own) return;

        var next = QueryForegroundImeState();

        if (next == ImeState.Unknown)
        {
            _pendingState = ImeState.Unknown;
            _consecutivePending = 0;
            if (next == _currentState) return;
            _currentState = next;
            StateChanged?.Invoke(next);
            return;
        }

        if (next == _currentState)
        {
            _pendingState = next;
            _consecutivePending = 1;
            return;
        }

        if (next == _pendingState)
            _consecutivePending++;
        else
        {
            _pendingState = next;
            _consecutivePending = 1;
        }

        if (_consecutivePending < StabilityMatchesRequired) return;

        _currentState = next;
        _consecutivePending = 0;
        StateChanged?.Invoke(next);
    }

    private void ScheduleTrailingRefresh(double delayMs)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || !dispatcher.CheckAccess()) return;

        _trailingRefreshTimer ??= new DispatcherTimer();
        _trailingRefreshTimer.Tick -= OnTrailingRefreshTick;
        _trailingRefreshTimer.Tick += OnTrailingRefreshTick;
        _trailingRefreshTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, delayMs));
        _trailingRefreshTimer.Stop();
        _trailingRefreshTimer.Start();
    }

    private void OnTrailingRefreshTick(object? sender, EventArgs e)
    {
        _trailingRefreshTimer?.Stop();
        Refresh();
    }

    protected virtual bool IsOwnProcessForeground()
    {
        var hwnd = Win32.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return false;
        Win32.GetWindowThreadProcessId(hwnd, out var pid);
        return pid == (uint)Environment.ProcessId;
    }

    public void Dispose()
    {
        _trailingRefreshTimer?.Stop();
        _trailingRefreshTimer = null;
    }

    public void ObserveState(ImeState state)
    {
        _pendingState = ImeState.Unknown;
        _consecutivePending = 0;
        _currentState = state;
    }


    public virtual ImeState QueryForegroundImeStateAfterToggle(ImeState preState, int timeoutMs = ToggleSettleTimeoutMs)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (true)
        {
            var s = QueryForegroundImeState();
            if (s != preState)
                return s;
            if (DateTime.UtcNow >= deadline)
                return s;
            Thread.Sleep(10);
        }
    }

    public virtual ImeState QueryForegroundImeState()
    {
        var hwnd = Win32.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return ImeState.Unknown;
        var threadId = Win32.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == (uint)Environment.ProcessId) return ImeState.Unknown;

        foreach (var candidate in EnumerateCandidates(hwnd, threadId))
        {
            var state = QueryCandidate(candidate);
            if (state != ImeState.Unknown) return state;
        }
        return ImeState.Unknown;
    }


    internal IEnumerable<IntPtr> EnumerateCandidates(IntPtr foregroundHwnd, uint? knownThreadId = null)
    {
        var set = new HashSet<IntPtr>();
        var threadId = knownThreadId ?? Win32.GetWindowThreadProcessId(foregroundHwnd, out _);
        var info = new Win32.GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<Win32.GUITHREADINFO>() };
        if (Win32.GetGUIThreadInfo(threadId, ref info))
        {
            if (info.hwndFocus != IntPtr.Zero && set.Add(info.hwndFocus)) yield return info.hwndFocus;
            if (info.hwndCaret != IntPtr.Zero && set.Add(info.hwndCaret)) yield return info.hwndCaret;
            if (info.hwndActive != IntPtr.Zero && set.Add(info.hwndActive)) yield return info.hwndActive;
        }

        foreach (var anchor in new[] { info.hwndFocus, info.hwndCaret, info.hwndActive, foregroundHwnd })
        {
            if (anchor == IntPtr.Zero) continue;
            var children = new List<IntPtr>();
            Win32.EnumChildWindows(anchor, (child, _) =>
            {
                if (child != IntPtr.Zero && Win32.ImmGetDefaultIMEWnd(child) != IntPtr.Zero && set.Add(child))
                    children.Add(child);
                return true;
            }, IntPtr.Zero);
            foreach (var child in children) yield return child;
        }

        if (foregroundHwnd != IntPtr.Zero && set.Add(foregroundHwnd)) yield return foregroundHwnd;

        var cur = foregroundHwnd;
        for (var depth = 0; depth < 3 && cur != IntPtr.Zero; depth++)
        {
            cur = Win32.GetParent(cur);
            if (cur != IntPtr.Zero && set.Add(cur)) yield return cur;
        }
        var root = Win32.GetAncestor(foregroundHwnd, Win32.GA_ROOT);
        if (root != IntPtr.Zero && set.Add(root)) yield return root;
        var owner = Win32.GetAncestor(foregroundHwnd, Win32.GA_ROOTOWNER);
        if (owner != IntPtr.Zero && set.Add(owner)) yield return owner;
    }

    internal IReadOnlyList<IntPtr> BuildCandidates(IntPtr foregroundHwnd, uint? knownThreadId = null)
        => EnumerateCandidates(foregroundHwnd, knownThreadId).ToList();


    protected virtual int? QueryThreadLanguageId(IntPtr window)
    {
        var threadId = Win32.GetWindowThreadProcessId(window, out _);
        var layout = Win32.GetKeyboardLayout(threadId);
        if (layout == IntPtr.Zero) return null;
        return (int)((ulong)layout.ToInt64() & 0xFFFF);
    }

    private ImeState QueryCandidate(IntPtr window)
    {
        if (window == IntPtr.Zero) return ImeState.Unknown;

        var imeWnd = Win32.ImmGetDefaultIMEWnd(window);
        if (imeWnd != IntPtr.Zero)
        {
            if (SendImeControl(imeWnd, Win32.IMC_GETOPENSTATUS, out var open))
            {
                if (open == 0) return DeriveState(false, null, null);
                if (SendImeControl(imeWnd, Win32.IMC_GETCONVERSIONMODE, out var conv))
                    return DeriveState(true, conv, null);
                var threadLang = QueryThreadLanguageId(window);
                if (threadLang is int lang && lang == LangIdKoKr)
                    return DeriveState(true, null, lang);
            }
        }

        var context = Win32.ImmGetContext(window);
        if (context == IntPtr.Zero)
            return ImeState.Unknown;

        try
        {
            if (!Win32.ImmGetOpenStatus(context))
                return DeriveState(false, null, null);
            int conv = 0;
            int sentence = 0;
            bool convRead = Win32.ImmGetConversionStatus(context, out conv, out sentence);
            int? conversion = convRead ? (int?)conv : null;
            int? langId = convRead ? null : (int?)Win32.ImmGetLanguageID(context);
            return DeriveState(true, conversion, langId);
        }
        finally
        {
            Win32.ImmReleaseContext(window, context);
        }
    }

    private static bool SendImeControl(IntPtr imeWnd, int msg, out int result)
    {
        result = 0;
        var hWnd = imeWnd;
        if (!Win32.SendMessageTimeout(hWnd, Win32.WM_IME_CONTROL, (IntPtr)msg, IntPtr.Zero,
                Win32.SMTO_BLOCK | Win32.SMTO_ABORTIFHUNG, QueryTimeoutMs, out var lpdwResult))
            return false;
        result = lpdwResult.ToInt32();
        return true;
    }


    public static ImeState DeriveState(bool openKnown, int? conversion, int? languageId)
    {
        if (!openKnown) return ImeState.English;

        if (conversion is int mode)
        {
            return (mode & Win32.IME_CMODE_NATIVE) != 0 ? ImeState.Korean : ImeState.English;
        }

        if (languageId is int lang && lang == LangIdKoKr)
            return ImeState.Korean;

        return ImeState.Unknown;
    }
}
