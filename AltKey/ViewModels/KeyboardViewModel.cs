using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Threading;
using AltKey.Models;
using AltKey.Platform;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AltKey.ViewModels;

public partial class KeyRowVm : ObservableObject
{
    public KeyRowVm(int sharedRowIndex, double heightRatio, IReadOnlyList<KeySlotVm> keys)
    {
        SharedRowIndex = sharedRowIndex;
        HeightRatio = heightRatio;
        Keys = keys;
    }

    public int SharedRowIndex { get; }
    public double HeightRatio { get; }
    public IReadOnlyList<KeySlotVm> Keys { get; }

    [ObservableProperty]
    private double pixelHeight;
}

public record KeyColumnVm(double Gap, IReadOnlyList<KeyRowVm> Rows);

public class KeySlotVm(KeySlot slot, AutoCompleteService autoComplete) : ObservableObject
{
    public KeySlot Slot { get; } = slot;
    public string StyleKey => Slot.StyleKey;
    public bool HasSoftAccentStyle => string.Equals(StyleKey, EditableKeySlotVm.SoftAccentStyleKey, StringComparison.Ordinal);
    public double Width  { get; } = slot.Width;
    public double Height { get; } = slot.Height;

    private bool _isSticky;
    private bool _isLocked;
    private bool _isA11yFocused;
    private bool _isToggleHeld;
    private FunctionLayerState _functionLayerState;
    private bool _showShiftLabels;
    private bool _isCapsLockOn;
    public bool IsSticky { get => _isSticky; set => SetProperty(ref _isSticky, value); }
    public bool IsLocked { get => _isLocked; set => SetProperty(ref _isLocked, value); }
    public bool IsA11yFocused { get => _isA11yFocused; set => SetProperty(ref _isA11yFocused, value); }
    public bool IsToggleHeld { get => _isToggleHeld; set => SetProperty(ref _isToggleHeld, value); }
    public bool IsFunctionOneShot => _functionLayerState == FunctionLayerState.OneShot;
    public bool IsFunctionLocked => _functionLayerState == FunctionLayerState.Locked;
    public bool HasFunctionLayerAccent => IsFunctionLayerToggle || Slot.FunctionAction is not null;

    public VirtualKeyCode? StickyVk =>
        Slot.Action is ToggleStickyAction ta &&
        Enum.TryParse<VirtualKeyCode>(ta.Vk, ignoreCase: true, out var vk)
            ? vk : null;

    public bool IsToggleHoldKey => Slot.ToggleHold && Slot.Action is SendKeyAction;

    public VirtualKeyCode? ToggleHoldVk =>
        Slot.ToggleHold && Slot.Action is SendKeyAction { Vk: var vkText } &&
        Enum.TryParse<VirtualKeyCode>(vkText, ignoreCase: true, out var vk)
            ? vk : null;

    public bool IsFunctionLayerToggle => Slot.Action is ToggleFunctionLayerAction;

    private InputSubmode _activeSubmode = InputSubmode.HangulJamo;
    public InputSubmode ActiveSubmode
    {
        get => _activeSubmode;
        set
        {
            if (SetProperty(ref _activeSubmode, value))
            {
                RefreshDisplay();
            }
        }
    }

    public string GetLabel(InputSubmode submode)
    {
        if (submode == InputSubmode.QuietEnglish && Slot.EnglishLabel is { Length: > 0 } eng)
        {
            string baseLabel = ShouldUppercaseEnglishLabel()
                ? (Slot.EnglishShiftLabel ?? eng.ToUpperInvariant())
                : eng;
            return baseLabel;
        }

        return _showShiftLabels && Slot.ShiftLabel is { Length: > 0 } s
            ? s
            : Slot.Label;
    }

    public bool GetIsDimmed(InputSubmode submode) => false;

    public string DisplayLabel { get; private set; } = "";
    public string SubLabelText { get; private set; } = "";
    public bool IsDimmed { get; private set; }

    public void RefreshDisplay()
    {
        DisplayLabel = GetLabel(_activeSubmode);
        SubLabelText = GetSubLabel();
        ApplyFunctionLayerDisplay();
        IsDimmed = GetIsDimmed(_activeSubmode);
        OnPropertyChanged(nameof(DisplayLabel));
        OnPropertyChanged(nameof(SubLabelText));
        OnPropertyChanged(nameof(IsDimmed));
        OnPropertyChanged(nameof(AccessibleName));
        OnPropertyChanged(nameof(AccessibleHelp));
        OnPropertyChanged(nameof(AutomationId));
    }

    private void ApplyFunctionLayerDisplay()
    {
        if (_functionLayerState == FunctionLayerState.Inactive || IsFunctionLayerToggle)
            return;

        if (_activeSubmode == InputSubmode.QuietEnglish && Slot.FunctionEnglishLabel is { Length: > 0 } fnEnglish)
        {
            DisplayLabel = ShouldUppercaseEnglishLabel()
                ? (Slot.FunctionEnglishShiftLabel ?? fnEnglish.ToUpperInvariant())
                : fnEnglish;
        }
        else if (_showShiftLabels && Slot.FunctionShiftLabel is { Length: > 0 } fnShift)
        {
            DisplayLabel = fnShift;
        }
        else if (Slot.FunctionLabel is { Length: > 0 } fnLabel)
        {
            DisplayLabel = fnLabel;
        }

        if (_activeSubmode == InputSubmode.HangulJamo && Slot.FunctionEnglishLabel is { Length: > 0 } fnSubEnglish)
        {
            SubLabelText = ShouldUppercaseEnglishLabel()
                ? (Slot.FunctionEnglishShiftLabel ?? fnSubEnglish.ToUpperInvariant())
                : fnSubEnglish;
        }
        else if (_activeSubmode == InputSubmode.QuietEnglish && Slot.FunctionLabel is { Length: > 0 } fnSubLabel)
        {
            SubLabelText = _showShiftLabels && Slot.FunctionShiftLabel is { Length: > 0 } fnSubShift
                ? fnSubShift
                : fnSubLabel;
        }
    }

