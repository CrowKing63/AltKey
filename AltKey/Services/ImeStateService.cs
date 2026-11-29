using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using AltKey.Platform;

namespace AltKey.Services;

/// <summary>
/// OS IME의 현재 상태를 판별해 알려주는 서비스입니다.
/// 창 스레드의 GUITHREADINFO(포커스/캐럿/활성 창), 기본 IME 윈도우, ImmGetContext 순서로 응답해
/// "실제로 지금 한글 또는 영문 입력이 일어나고 있는" 상태를 추적합니다.
/// 이 판별은 AltKey가 내부 서브모드를 동기화하는 데 쓰이는 참고용이며, IME를 제어하지는 않습니다.
/// 설계 문서: docs/feature-ime-detection/plan.md
/// </summary>
public enum ImeState
{
    /// <summary>판별 불가(안전한 기본값). 내부 상태를 바꾸지 않는다.</summary>
    Unknown,
    /// <summary>OS IME가 한글(조합) 모드.</summary>
    Korean,
    /// <summary>OS IME가 영문자/영어 모드.</summary>
    English
}

/// <summary>
/// OS IME 판별 서비스. 순서대로 후보 창을 노리고, 단일 DeriveState 진리원으로 결론을 낸다.
/// </summary>
public class ImeStateService : IDisposable
{
    // 외부 조회 상한 — IME가 응답하지 않아도 AltKey는 걸리지 않는다.
    private const uint QueryTimeoutMs = 50;

    // VK_HANGUL 전송 후 OS IME 상태가 반영될 때까지 대기하는 최대 시간(폴링).
    // 샌드박스/VM에서는 전환(특히 영문→한글, 즉 IME 오픈)이 SendInput 반환 직후 50ms 안에
    // 끝나지 않을 수 있어 넉넉하게 잡는다. 상태가 바뀌는 즉시 조기 반환하므로
    // 빠른 전환에는 지연이 생기지 않는다.
    private const int ToggleSettleTimeoutMs = 300;

    // ImmGetLanguageID는 LANGID(고유 언어 식별자)를 반환한다. 한국어(ko-KR) = 0x0412.
    // 일본어(ja-JP) 등 다른 국가별 조합 모드는 "NATIVE"에서 Korean으로 처리하려는 의도로는 쓰지 않는다 —
    // 문서의 "언어(하위 10비트)" 표는 한글 판별 전용으로 한정했다.
    private const int LangIdKoKr = 0x0412;

    // ── 현재 상태 / 변경 알림 ──────────────────────────────────────────────

    private ImeState _currentState = ImeState.Unknown;

    /// <summary>마지막 Refresh가 자기 창 포그라운드였는지 — 패드 복귀 시 재동기화 판단에 쓴다.</summary>
    public bool LastRefreshWasOwnProcess { get; private set; }

    /// <summary>마지막 Refresh에서 확인한 OS IME 상태.</summary>
    public ImeState CurrentState => _currentState;

    /// <summary>OS IME 상태가 실제로 바뀔 때만 발화한다.</summary>
    public event Action<ImeState>? StateChanged;

    // 400ms 타이머와 WinEvent가 거의 동시에 Refresh를 부를 수 있다.
    // 아주 짧은 간격을 두면 창 후보 순회·SendMessageTimeout 중복을 줄일 수 있다.
    // 값을 키우면 OS 조회는 줄지만 라벨 반영이 그만큼 늦어진다.
    private const int RefreshThrottleMs = 100;
    private DateTime _lastRefreshUtc = DateTime.MinValue;
    private DispatcherTimer? _trailingRefreshTimer;

    /// <summary>테스트처럼 즉시 갱신이 필요하면 0으로 재정의한다.</summary>
    protected virtual int RefreshThrottleMilliseconds => RefreshThrottleMs;

    /// <summary>
    /// 상태가 전환되었다고 인정하기 위해 연속으로 확인되어야 하는 폴링 횟수.
    /// 포커스 이동 중 GUITHREADINFO의 포커스/캐럿/활성 창 핸들이 일시적으로 흔들리면서
    /// 실제로 고정된 OS IME 상태가 Korean/English로 반복 전환되어 보이는 현상을 막는 안전망이다.
    /// 기본 2: 실제가 안정된 상태가 두 번 연속 일치하면 전환을 인정한다.
    /// </summary>
    protected virtual int StabilityMatchesRequired => 2;