    public void SetModifierDisplayState(bool showShiftLabels, bool isCapsLockOn)
    {
        if (_showShiftLabels == showShiftLabels && _isCapsLockOn == isCapsLockOn)
            return;

        _showShiftLabels = showShiftLabels;
        _isCapsLockOn = isCapsLockOn;
        RefreshDisplay();
    }

    public void SetFunctionLayerState(FunctionLayerState state)
    {
        if (_functionLayerState == state)
            return;

        _functionLayerState = state;
        OnPropertyChanged(nameof(IsFunctionOneShot));
        OnPropertyChanged(nameof(IsFunctionLocked));
        RefreshDisplay();
    }

    public string GetSubLabel()
    {
        if (Slot.EnglishLabel is { Length: > 0 } eng)
        {
            if (_activeSubmode == InputSubmode.HangulJamo)
            {
                return ShouldUppercaseEnglishLabel()
                    ? (Slot.EnglishShiftLabel ?? eng.ToUpperInvariant())
                    : eng;
            }
            else if (_activeSubmode == InputSubmode.QuietEnglish)
            {
                return _showShiftLabels && Slot.ShiftLabel is { Length: > 0 } s
                    ? s
                    : Slot.Label;
            }
        }
        else if (Slot.ShiftLabel is { Length: > 0 } shift)
        {
            return _showShiftLabels && Slot.Label is { Length: > 0 } ? Slot.Label : shift;
        }
        return "";
    }

    public string GetSubLabel(bool _) => GetSubLabel();

    private bool ShouldUppercaseEnglishLabel()
    {
        return _showShiftLabels || (_isCapsLockOn && HasAlphabeticEnglishLabel());
    }

    private bool HasAlphabeticEnglishLabel()
    {
        string? label = Slot.EnglishLabel;
        if (string.IsNullOrWhiteSpace(label) || label.Length != 1)
            return false;

        return char.IsLetter(label[0]) && label[0] < 128;
    }


    public string AccessibleName => ComputeAccessibleName();
    public string AccessibleHelp => ComputeAccessibleHelp();
    public string AutomationId   => (_functionLayerState != FunctionLayerState.Inactive && Slot.FunctionAction is not null && !IsFunctionLayerToggle
        ? Slot.FunctionAction
        : Slot.Action)?.GetType().Name ?? "UnknownAction";

    private string ComputeAccessibleName()
    {
        if (IsFunctionLayerToggle)
        {
            return _functionLayerState switch
            {
                FunctionLayerState.OneShot => "Fn 키, 한 번만 적용 상태",
                FunctionLayerState.Locked => "Fn 키, 고정 상태",
                _ => "Fn 키"
            };
        }

        if (_functionLayerState != FunctionLayerState.Inactive && !string.IsNullOrWhiteSpace(DisplayLabel))
            return $"{DisplayLabel} 키";

        if (Slot.Action is SendKeyAction { Vk: "VK_HANGUL" })
        {
            return autoComplete.ActiveSubmode == InputSubmode.HangulJamo
                ? "한국어 입력 중, 누르면 영어로 전환"
                : "영어 입력 중, 누르면 한국어로 전환";
        }

        var submode = _activeSubmode;
        if (submode == InputSubmode.HangulJamo)
        {
            string label = _showShiftLabels && Slot.ShiftLabel is { } s ? s : Slot.Label;
            string? jamoName = JamoNameResolver.ResolveKorean(label);
            if (jamoName is not null) return jamoName;
        }
        else
        {
            string? letter = ShouldUppercaseEnglishLabel()
                ? (Slot.EnglishShiftLabel ?? Slot.EnglishLabel?.ToUpperInvariant())
                : Slot.EnglishLabel;
            if (letter is not null) return $"{letter} 키";
        }

        return ResolveFunctionKeyName(Slot);
    }

    private string ComputeAccessibleHelp()
    {
        if (IsFunctionLayerToggle)
        {
            return _functionLayerState switch
            {
                FunctionLayerState.OneShot => "Fn 한 번만 적용",
                FunctionLayerState.Locked => "Fn 고정 상태",
                _ => "Fn 해제됨"
            };
        }

        if (IsToggleHeld) return "키를 누르고 있는 상태, 다시 누르면 해제";
        if (IsSticky) return "일회성 고정 상태";
        if (IsLocked) return "영구 고정 상태";
        return "";
    }

    private static string ResolveFunctionKeyName(KeySlot slot)
    {
        if (slot.Action is SendKeyAction { Vk: var vkStr }
            && Enum.TryParse<VirtualKeyCode>(vkStr, ignoreCase: true, out var vk))
        {
            return vk switch
            {
                VirtualKeyCode.VK_SHIFT   => "시프트 키",
                VirtualKeyCode.VK_LSHIFT  => "왼쪽 시프트 키",
                VirtualKeyCode.VK_RSHIFT  => "오른쪽 시프트 키",
                VirtualKeyCode.VK_CONTROL => "컨트롤 키",
                VirtualKeyCode.VK_LCONTROL => "왼쪽 컨트롤 키",
                VirtualKeyCode.VK_RCONTROL => "오른쪽 컨트롤 키",
                VirtualKeyCode.VK_MENU    => "알트 키",
                VirtualKeyCode.VK_LMENU   => "왼쪽 알트 키",
                VirtualKeyCode.VK_RMENU   => "오른쪽 알트 키",
                VirtualKeyCode.VK_RETURN  => "엔터 키",
                VirtualKeyCode.VK_SPACE   => "스페이스 키",
                VirtualKeyCode.VK_TAB     => "탭 키",
                VirtualKeyCode.VK_BACK    => "백스페이스 키",
                VirtualKeyCode.VK_DELETE  => "딜리트 키",
                VirtualKeyCode.VK_INSERT  => "인서트 키",
                VirtualKeyCode.VK_HOME    => "홈 키",
                VirtualKeyCode.VK_END     => "엔드 키",
                VirtualKeyCode.VK_LEFT    => "왼쪽 화살표 키",
                VirtualKeyCode.VK_RIGHT   => "오른쪽 화살표 키",
                VirtualKeyCode.VK_UP      => "위쪽 화살표 키",
                VirtualKeyCode.VK_DOWN    => "아래쪽 화살표 키",
                VirtualKeyCode.VK_PRIOR   => "페이지 업 키",
                VirtualKeyCode.VK_NEXT    => "페이지 다운 키",
                VirtualKeyCode.VK_ESCAPE  => "이스케이프 키",
                VirtualKeyCode.VK_CAPITAL => "캡스 락 키",
                VirtualKeyCode.VK_F1 => "F1 키", VirtualKeyCode.VK_F2 => "F2 키",
                VirtualKeyCode.VK_F3 => "F3 키", VirtualKeyCode.VK_F4 => "F4 키",
                VirtualKeyCode.VK_F5 => "F5 키", VirtualKeyCode.VK_F6 => "F6 키",
                VirtualKeyCode.VK_F7 => "F7 키", VirtualKeyCode.VK_F8 => "F8 키",
                VirtualKeyCode.VK_F9 => "F9 키", VirtualKeyCode.VK_F10 => "F10 키",
                VirtualKeyCode.VK_F11 => "F11 키", VirtualKeyCode.VK_F12 => "F12 키",
                VirtualKeyCode.VK_HANGUL => "한글 키",
                VirtualKeyCode.VK_HANJA  => "한자 키",
                _ => slot.Label,
            };
        }

        if (slot.Action is ToggleStickyAction { Vk: var stickyVk })
        {
            return $"{stickyVk} 고정 키";
        }

        if (slot.Action is SwitchLayoutAction { Name: var layoutName })
        {
            return $"{layoutName} 레이아웃 전환";
        }

        return slot.Label;
    }
}

public partial class KeyboardViewModel : ObservableObject, IDisposable
{
    private readonly InputService _inputService;
    private readonly SoundService _soundService;
    private readonly AutoCompleteService _autoComplete;
    private readonly ConfigService _configService;
    private readonly LiveRegionService _liveRegion;
    private readonly AccessibilityService _accessibilityService;
    private readonly SuggestionBarViewModel _suggestionBar;
    private readonly List<KeySlotVm> _a11yNavigableSlots = [];
    private int _a11yFocusIndex = -1;
    private A11yFocusOwner _a11yFocusOwner = A11yFocusOwner.None;

    public A11yFocusOwner A11yFocusOwner
    {
        get => _a11yFocusOwner;
        private set => SetProperty(ref _a11yFocusOwner, value);
    }

    private readonly DispatcherTimer _capsLockTimer;

    private readonly ImeStateService _imeState;
    private readonly ProfileService _profileService;
    private readonly DispatcherTimer _imePollTimer;
    private IntPtr _imeEventHookLang;
    private Win32.WinEventDelegate? _imeEventProc;

    private DispatcherTimer? _scanTimer;
    private readonly Dictionary<VirtualKeyCode, ToggleHoldRepeatState> _toggleHoldRepeatTimers = [];
    private readonly List<ScanTargetVm> _scanTargets = [];
    private int _scanFocusIndex = -1;
    private bool _isRowSelectionPhase = true;
    private int _selectedRowIndex = -1;

    [ObservableProperty]
    private ObservableCollection<KeyColumnVm> columns = [];

    [ObservableProperty] private double maxRowUnits = 15.0;
    [ObservableProperty] private double maxRowCount = 14.0;
    [ObservableProperty] private double rowCount    = 5.0;

    public double KeyRowHeight => KeyUnit + 4.0;
    public double TotalRowUnits => Math.Max(1.0, GetSharedRowHeightMap().Values.Sum());

    public double SuggestionChipHeight
    {
        get
        {
            double scaledFontSize = 13.0 * _configService.Current.KeyFontScalePercent / 100.0;
            double fontAwareMinHeight = scaledFontSize + 10.0;
            return Math.Max(fontAwareMinHeight, KeyUnit * 0.62);
        }
    }

    public double SuggestionBarHeight => SuggestionChipHeight + 6.0;

    partial void OnColumnsChanged(ObservableCollection<KeyColumnVm> value)
    {
        RecalculateLayoutMetrics();
    }

    partial void OnKeyUnitChanged(double value)
    {
        UpdateRowPixelHeights();
        OnPropertyChanged(nameof(KeyRowHeight));
        OnPropertyChanged(nameof(TotalRowUnits));
        OnPropertyChanged(nameof(SuggestionChipHeight));
        OnPropertyChanged(nameof(SuggestionBarHeight));
    }

    private void RecalculateLayoutMetrics()
    {
        if (Columns.Count == 0 || Columns.All(c => c.Rows.Count == 0))
        {
            MaxRowUnits = 15.0;
            MaxRowCount = 14.0;
            RowCount    = 5.0;
            UpdateRowPixelHeights();
            return;
        }

        double totalUnits = 0;
        double totalKeys  = 0;
        double maxRows    = 0;
        bool first = true;

        foreach (var col in Columns)
        {
            if (!first) totalUnits += col.Gap;
            first = false;

            if (col.Rows.Count == 0) continue;

            double colUnits = col.Rows.Max(r =>
                r.Keys.Sum(k => k.Width) + r.Keys.Sum(k => k.Slot.GapBefore));
            int    colKeys  = col.Rows.Max(r => r.Keys.Count);

            totalUnits += colUnits;
            totalKeys  += colKeys;
            maxRows     = Math.Max(maxRows, col.Rows.Count);
        }

        MaxRowUnits = Math.Max(1, totalUnits);
        MaxRowCount = Math.Max(1, totalKeys);
        RowCount    = Math.Max(1, maxRows);
        UpdateRowPixelHeights();
        OnPropertyChanged(nameof(TotalRowUnits));
    }