    // 현재까지 연속으로 관찰한 후보 상태와 그 일치 횟수.
    private ImeState _pendingState = ImeState.Unknown;
    private int _consecutivePending = 0;

    /// <summary>
    /// 현재 OS IME 상태를 다시 조회하고, 이후 상태가 충분히 안정될 때만 StateChanged를 발화한다.
    /// 주기적 폴링에서 호출한다. Unknown은 즉시 반영한다 — 상태가 바뀐 것이 아니라 아직 못 읽은 것이라
    /// 수신자가 Unknown이면 내부 상태를 바꾸지 않는다. 한글/영문은 연속된 동일 결과가 쌓여야 인정한다.
    /// 같은 순간의 중복 호출은 throttle 뒤 한 번으로 합친다 (버리지 않고 trailing 실행).
    /// </summary>
    public void Refresh() => RefreshCore(force: false);

    /// <summary>모드 전환처럼 즉시 재조회가 필요할 때 throttle을 우회한다.</summary>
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

        // 자기 창이 포그라운드면 외부 IME를 읽을 수 없다 — 마지막 상태를 유지하고 이벤트도 발화하지 않는다.
        var own = IsOwnProcessForeground();
        LastRefreshWasOwnProcess = own;
        if (own) return;

        var next = QueryForegroundImeState();

        // 판별 불가는 즉시 반영하고 이벤트를 발화한다. 수신자가 Unknown이면 내부 상태를 바꾸지 않는다.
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

        // 아직 인정 전 한글/영문 후보를 추적한다. 진동 중에는 아무것도 발화하지 않아 라벨이 흔들리지 않는다.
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

    /// <summary>
    /// throttle 구간에 들어온 갱신을 버리지 않고 직후 한 번 더 실행한다 (trailing edge).
    /// UI 스레드에서만 타이머를 만들어 StateChanged가 UI 스레드로 발화되는 계약을 유지한다.
    /// </summary>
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

    /// <summary>현재 포그라운드가 AltKey 자기 창인지 — 외부 IME를 읽을 수 없는 상태.</summary>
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

    /// <summary>
    /// 이미 조회한 상태를 캐시에만 반영한다. 한/영 토글 폴링처럼 다시 OS를 묻지 않아도 될 때 쓴다.
    /// StateChanged는 발화하지 않는다 — 호출자가 내부 서브모드를 직접 동기화하기 때문이다.
    /// Pending 안정화 추적은 비운다. 토글이 조회해 확정한 상태는 지금 반영해야 하며,
    /// 이전 추적이 다음 안정화를 늦추면 라벨이 어긋난다.
    /// </summary>
    public void ObserveState(ImeState state)
    {
        _pendingState = ImeState.Unknown;
        _consecutivePending = 0;
        _currentState = state;
    }

    // ── 외부 진입점 ────────────────────────────────────────────────────────

    /// <summary>
    /// 한/영 키 전후에 OS IME 상태가 실제로 바뀌는지 확인하는 폴링 경로입니다.
    /// 전송 직후 한 번만 조회하면 토글 처리 전의 이전 상태를 읽으므로(가상키 모드에서 라벨이 안 바뀌는 원인),
    /// preState와 달라지는 순간까지 timeoutMs 안에서 반복 조회합니다.
    /// 기본값은 ToggleSettleTimeoutMs — 샌드박스/VM에서 전환(특히 IME 오픈)이 50ms를 넘길 수 있어 넉넉하게 잡는다.
    /// </summary>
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

    /// <summary>
    /// 현재 포그라운드 창에서 OS IME 상태를 판별한다. AltKey 자기 창은 대상으로 삼지 않는다.
    /// </summary>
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

    // ── 후보 창 구성 ──────────────────────────────────────────────────────

    /// <summary>
    /// "지금 텍스트 입력이 일어나는 창"을 신뢰도 순으로 하나씩 만든다.
    /// 앞선 후보가 답하면 자식 창 열거를 하지 않는다.
    /// </summary>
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

        // 포커스/캐럿/활성/포그라운드의 자손 중 기본 IME 윈도우를 가진 창을 앵커별로 모은다.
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

        // 포그라운드 창 자체
        if (foregroundHwnd != IntPtr.Zero && set.Add(foregroundHwnd)) yield return foregroundHwnd;