    [ObservableProperty]
    private bool showUpperCase;

    [ObservableProperty]
    private bool showElevatedWarning;

    [ObservableProperty]
    private double keyUnit = 48.0;

    [ObservableProperty]
    private string modeAnnouncement = "";

    public KeyboardViewModel(InputService inputService, SoundService soundService,
        AutoCompleteService autoComplete, ConfigService configService, LiveRegionService liveRegion,
        AccessibilityService accessibilityService, SuggestionBarViewModel suggestionBar,
        ImeStateService imeState, ProfileService profileService)
    {
        _inputService = inputService;
        _soundService = soundService;
        _autoComplete = autoComplete;
        _configService = configService;
        _liveRegion = liveRegion;
        _accessibilityService = accessibilityService;
        _suggestionBar = suggestionBar;
        _imeState = imeState;
        _profileService = profileService;
        _inputService.StickyStateChanged += UpdateModifierState;
        _inputService.ElevatedAppDetected += OnElevatedAppDetected;
        _configService.ConfigChanged += OnConfigChanged;
        _suggestionBar.ScanTargetsChanged += OnSuggestionScanTargetsChanged;

        _autoComplete.SubmodeChanged += OnSubmodeChanged;
        _imeState.StateChanged += OnImeStateChanged;

        _liveRegion.Announced += msg =>
        {
            ModeAnnouncement = msg;
            RaiseLiveRegionChanged();
        };

        _capsLockTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _capsLockTimer.Tick += OnTimerTick;
        _capsLockTimer.Start();

        _imePollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _imePollTimer.Tick += (_, _) => RefreshImeIfVirtualKey();
        _imePollTimer.Start();

        _profileService.ForegroundChanged += OnForegroundChangedForIme;

        _imeEventProc = (_, _, _, _, _, _, _) =>
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(RefreshImeIfVirtualKey);
        _imeEventHookLang = Win32.SetWinEventHook(
            Win32.EVENT_INPUTLANGCHANGE, Win32.EVENT_INPUTLANGCHANGE,
            IntPtr.Zero, _imeEventProc, 0, 0, Win32.WINEVENT_OUTOFCONTEXT);
    }

    public void Dispose()
    {
        _imePollTimer.Stop();
        _capsLockTimer.Stop();
        StopAllToggleHoldRepeats();
        if (_imeEventHookLang != IntPtr.Zero) Win32.UnhookWinEvent(_imeEventHookLang);
        _profileService.ForegroundChanged -= OnForegroundChangedForIme;
        _imeState.StateChanged -= OnImeStateChanged;
        GC.SuppressFinalize(this);
    }

    public event Action? LiveRegionChanged;

    public Func<System.Windows.Controls.TextBox?>? ScratchPadForegroundBox { get; set; }

    public Func<System.Windows.Controls.TextBox?>? ClipboardSearchBox { get; set; }

    public System.Windows.Controls.TextBox? ResolveInputBox() =>
        ScratchPadForegroundBox?.Invoke() ?? ClipboardSearchBox?.Invoke();

    private void RaiseLiveRegionChanged()
    {
        LiveRegionChanged?.Invoke();
    }

    public void LoadLayout(LayoutConfig layout)
    {
        if (layout.Columns is { Count: > 0 })
        {
            var sharedRowHeights = BuildSharedRowHeights(layout);
            Columns = new ObservableCollection<KeyColumnVm>(
                layout.Columns.Select(col => new KeyColumnVm(
                    col.Gap,
                    col.Rows?.Select((r, rowIndex) => new KeyRowVm(
                        rowIndex,
                        sharedRowHeights.TryGetValue(rowIndex, out var rowHeight) ? rowHeight : 1.0,
                        r.Keys.Select(k => new KeySlotVm(k, _autoComplete)).ToList()
                    )).ToList() ?? []
                ))
            );
        }
        else
        {
            Columns = [];
        }

        UpdateRowPixelHeights();

        _autoComplete.ResetState();
        _inputService.ResetFunctionLayer();
        _inputService.ReleaseAllHeldKeys("layout-change");
        StopAllToggleHoldRepeats();
        RefreshKeyLabels(_autoComplete.ActiveSubmode);
        ResetA11yNavigationState();

        if (_configService.Current.SwitchScanEnabled)
            StartScan();
    }

    private void UpdateRowPixelHeights()
    {
        var sharedRowHeights = GetSharedRowHeightMap();
        foreach (var row in Columns.SelectMany(column => column.Rows))
        {
            var sharedHeight = sharedRowHeights.TryGetValue(row.SharedRowIndex, out var heightRatio)
                ? heightRatio
                : row.HeightRatio;
            row.PixelHeight = sharedHeight * KeyUnit + 4.0;
        }
    }

    private Dictionary<int, double> GetSharedRowHeightMap() =>
        Columns.SelectMany(column => column.Rows)
            .GroupBy(row => row.SharedRowIndex)
            .ToDictionary(group => group.Key, group => group.Min(row => row.HeightRatio));

    private static Dictionary<int, double> BuildSharedRowHeights(LayoutConfig layout)
    {
        var result = new Dictionary<int, double>();
        if (layout.Columns is null)
            return result;

        foreach (var column in layout.Columns)
        {
            if (column.Rows is null)
                continue;

            for (int rowIndex = 0; rowIndex < column.Rows.Count; rowIndex++)
            {
                var row = column.Rows[rowIndex];
                var heightRatio = row.Keys.Count > 0
                    ? NormalizeHeight(row.Keys[0].Height)
                    : EditableKeySlotVm.DefaultHeightRatio;

                if (!result.TryGetValue(rowIndex, out var existing)
                    || heightRatio < existing)
                {
                    result[rowIndex] = heightRatio;
                }
            }
        }

        return result;
    }

    private static double NormalizeHeight(double heightRatio) =>
        Math.Abs(heightRatio - EditableKeySlotVm.CompactHeightRatio) < 0.001
            ? EditableKeySlotVm.CompactHeightRatio
            : EditableKeySlotVm.DefaultHeightRatio;

    public event Action? KeyTapped;

    [RelayCommand]
    private void KeyPressed(KeySlot slot)
    {
        _soundService.Play();

        KeyAction? effectiveAction = ResolveEffectiveAction(slot);
        bool isFunctionToggleKey = slot.Action is ToggleFunctionLayerAction;
        bool shouldConsumeFunctionLayer = false;

        if (slot.ToggleHold && slot.Action is SendKeyAction { Vk: var toggleVkText }
            && Enum.TryParse<VirtualKeyCode>(toggleVkText, out var toggleVk))
        {
            if (_inputService.IsHeldKey(toggleVk))
            {
                _inputService.EndHeldKey(toggleVk);
                StopToggleHoldRepeat(toggleVk);
            }
            else
            {
                _inputService.BeginHeldKey(toggleVk);
                StartToggleHoldRepeat(toggleVk);
            }

            _inputService.ReleaseTransientModifiers("ToggleHoldSendKey");
            UpdateModifierState();
            KeyTapped?.Invoke();
            return;
        }

        var scratchPadBox = ScratchPadForegroundBox?.Invoke();
        if (scratchPadBox is not null)
            _autoComplete.ApplyScratchPadSubmode();

        var inputBox = scratchPadBox ?? ClipboardSearchBox?.Invoke();

        if (effectiveAction is SendKeyAction { Vk: "VK_HANGUL" })
        {
            _autoComplete.ToggleInputLanguage(forceUnicode: inputBox is not null);
            UpdateModifierState();
            KeyTapped?.Invoke();
            return;
        }

        if (_inputService.IsFunctionLayerActive
            && !isFunctionToggleKey
            && slot.FunctionAction is not null)
        {
            if (effectiveAction is not null)
                _inputService.HandleAction(effectiveAction);

            FinalizeFunctionLayerKeypress(slot, effectiveAction is not null);
            return;
        }


        if (_inputService.IsForegroundOwnWindow() && inputBox is null)
        {
            _autoComplete.CancelComposition();

            if (FocusTracker.LastFocused is { IsVisible: true } tb && !tb.IsKeyboardFocused)
                System.Windows.Input.Keyboard.Focus(tb);

            if (IsSeparatorKey(slot))
            {
                if (effectiveAction is not null)
                {
                    _inputService.HandleAction(effectiveAction);
                    shouldConsumeFunctionLayer = !isFunctionToggleKey;
                }
            }
            else if (effectiveAction is not null)
            {
                _inputService.HandleAction(effectiveAction);
                shouldConsumeFunctionLayer = !isFunctionToggleKey;
            }

            FinalizeFunctionLayerKeypress(slot, shouldConsumeFunctionLayer);
            return;
        }

        if (IsSeparatorKey(slot))
        {
            if (inputBox is not null && !inputBox.IsKeyboardFocused)
                System.Windows.Input.Keyboard.Focus(inputBox);

            _autoComplete.OnSeparator();
            if (effectiveAction is not null)
            {
                _inputService.HandleAction(effectiveAction);
                shouldConsumeFunctionLayer = !isFunctionToggleKey;
            }
            FinalizeFunctionLayerKeypress(slot, shouldConsumeFunctionLayer);
            return;
        }

        var inputMode = inputBox is not null || _inputService.Mode == InputMode.Unicode
            ? InputMode.Unicode
            : InputMode.VirtualKey;

        if (inputBox is not null)
            ScratchPadImePolicy.ConfigureTextBox(inputBox, inputMode);
        if (inputBox is not null && !inputBox.IsKeyboardFocused)
            System.Windows.Input.Keyboard.Focus(inputBox);

        var ctx = new KeyContext(
            ShowUpperCase,
            _inputService.HasActiveModifiers,
            _inputService.HasActiveModifiersExcludingShift,
            inputMode,
            _inputService.TrackedOnScreenLength);

        bool handled = _autoComplete.OnKey(slot, ctx);

        if (!handled && effectiveAction is not null)
        {
            _inputService.HandleAction(effectiveAction);
            handled = true;
        }

        shouldConsumeFunctionLayer = handled && !isFunctionToggleKey;
        FinalizeFunctionLayerKeypress(slot, shouldConsumeFunctionLayer);

    }

    private KeyAction? ResolveEffectiveAction(KeySlot slot)
    {
        if (_inputService.IsFunctionLayerActive
            && slot.Action is not ToggleFunctionLayerAction
            && slot.FunctionAction is not null)
        {
            return slot.FunctionAction;
        }

        return slot.Action;
    }

    private void FinalizeFunctionLayerKeypress(KeySlot slot, bool consumeFunctionLayer)
    {
        if (consumeFunctionLayer)
            _inputService.ConsumeFunctionLayerAfterAction();

        UpdateModifierState();
        KeyTapped?.Invoke();

        var slotVm = EnumerateSlotVms().FirstOrDefault(vm => vm.Slot == slot);
        _accessibilityService.SpeakLabel(slotVm?.DisplayLabel ?? slot.Label);
    }