        // 부모 체인 (상위 3단계 + 루트/소유자)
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

    /// <summary>후보 목록이 필요한 호출부를 위해 지연 열거 결과를 리스트로 고정한다.</summary>
    internal IReadOnlyList<IntPtr> BuildCandidates(IntPtr foregroundHwnd, uint? knownThreadId = null)
        => EnumerateCandidates(foregroundHwnd, knownThreadId).ToList();

    // ── 개별 창 상태 읽기 ──────────────────────────────────────────────────

    /// <summary>
    /// 후보 창에서 두 단계로 묻는다: ① 기본 IME 윈도우에 WM_IME_CONTROL로 묻기,
    /// ② 실패하면 ImmGetContext 후 ImmGetOpenStatus/ImmGetConversionStatus/ImmGetLanguageID.
    /// </summary>
    /// <summary>
    /// 창 스레드의 키보드 레이아웃에서 LANGID를 읽는다. 호출 실패·데드 스레드면 null.
    /// 테스트가 이 값을 가짜로 주입할 수 있도록 protected virtual로 둔다.
    /// </summary>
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

        // ① 기본 IME 윈도우에 묻기
        var imeWnd = Win32.ImmGetDefaultIMEWnd(window);
        if (imeWnd != IntPtr.Zero)
        {
            // 열림 상태 조회 — 닫힘이면 영문
            if (SendImeControl(imeWnd, Win32.IMC_GETOPENSTATUS, out var open))
            {
                if (open == 0) return DeriveState(false, null, null);
                if (SendImeControl(imeWnd, Win32.IMC_GETCONVERSIONMODE, out var conv))
                    return DeriveState(true, conv, null);
                // 열림은 확인했는데 변환 모드 읽기가 실패 — 창 스레드 언어로 한글 여부를 판별한다.
                // 매뉴얼 IME 상태가 단순화되는 구형 IME 대응.
                var threadLang = QueryThreadLanguageId(window);
                if (threadLang is int lang && lang == LangIdKoKr)
                    return DeriveState(true, null, lang);
                // 스레드 언어로 결론 지을 수 없으면 ②로 물러난다
            }
        }

        // ② 컨텍스트에 묻기 (실제 Win32 시그니처: 반환값이 HIMC)
        var context = Win32.ImmGetContext(window);
        if (context == IntPtr.Zero)
            return ImeState.Unknown;

        try
        {
            // ImmGetOpenStatus는 반환값 자체가 열림 여부다.
            if (!Win32.ImmGetOpenStatus(context))
                return DeriveState(false, null, null);
            // 변환 모드는 비트마스크 — 읽기 실패 시에만 null로 전달
            int conv = 0;
            int sentence = 0;
            bool convRead = Win32.ImmGetConversionStatus(context, out conv, out sentence);
            int? conversion = convRead ? (int?)conv : null;
            // 변환 모드를 못 읽었을 때만 언어가 필요하다 — 읽혔으면 DeriveState가 언어를 무시한다.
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

    // ── 단일 진리원 ────────────────────────────────────────────────────────

    /// <summary>
    /// 모든 판별에서 공유하는 유일한 결론 규칙.
    /// </summary>
    /// <param name="openKnown">열림 상태(true)/닫힘(false) 여부. false면 영문으로 판별.</param>
    /// <param name="conversion">변환 모드 값(없으면 null).</param>
    /// <param name="languageId">ImmGetLanguageID 반환값(없으면 null).</param>
    public static ImeState DeriveState(bool openKnown, int? conversion, int? languageId)
    {
        // 닫힘 → 입력 자체가 영문
        if (!openKnown) return ImeState.English;

        if (conversion is int mode)
        {
            // 변환 모드는 비트마스크다. 네이티브(한글) 비트만 확인한다.
            // mode & 1 != 0 → Korean, 아니면 English.
            // (예전 == 비교는 한글 값 1을 ALPHANUMERIC(0x1)로 오해해 영어로 뒤집었다.)
            return (mode & Win32.IME_CMODE_NATIVE) != 0 ? ImeState.Korean : ImeState.English;
        }

        // 변환 모드를 못 읽는 구형/현대 IME — 언어로 한글 판별
        if (languageId is int lang && lang == LangIdKoKr)
            return ImeState.Korean;

        return ImeState.Unknown;
    }
}