    public void MoveA11yFocus(bool reverse)
    {
        if (!_configService.Current.KeyboardA11yNavigationEnabled)
            return;

        if (A11yFocusOwner == A11yFocusOwner.SwitchScan)
            StopScan();
        A11yFocusOwner = A11yFocusOwner.KeyboardNavigation;

        RebuildA11yNavigableSlots();
        if (_a11yNavigableSlots.Count == 0)
            return;

        int count = _a11yNavigableSlots.Count;
        int nextIndex;

        if (_a11yFocusIndex < 0 || _a11yFocusIndex >= count)
        {
            nextIndex = reverse ? count - 1 : 0;
        }
        else
        {
            nextIndex = reverse
                ? (_a11yFocusIndex - 1 + count) % count
                : (_a11yFocusIndex + 1) % count;
        }

        SetA11yFocus(nextIndex);

        if (_configService.Current.KeyboardA11yAnnounceFocus)
            AnnounceFocusedTarget();
    }

    public void ActivateA11yFocused()
    {
        if (!_configService.Current.KeyboardA11yNavigationEnabled)
            return;

        RebuildA11yNavigableSlots();
        if (_a11yNavigableSlots.Count == 0)
            return;

        if (_a11yFocusIndex < 0 || _a11yFocusIndex >= _a11yNavigableSlots.Count)
        {
            SetA11yFocus(0);
            return;
        }

        var focused = _a11yNavigableSlots[_a11yFocusIndex];
        KeyPressed(focused.Slot);
    }

    public void ClearA11yFocus()
    {
        ResetA11yNavigationState();
    }

    private void RebuildA11yNavigableSlots()
    {
        _a11yNavigableSlots.Clear();
        foreach (var vm in EnumerateSlotVms())
            _a11yNavigableSlots.Add(vm);
    }

    private IEnumerable<KeySlotVm> EnumerateSlotVms()
    {
        foreach (var col in Columns)
        foreach (var row in col.Rows)
        foreach (var slotVm in row.Keys)
            yield return slotVm;
    }

    private void SetA11yFocus(int nextIndex)
    {
        if (_a11yFocusIndex >= 0 && _a11yFocusIndex < _a11yNavigableSlots.Count)
            _a11yNavigableSlots[_a11yFocusIndex].IsA11yFocused = false;

        _a11yFocusIndex = nextIndex;

        if (_a11yFocusIndex >= 0 && _a11yFocusIndex < _a11yNavigableSlots.Count)
            _a11yNavigableSlots[_a11yFocusIndex].IsA11yFocused = true;
    }

    private void ResetA11yNavigationState()
    {
        foreach (var vm in EnumerateSlotVms())
            vm.IsA11yFocused = false;

        _a11yNavigableSlots.Clear();
        _a11yFocusIndex = -1;
        A11yFocusOwner = A11yFocusOwner.None;
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName is null or nameof(AppConfig.KeyFontScalePercent))
        {
            OnPropertyChanged(nameof(SuggestionChipHeight));
            OnPropertyChanged(nameof(SuggestionBarHeight));
        }

        if (propertyName is null or nameof(AppConfig.KeyboardA11yNavigationEnabled))
        {
            if (!_configService.Current.KeyboardA11yNavigationEnabled)
                ResetA11yNavigationState();
        }

        if (propertyName is null
            or nameof(AppConfig.SwitchScanEnabled)
            or nameof(AppConfig.SwitchScanIntervalMs)
            or nameof(AppConfig.SwitchScanMode)
            or nameof(AppConfig.SwitchScanInitialDelayMs)
            or nameof(AppConfig.SwitchScanSelectPauseMs)
            or nameof(AppConfig.SwitchScanCyclesBeforePause)
            or nameof(AppConfig.SwitchScanWrapEnabled)
            or nameof(AppConfig.SwitchScanIncludeSuggestions)
            or nameof(AppConfig.SwitchScanSuggestionPriority))
        {
            if (_configService.Current.SwitchScanEnabled)
                StartScan();
            else
                StopScan();
        }
    }


    public void StartScan()
    {
        StopScan();
        A11yFocusOwner = A11yFocusOwner.SwitchScan;
        RebuildScanTargets();
        if (_scanTargets.Count == 0)
            return;

        int interval = Math.Clamp(_configService.Current.SwitchScanIntervalMs, 200, 3000);
        _scanTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(interval) };
        _scanTimer.Tick += ScanTick;
        if (_configService.Current.SwitchScanMode != SwitchScanMode.Manual)
            _scanTimer.Start();
        _isRowSelectionPhase = true;
        _selectedRowIndex = -1;

        SetScanFocus(0);
        AnnounceScanMove(_scanTargets[0].AccessibleName);
    }

    public void StopScan()
    {
        _scanTimer?.Stop();
        _scanTimer = null;

        foreach (var vm in EnumerateSlotVms())
            vm.IsA11yFocused = false;
        foreach (var vm in _suggestionBar.ScanTargets)
            vm.SetScanFocused(false);
        _scanTargets.Clear();
        _scanFocusIndex = -1;
        _a11yFocusIndex = -1;
        if (A11yFocusOwner == A11yFocusOwner.SwitchScan)
            A11yFocusOwner = A11yFocusOwner.None;
    }

    private void ScanTick(object? sender, EventArgs e)
    {
        if (_scanTargets.Count == 0)
            return;
        AdvanceScan();
    }

    public void SelectScanTarget()
    {
        if (_scanFocusIndex >= 0 && _scanFocusIndex < _scanTargets.Count)
        {
            var target = _scanTargets[_scanFocusIndex];

            if (_configService.Current.SwitchScanMode == SwitchScanMode.RowColumn && _isRowSelectionPhase)
            {
                _selectedRowIndex = _scanFocusIndex;
                _isRowSelectionPhase = false;
                RebuildScanTargets();
                if (_scanTargets.Count > 0)
                {
                    SetScanFocus(0);
                    AnnounceScanMove(_scanTargets[0].AccessibleName);
                }
                return;
            }

            AnnounceScanSelection(target.AccessibleName);
            target.Activate();
            if (_configService.Current.SwitchScanMode == SwitchScanMode.RowColumn)
            {
                _isRowSelectionPhase = true;
                _selectedRowIndex = -1;
                RebuildScanTargets();
                if (_scanTargets.Count > 0)
                    SetScanFocus(0);
            }
        }
    }

    public void AdvanceScan()
    {
        if (_scanTargets.Count == 0)
            return;
        int next = GetNextScanIndex(reverse: false);
        SetScanFocus(next);
        var current = _scanTargets[next];
        AnnounceScanMove(current.AccessibleName);
    }

    public void ReverseScan()
    {
        if (_scanTargets.Count == 0)
            return;
        int next = GetNextScanIndex(reverse: true);
        SetScanFocus(next);
        var current = _scanTargets[next];
        AnnounceScanMove(current.AccessibleName);
    }

    public void ToggleScanPaused()
    {
        if (_scanTimer is null) return;
        if (_scanTimer.IsEnabled) _scanTimer.Stop();
        else if (_configService.Current.SwitchScanMode != SwitchScanMode.Manual) _scanTimer.Start();
    }

    private int GetNextScanIndex(bool reverse)
    {
        int count = _scanTargets.Count;
        if (count == 0) return -1;

        int current = _scanFocusIndex;
        if (current < 0 || current >= count)
            current = reverse ? count - 1 : 0;
        else
            current = reverse ? current - 1 : current + 1;

        bool wrap = _configService.Current.SwitchScanWrapEnabled;
        if (wrap)
            return (current + count) % count;

        return Math.Clamp(current, 0, count - 1);
    }

    private void SetScanFocus(int index)
    {
        if (_scanFocusIndex >= 0 && _scanFocusIndex < _scanTargets.Count)
            _scanTargets[_scanFocusIndex].SetScanFocused(false);

        _scanFocusIndex = index;
        _a11yFocusIndex = -1;

        if (_scanFocusIndex >= 0 && _scanFocusIndex < _scanTargets.Count)
            _scanTargets[_scanFocusIndex].SetScanFocused(true);
    }

    private void RebuildScanTargets()
    {
        _scanTargets.Clear();
        var config = _configService.Current;
        var keyboardTargets = BuildKeyboardScanTargets(config.SwitchScanMode);

        var suggestionTargets = config.SwitchScanIncludeSuggestions
            ? _suggestionBar.ScanTargets.ToList()
            : [];

        if (config.SwitchScanSuggestionPriority == SwitchScanSuggestionPriority.BeforeKeyboard)
        {
            _scanTargets.AddRange(suggestionTargets);
            _scanTargets.AddRange(keyboardTargets);
        }
        else
        {
            _scanTargets.AddRange(keyboardTargets);
            _scanTargets.AddRange(suggestionTargets);
        }
    }

    private List<ScanTargetVm> BuildKeyboardScanTargets(SwitchScanMode mode)
    {
        if (mode == SwitchScanMode.RowColumn)
            return _isRowSelectionPhase ? BuildRowTargets() : BuildKeyTargetsInSelectedRow();

        return EnumerateSlotVms()
            .Select(vm => new ScanTargetVm
            {
                DisplayText = vm.DisplayLabel,
                Kind = "KeyboardKey",
                AccessibleName = vm.AccessibleName,
                Activate = () => KeyPressed(vm.Slot),
                SetScanFocused = isFocused => vm.IsA11yFocused = isFocused
            }).ToList();
    }

    private List<ScanTargetVm> BuildRowTargets()
    {
        var targets = new List<ScanTargetVm>();
        int rowIndex = 0;
        foreach (var row in Columns.SelectMany(c => c.Rows))
        {
            int capturedRow = rowIndex;
            string label = $"행 {capturedRow + 1}";
            targets.Add(new ScanTargetVm
            {
                DisplayText = label,
                Kind = "KeyboardRow",
                AccessibleName = label,
                Activate = () => { },
                SetScanFocused = isFocused =>
                {
                    foreach (var key in row.Keys)
                        key.IsA11yFocused = isFocused;
                }
            });
            rowIndex++;
        }
        return targets;
    }

    private List<ScanTargetVm> BuildKeyTargetsInSelectedRow()
    {
        var rows = Columns.SelectMany(c => c.Rows).ToList();
        if (_selectedRowIndex < 0 || _selectedRowIndex >= rows.Count)
            return [];

        var row = rows[_selectedRowIndex];
        return row.Keys.Select(vm => new ScanTargetVm
        {
            DisplayText = vm.DisplayLabel,
            Kind = "KeyboardKey",
            AccessibleName = vm.AccessibleName,
            Activate = () => KeyPressed(vm.Slot),
            SetScanFocused = isFocused => vm.IsA11yFocused = isFocused
        }).ToList();
    }

    private void OnSuggestionScanTargetsChanged()
    {
        if (A11yFocusOwner != A11yFocusOwner.SwitchScan)
            return;

        RebuildScanTargets();
        if (_scanTargets.Count == 0)
        {
            _scanFocusIndex = -1;
            return;
        }

        if (_scanFocusIndex >= _scanTargets.Count || _scanFocusIndex < 0)
            SetScanFocus(0);
    }

    private void AnnounceFocusedTarget()
    {
        if (_a11yFocusIndex < 0 || _a11yFocusIndex >= _a11yNavigableSlots.Count)
            return;
        _liveRegion.Announce(_a11yNavigableSlots[_a11yFocusIndex].AccessibleName);
    }

    private void AnnounceScanMove(string name)
    {
        if (_configService.Current.SwitchScanAnnounceMode != SwitchScanAnnounceMode.EveryMove)
            return;
        _liveRegion.Announce(name);
    }

    private void AnnounceScanSelection(string name)
    {
        if (_configService.Current.SwitchScanAnnounceMode == SwitchScanAnnounceMode.Off)
            return;
        _liveRegion.Announce($"선택: {name}");
    }

    private static bool IsSeparatorKey(KeySlot slot) => slot.Action switch
    {
        SendKeyAction { Vk: "VK_SPACE" }  => true,
        _ => false,
    };

    private void OnSubmodeChanged(InputSubmode submode)
    {
        RefreshKeyLabels(submode);

        _liveRegion.Announce(submode == InputSubmode.HangulJamo
            ? "한국어 입력 상태"
            : "영어 입력 상태");
    }

    private void RefreshImeIfVirtualKey()
    {
        if (_inputService.Mode == InputMode.VirtualKey)
            _imeState.Refresh();
    }

    private void OnForegroundChangedForIme()
    {
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (!_inputService.IsForegroundOwnWindow())
                _autoComplete.CancelComposition();

            if (_inputService.Mode != InputMode.VirtualKey) return;

            bool wasOwn = _imeState.LastRefreshWasOwnProcess;
            _imeState.ForceRefresh();
            if (wasOwn && !_imeState.LastRefreshWasOwnProcess &&
                ResolveInputBox() is null)
                _autoComplete.SyncFromImeStateWhenVirtualKey(_imeState.CurrentState);
        });
    }

    private void OnImeStateChanged(ImeState state)
    {
        if (state == ImeState.Unknown) return;
        if (ResolveInputBox() is not null) return;
        _autoComplete.SyncFromImeStateWhenVirtualKey(state);
    }

    private void RefreshKeyLabels(InputSubmode submode)
    {
        foreach (var col in Columns)
            foreach (var row in col.Rows)
                foreach (var keyVm in row.Keys)
                {
                    keyVm.ActiveSubmode = submode;
                    keyVm.SetFunctionLayerState(_inputService.FunctionLayerState);
                }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        UpdateModifierState();
    }

    private void UpdateModifierState()
    {
        ShowUpperCase =
            _inputService.StickyKeys.Contains(VirtualKeyCode.VK_SHIFT) ||
            _inputService.LockedKeys.Contains(VirtualKeyCode.VK_SHIFT) ||
            _inputService.StickyKeys.Contains(VirtualKeyCode.VK_LSHIFT) ||
            _inputService.LockedKeys.Contains(VirtualKeyCode.VK_LSHIFT) ||
            _inputService.IsCapsLockOn;

        bool showShiftLabels =
            _inputService.StickyKeys.Contains(VirtualKeyCode.VK_SHIFT) ||
            _inputService.LockedKeys.Contains(VirtualKeyCode.VK_SHIFT) ||
            _inputService.StickyKeys.Contains(VirtualKeyCode.VK_LSHIFT) ||
            _inputService.LockedKeys.Contains(VirtualKeyCode.VK_LSHIFT);

        foreach (var col in Columns)
        foreach (var row in col.Rows)
        foreach (var slotVm in row.Keys)
        {
            if (slotVm.StickyVk is { } vk)
            {
                slotVm.IsSticky = _inputService.StickyKeys.Contains(vk);
                slotVm.IsLocked = _inputService.LockedKeys.Contains(vk);
            }

            if (slotVm.Slot.Action is SendKeyAction { Vk: "VK_CAPITAL" })
            {
                slotVm.IsLocked = _inputService.IsCapsLockOn;
            }

            if (slotVm.ToggleHoldVk is { } toggleVk)
                slotVm.IsToggleHeld = _inputService.IsHeldKey(toggleVk);

            slotVm.SetFunctionLayerState(_inputService.FunctionLayerState);
            slotVm.SetModifierDisplayState(showShiftLabels, _inputService.IsCapsLockOn);
        }
    }

    private void OnElevatedAppDetected()
    {
        if (_inputService.Mode == InputMode.VirtualKey)
            return;

        ShowElevatedWarning = true;

        var dismissTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        dismissTimer.Tick += (_, _) =>
        {
            ShowElevatedWarning = false;
            dismissTimer.Stop();
        };
        dismissTimer.Start();
    }

    private void StartToggleHoldRepeat(VirtualKeyCode vk)
    {
        StopToggleHoldRepeat(vk);

        int delayMs = Math.Max(1, _configService.Current.KeyRepeatDelayMs);
        int intervalMs = Math.Max(1, _configService.Current.KeyRepeatIntervalMs);

        var state = new ToggleHoldRepeatState
        {
            Delay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) }
        };
        state.Delay.Tick += (_, _) =>
        {
            state.Delay.Stop();
            state.Interval = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(intervalMs) };
            state.Interval.Tick += (_, __) => ToggleHoldTick(vk);
            state.Interval.Start();
        };
        state.Delay.Start();
        _toggleHoldRepeatTimers[vk] = state;
    }

    private void StopToggleHoldRepeat(VirtualKeyCode vk)
    {
        if (_toggleHoldRepeatTimers.Remove(vk, out var state))
        {
            state.Delay.Stop();
            state.Interval?.Stop();
        }
    }

    private void StopAllToggleHoldRepeats()
    {
        foreach (var vk in _toggleHoldRepeatTimers.Keys.ToList())
            StopToggleHoldRepeat(vk);
    }

    internal void ToggleHoldTick(VirtualKeyCode vk)
    {
        if (_toggleHoldRepeatTimers.ContainsKey(vk))
            _inputService.PulseHeldKey(vk);
    }

    private sealed class ToggleHoldRepeatState
    {
        public required DispatcherTimer Delay { get; set; }
        public DispatcherTimer? Interval { get; set; }
    }
}
