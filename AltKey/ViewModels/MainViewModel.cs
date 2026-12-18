using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using AltKey.Models;
using AltKey.Platform;
using AltKey.Views;
using Microsoft.Extensions.DependencyInjection;
using WpfApp = System.Windows.Application;
using WpfMsgBox = System.Windows.MessageBox;
using WpfMsgBoxButton = System.Windows.MessageBoxButton;
using WpfMsgBoxImage = System.Windows.MessageBoxImage;
using AltKey.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AltKey.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ConfigService  _configService;
    private readonly LayoutService  _layoutService;
    private readonly ProfileService _profileService;
    private readonly AutoCompleteService _autoCompleteService;
    private readonly InputService _inputService;
    private readonly ImeStateService _imeState;
    private readonly OskLauncherService _oskLauncher;
    private readonly LiveRegionService _liveRegion;
    private readonly AiService _aiService;
    private readonly AiTextCaptureService _aiTextCaptureService;
    private readonly SoundService _soundService;
    private readonly ScratchPadViewModel _scratchPadVm;
    private readonly AnchoredPanelService _anchoredPanels;

    private readonly Dictionary<string, string> _displayToFileName = [];
    private bool _isSwitching;

    public KeyboardViewModel       Keyboard    { get; }
    public SettingsViewModel       Settings    { get; }
    public ClipboardViewModel      Clipboard   { get; }
    public SuggestionBarViewModel  AutoComplete { get; }

    [ObservableProperty]
    private string currentLayoutName = "";

    [ObservableProperty]
    private ObservableCollection<string> availableLayouts = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    [NotifyPropertyChangedFor(nameof(UpdateIndicatorTooltip))]
    private string? updateVersion;

    [ObservableProperty]
    private string? updateUrl;

    [ObservableProperty]
    private string? updateInstallerUrl;

    public bool HasUpdate => UpdateVersion is not null;

    public string UpdateIndicatorTooltip => IsDownloading
        ? $"다운로드 중... {DownloadProgress:P0}"
        : $"새 버전 {UpdateVersion} — 클릭하여 설치";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateIndicatorTooltip))]
    private bool isDownloading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdateIndicatorTooltip))]
    private double downloadProgress;

    [ObservableProperty]
    private bool isInstalling;

    [ObservableProperty]
    private string? updateStatusMessage;

    public bool DwellEnabled
    {
        get => _configService.Current.DwellEnabled;
        set
        {
            _configService.Current.DwellEnabled = value;
            OnPropertyChanged();
        }
    }

    public bool AutoCompleteEnabled
    {
        get => _configService.Current.AutoCompleteEnabled;
        set
        {
            if (_configService.Current.AutoCompleteEnabled == value) return;

            var target = value ? InputMode.Unicode : InputMode.VirtualKey;
            bool ok = _inputService.TrySetMode(target);

            if (!ok && value)
            {
                System.Media.SystemSounds.Beep.Play();
                _liveRegion.Announce("자동완성 켜기 실패");
                OnPropertyChanged(nameof(AutoCompleteEnabled));
                return;
            }

            _configService.Update(c => c.AutoCompleteEnabled = value);
            OnPropertyChanged();

            _autoCompleteService.ResetState();
            if (!value)
            {
                if (Keyboard.ResolveInputBox() is not null)
                    _autoCompleteService.ApplyScratchPadSubmode();
                else
                {
                    _imeState.ForceRefresh();
                    _autoCompleteService.SyncFromImeState(_imeState.CurrentState);
                }
            }
            AutoComplete.IsVisible = _configService.Current.AutoCompleteEnabled;

            _liveRegion.Announce(value ? "자동완성 켜짐" : "자동완성 꺼짐");
        }
    }

    public bool CanToggleAutoComplete => !_inputService.IsElevated;

    public int DwellTimeMs
    {
        get => _configService.Current.DwellTimeMs;
        set
        {
            _configService.Current.DwellTimeMs = value;
            OnPropertyChanged();
        }
    }

    public bool KeyRepeatEnabled
    {
        get => _configService.Current.KeyRepeatEnabled;
        set
        {
            _configService.Current.KeyRepeatEnabled = value;
            OnPropertyChanged();
        }
    }

    public int KeyRepeatDelayMs
    {
        get => _configService.Current.KeyRepeatDelayMs;
        set
        {
            _configService.Current.KeyRepeatDelayMs = value;
            OnPropertyChanged();
        }
    }

    public int KeyRepeatIntervalMs
    {
        get => _configService.Current.KeyRepeatIntervalMs;
        set
        {
            _configService.Current.KeyRepeatIntervalMs = value;
            OnPropertyChanged();
        }
    }

    public bool KeyboardA11yNavigationEnabled
    {
        get => _configService.Current.KeyboardA11yNavigationEnabled;
        set
        {
            _configService.Current.KeyboardA11yNavigationEnabled = value;
            OnPropertyChanged();
        }
    }

    public A11yFocusOwner A11yFocusOwner => Keyboard.A11yFocusOwner;

    public bool ReducedMotionEnabled
    {
        get => _configService.Current.ReducedMotionEnabled;
        set
        {
            _configService.Current.ReducedMotionEnabled = value;
            OnPropertyChanged();
        }
    }

    public bool TtsOnHover
    {
        get => _configService.Current.TtsOnHover;
        set
        {
            _configService.Current.TtsOnHover = value;
            OnPropertyChanged();
        }
    }

    public MainViewModel(
        ConfigService          configService,
        LayoutService          layoutService,
        KeyboardViewModel      keyboardViewModel,
        ProfileService         profileService,
        SettingsViewModel      settingsViewModel,
        ClipboardViewModel     clipboardViewModel,
        SuggestionBarViewModel suggestionBarViewModel,
        AutoCompleteService    autoCompleteService,
        InputService           inputService,
        OskLauncherService     oskLauncher,
        LiveRegionService      liveRegion,
        AiService              aiService,
        AiTextCaptureService   aiTextCaptureService,
        SoundService           soundService,
        ScratchPadViewModel    scratchPadViewModel,
        AnchoredPanelService   anchoredPanels,
        ImeStateService        imeState)
    {
        _configService  = configService;
        _layoutService  = layoutService;
        _profileService = profileService;
        _liveRegion = liveRegion;
        _aiService = aiService;
        _aiTextCaptureService = aiTextCaptureService;
        _soundService = soundService;
        _scratchPadVm = scratchPadViewModel;
        _anchoredPanels = anchoredPanels;

        Keyboard     = keyboardViewModel;
        Settings     = settingsViewModel;
        Clipboard    = clipboardViewModel;
        AutoComplete = suggestionBarViewModel;
        _autoCompleteService = autoCompleteService;
        _inputService = inputService;
        _imeState = imeState;
        _oskLauncher = oskLauncher;

        keyboardViewModel.ScratchPadForegroundBox = () =>
        {
            if (_scratchPadWindow is not { IsVisible: true } pad) return null;

            var fg = Win32.GetForegroundWindow();
            if (fg == IntPtr.Zero) return null;

            return AnchoredPanelWindowBase.IsOwnProcessWindow(fg) &&
                   _autoCompleteService.IsScratchPadTarget(_profileService.ExternalForegroundSequence)
                   ? pad.InputBox : null;
        };

        keyboardViewModel.ClipboardSearchBox = () =>
        {
            if (_clipboardPanelWindow is not { IsVisible: true } clipboard) return null;

            var fg = Win32.GetForegroundWindow();
            if (fg == IntPtr.Zero) return null;

            return AnchoredPanelWindowBase.IsOwnProcessWindow(fg) &&
                   _autoCompleteService.IsClipboardSearchTarget(_profileService.ExternalForegroundSequence)
                   ? clipboard.SearchBox : null;
        };

        bool EnsureScratchPadInputTarget()
        {
            var padBox = keyboardViewModel.ScratchPadForegroundBox?.Invoke();
            if (padBox is null) return false;
            if (_scratchPadWindow is not { IsVisible: true } pad) return false;

            var padHwnd = new WindowInteropHelper(pad).Handle;
            if (!AnchoredPanelWindowBase.EnsureForeground(padHwnd))
                return false;

            ScratchPadImePolicy.ConfigureTextBox(padBox, _inputService.Mode);
            if (!padBox.IsKeyboardFocused) System.Windows.Input.Keyboard.Focus(padBox);
            return true;
        }

        bool EnsurePanelInputTarget()
        {
            if (EnsureScratchPadInputTarget()) return true;

            var searchBox = keyboardViewModel.ClipboardSearchBox?.Invoke();
            if (searchBox is null) return false;
            if (_clipboardPanelWindow is not { IsVisible: true } clipboard) return false;

            var clipboardHwnd = new WindowInteropHelper(clipboard).Handle;
            if (!AnchoredPanelWindowBase.EnsureForeground(clipboardHwnd))
                return false;

            ScratchPadImePolicy.ConfigureTextBox(searchBox, _inputService.Mode);
            if (!searchBox.IsKeyboardFocused) System.Windows.Input.Keyboard.Focus(searchBox);
            return true;
        }

        suggestionBarViewModel.PrepareInputTarget = EnsurePanelInputTarget;
        clipboardViewModel.PrepareInputTarget = EnsureScratchPadInputTarget;
        clipboardViewModel.FinalizeCompositionBeforePaste = () => _autoCompleteService.OnSeparator();

        _anchoredPanels.Register(
            "clipboard", order: 0,
            factory: () =>
            {
                var w = _clipboardPanelWindow ??= new ClipboardPanelWindow(Clipboard);
                w.OnCloseRequested += () => _anchoredPanels.Hide("clipboard");
                w.OnSearchBoxFocused += () => _autoCompleteService.MarkClipboardSearchFocused(_profileService.ExternalForegroundSequence);
                Clipboard.RestoreInputTarget = w.RestoreInputForeground;
                w.GetInputTargetToPreserveOnHide = () => _scratchPadWindow is { IsVisible: true } scratchPad
                    ? new WindowInteropHelper(scratchPad).Handle
                    : IntPtr.Zero;
                return w;
            },
            onBeforeShow: () =>
            {
                var scratchPadHwnd = _scratchPadWindow is { IsVisible: true } pad
                    ? new WindowInteropHelper(pad).Handle
                    : IntPtr.Zero;
                _clipboardPanelWindow?.CapturePreviousForeground(scratchPadHwnd);
            },
            onHide: () => _autoCompleteService.EndClipboardSearchSession());

        _anchoredPanels.Register(
            "scratchpad", order: 1,
            factory: () =>
            {
                var w = _scratchPadWindow ??= new ScratchPadWindow(_scratchPadVm);
                w.OnCloseRequested += () => _anchoredPanels.Hide("scratchpad");
                w.OnInputBoxFocused += () => _autoCompleteService.MarkScratchPadFocused(_profileService.ExternalForegroundSequence);
                return w;
            },
            onShow: () =>
            {
                if (_scratchPadWindow is not { } pad) return;

                _autoCompleteService.BeginScratchPadSession();

                AnchoredPanelWindowBase.EnsureForeground(new WindowInteropHelper(pad).Handle);

                ScratchPadImePolicy.ConfigureTextBox(pad.InputBox, _inputService.Mode);
                pad.FocusTextBox();
            },
            onHide: () => { _scratchPadVm.SaveNow(); _autoCompleteService.EndScratchPadSession(); });

        _profileService.ForegroundAppChanged += OnForegroundAppChanged;
        _configService.ConfigChanged += OnConfigChanged;
        _inputService.SpecialActionRequested += OnSpecialActionRequested;
        Keyboard.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(KeyboardViewModel.A11yFocusOwner))
                OnPropertyChanged(nameof(A11yFocusOwner));
        };
        _layoutService.LayoutsChanged += OnLayoutsChanged;

        RebuildHeaderButtons();
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName == "DefaultLayout")
        {
            SwitchLayout(_configService.Current.DefaultLayout);
            return;
        }
        if (propertyName == "HeaderButtons")
            RebuildHeaderButtons();

        OnPropertyChanged(nameof(DwellEnabled));
        OnPropertyChanged(nameof(DwellTimeMs));
        OnPropertyChanged(nameof(AutoCompleteEnabled));
        OnPropertyChanged(nameof(KeyRepeatEnabled));
        OnPropertyChanged(nameof(KeyRepeatDelayMs));
        OnPropertyChanged(nameof(KeyRepeatIntervalMs));
        OnPropertyChanged(nameof(KeyboardA11yNavigationEnabled));
        OnPropertyChanged(nameof(ReducedMotionEnabled));
        OnPropertyChanged(nameof(TtsOnHover));
    }

    private void OnLayoutsChanged()
    {
        _layoutService.InvalidateCache();
        _displayToFileName.Clear();
        var fileNames    = _layoutService.GetAvailableLayouts();
        var displayNames = new List<string>();
        foreach (var fn in fileNames)
        {
            var l = _layoutService.TryLoad(fn);
            var display = l?.Name ?? fn;
            _displayToFileName[display] = fn;
            displayNames.Add(display);
        }
        AvailableLayouts = new ObservableCollection<string>(displayNames);

        if (!string.IsNullOrEmpty(CurrentLayoutName))
            SwitchLayout(CurrentLayoutName);
    }

    public Task InitializeAsync()
    {
        _displayToFileName.Clear();
        var fileNames    = _layoutService.GetAvailableLayouts();
        var displayNames = new List<string>();
        foreach (var fn in fileNames)
        {
            var l = _layoutService.TryLoad(fn);
            var display = l?.Name ?? fn;
            _displayToFileName[display] = fn;
            displayNames.Add(display);
        }
        AvailableLayouts = new ObservableCollection<string>(displayNames);

        var defaultName = _configService.Current.DefaultLayout;
        if (!fileNames.Contains(defaultName) && fileNames.Count > 0)
        {
            var fallback = fileNames[0];
            System.Diagnostics.Debug.WriteLine($"기본 레이아웃 '{defaultName}'이(가) 존재하지 않아 '{fallback}'(으)로 폴백합니다.");
            defaultName = fallback;
            _configService.Update(c => c.DefaultLayout = fallback, "DefaultLayout");
        }
        SwitchLayout(defaultName);

        if (_configService.Current.SwitchScanEnabled)
            Keyboard.StartScan();

        return Task.CompletedTask;
    }

    partial void OnCurrentLayoutNameChanged(string value)
    {
        if (_isSwitching || string.IsNullOrEmpty(value)) return;
        SwitchLayout(value);
    }

    [RelayCommand]
    public void SwitchLayout(string name)
    {
        _isSwitching = true;
        try
        {
            var fileName = _displayToFileName.TryGetValue(name, out var fn) ? fn : name;

            var layout = _layoutService.TryLoad(fileName, ex =>
            {
                App.LogError(ex);

                var fallbackDisplay = AvailableLayouts.FirstOrDefault(l => l != name);
                if (fallbackDisplay is not null
                    && _displayToFileName.TryGetValue(fallbackDisplay, out var fbFile))
                {
                    var fb = _layoutService.TryLoad(fbFile);
                    if (fb is not null)
                    {
                        Keyboard.LoadLayout(fb);
                        CurrentLayoutName = fb.Name;
                    }
                }

                WpfApp.Current.Dispatcher.BeginInvoke(() =>
                    WpfMsgBox.Show(
                        $"레이아웃 '{name}'을 불러오지 못했습니다.\n{ex.Message}\n\n기본 레이아웃으로 전환합니다.",
                        "레이아웃 오류",
                        WpfMsgBoxButton.OK,
                        WpfMsgBoxImage.Warning));
            });

            if (layout is null) return;
            Keyboard.LoadLayout(layout);
            CurrentLayoutName = layout.Name;

            _autoCompleteService.ResetState();
        }
        finally
        {
            _isSwitching = false;
        }
    }

    [RelayCommand]
    private void DismissUpdate()
    {
        UpdateVersion = null;
        UpdateUrl = null;
        UpdateInstallerUrl = null;
        UpdateStatusMessage = null;
    }

    [RelayCommand]
    private void OpenReleasePage()
    {
        if (!string.IsNullOrEmpty(UpdateUrl))
            Process.Start(new ProcessStartInfo(UpdateUrl) { UseShellExecute = true });
    }

    [RelayCommand]
    private async Task DownloadAndInstallUpdate()
    {
        if (string.IsNullOrEmpty(UpdateInstallerUrl) || string.IsNullOrEmpty(UpdateVersion))
            return;

        try
        {
            if (PathResolver.IsPortable)
            {
                WpfMsgBox.Show(
                    "포터블 버전에서는 자동 업데이트를 지원하지 않습니다.\n수동으로 최신 버전을 다운로드해주세요.",
                    "포터블 버전",
                    WpfMsgBoxButton.OK,
                    WpfMsgBoxImage.Information);
                OpenReleasePage();
                return;
            }

            IsDownloading = true;
            DownloadProgress = 0;
            UpdateStatusMessage = $"버전 {UpdateVersion} 다운로드 중...";

            var downloadService = App.Services.GetRequiredService<DownloadService>();
            var tempDir = Path.GetTempPath();
            var installerFileName = $"AltKey-Setup-{UpdateVersion}.exe";
            var installerPath = Path.Combine(tempDir, installerFileName);

            var progress = new Progress<double>(p => DownloadProgress = p);

            await downloadService.DownloadAsync(
                UpdateInstallerUrl,
                installerPath,
                progress);

            IsDownloading = false;
            UpdateStatusMessage = "설치를 시작합니다...";

            IsInstalling = true;
            var installerService = App.Services.GetRequiredService<InstallerService>();
            await installerService.RunInstallerAsync(
                installerPath,
                autoRestart: true,
                requestElevation: false);
        }
        catch (Exception ex)
        {
            IsDownloading = false;
            IsInstalling = false;
            UpdateStatusMessage = "업데이트 실패";

            WpfMsgBox.Show(
                $"업데이트 중 오류가 발생했습니다:\n{ex.Message}\n\nGitHub 릴리즈 페이지에서 수동으로 다운로드해주세요.",
                "업데이트 오류",
                WpfMsgBoxButton.OK,
                WpfMsgBoxImage.Error);

            OpenReleasePage();
        }
    }

    [RelayCommand]
    private void CancelDownload()
    {
        IsDownloading = false;
        DownloadProgress = 0;
        UpdateStatusMessage = "다운로드가 취소되었습니다.";
    }

    [RelayCommand]
    private void ToggleClipboardPanel() => _anchoredPanels.Toggle("clipboard");

    private ScratchPadWindow? _scratchPadWindow;
    private ClipboardPanelWindow? _clipboardPanelWindow;

    [RelayCommand]
    private void ToggleScratchPad() => _anchoredPanels.Toggle("scratchpad");

    [RelayCommand]
    private void SendOsk()
    {
        var result = _oskLauncher.Toggle(() =>
            _inputService.SendCombo([VirtualKeyCode.VK_LWIN, VirtualKeyCode.VK_LCONTROL, VirtualKeyCode.VK_O]));

        _liveRegion.Announce(result == OskToggleResult.Close ? "화면 키보드 닫기" : "화면 키보드 열기");
    }


    [ObservableProperty]
    private bool isAiProcessing;

    private CancellationTokenSource? _aiCts;

    private const int CaptureMaxAttempts = 3;
    private const int FocusWaitPollDelayMs = 40;
    private const int FocusWaitPollCount = 25;

    private async Task<bool> WaitForFocusInTargetAsync(uint targetPid, CancellationToken ct)
    {
        try
        {
            for (int i = 0; i < FocusWaitPollCount; i++)
            {
                var foc = System.Windows.Automation.AutomationElement.FocusedElement;
                if (foc != null && foc.Current.ProcessId == targetPid)
                    return true;
                await Task.Delay(FocusWaitPollDelayMs, ct);
            }
        }
        catch {  }
        return false;
    }

    private void TryFocusLastExternalTarget()
    {
        var fg = Win32.GetForegroundWindow();
        Win32.GetWindowThreadProcessId(fg, out var pid);
        if (pid != (uint)Environment.ProcessId) return;

        var target = _profileService.LastExternalForegroundHwnd;
        if (target == IntPtr.Zero || !Win32.IsWindow(target)) return;

        Win32.SetForegroundWindow(target);
    }

    [RelayCommand]
    private async Task ExecuteAi()
    {
        await ExecuteAiCoreAsync("");
    }

    private async Task ExecuteAiCoreAsync(string prompt)
    {
        if (IsAiProcessing) return;
        IsAiProcessing = true;
        _aiCts = new CancellationTokenSource();
        var ct = _aiCts.Token;
        string? originalClipboard = null;
        try
        {
            await Task.Yield();

            await WpfApp.Current.Dispatcher.InvokeAsync(() =>
                originalClipboard = ClipboardHelper.GetTextWithRetry());

            var target = _profileService.LastExternalForegroundHwnd;
            Win32.GetWindowThreadProcessId(target, out var targetPid);

            string? selectedText = null;

            TryFocusLastExternalTarget();
            if (target != IntPtr.Zero && Win32.IsWindow(target))
                await WaitForFocusInTargetAsync(targetPid, ct);

            selectedText = await Task.Run(() => _aiTextCaptureService.CaptureSelectedText(), ct);

            if (!string.IsNullOrWhiteSpace(selectedText))
            {
                Debug.WriteLine("[AI] 선택 텍스트 캡처 성공 (UIA 경로)");
            }
            else
            {
                for (int attempt = 1; attempt <= CaptureMaxAttempts; attempt++)
                {
                    TryFocusLastExternalTarget();
                    if (target != IntPtr.Zero && Win32.IsWindow(target))
                        await WaitForFocusInTargetAsync(targetPid, ct);

                    _inputService.SendCombo([VirtualKeyCode.VK_CONTROL, VirtualKeyCode.VK_C]);
                    await Task.Delay(220, ct);

                    selectedText = null;
                    await WpfApp.Current.Dispatcher.InvokeAsync(() =>
                        selectedText = ClipboardHelper.GetTextWithRetry());

                    if (!string.IsNullOrWhiteSpace(selectedText))
                        break;

                    Debug.WriteLine($"[AI] 선택 텍스트 캡처 실패 (시도 {attempt}/{CaptureMaxAttempts})");
                }
            }

            if (string.IsNullOrWhiteSpace(selectedText))
            { _liveRegion.Announce("선택된 텍스트를 읽을 수 없습니다. 텍스트를 선택한 뒤 AI 버튼을 다시 누르세요."); return; }

            _liveRegion.Announce("AI 처리 중...");
            var result = await _aiService.ProcessTextAsync(selectedText, prompt, ct);

            await WpfApp.Current.Dispatcher.InvokeAsync(() =>
                ClipboardHelper.SetTextWithRetry(result));
            await Task.Delay(50, ct);
            _inputService.SendCombo([VirtualKeyCode.VK_CONTROL, VirtualKeyCode.VK_V]);
            _soundService.Play();
            await Task.Delay(100, ct);
            _liveRegion.Announce("AI 처리 완료");
        }
        catch (AiServiceException ex) { _liveRegion.Announce($"AI 실패: {ex.Message}"); }
        catch (OperationCanceledException) { _liveRegion.Announce("AI 취소됨"); }
        catch (Exception ex) { _liveRegion.Announce("AI 오류"); Debug.WriteLine($"[AI] {ex}"); }
        finally
        {
            if (originalClipboard is not null)
            {
                try { await Task.Delay(200);
                    await WpfApp.Current.Dispatcher.InvokeAsync(() =>
                        ClipboardHelper.SetTextWithRetry(originalClipboard));
                } catch { }
            }
            IsAiProcessing = false; _aiCts?.Dispose(); _aiCts = null;
        }
    }

    [RelayCommand] private void CancelAi() => _aiCts?.Cancel();

    private void OnSpecialActionRequested(KeyAction action)
    {
        if (action is AiAction aiAction)
        {
            _ = ExecuteAiCoreAsync(aiAction.Prompt);
        }
    }


    [ObservableProperty] private ObservableCollection<HeaderButtonVm> headerButtonsLeft = [];
    [ObservableProperty] private ObservableCollection<HeaderButtonVm> headerButtonsRight = [];

    public void RebuildHeaderButtons()
    {
        var configs = _configService.Current.HeaderButtons;
        if (configs.Count == 0)
        {
            configs = HeaderButtonConfig.CreateDefaults();
            _configService.Current.HeaderButtons = configs;
            _configService.Save();
        }
        else
        {
            var ensured = HeaderButtonConfig.EnsureAllBuiltIns(configs);
            if (ensured.Count != configs.Count)
            {
                _configService.Current.HeaderButtons = ensured;
                _configService.Save();
                configs = ensured;
            }
        }
        var left  = new ObservableCollection<HeaderButtonVm>();
        var right = new ObservableCollection<HeaderButtonVm>();
        foreach (var cfg in configs)
        {
            if (!cfg.Visible) continue;
            var vm = CreateHeaderButtonVm(cfg);
            if (vm is null) continue;
            if (cfg.Position == "Left") left.Add(vm); else right.Add(vm);
        }
        HeaderButtonsLeft  = left;
        HeaderButtonsRight = right;
    }

    private HeaderButtonVm? CreateHeaderButtonVm(HeaderButtonConfig config)
    {
        if (config.Kind == HeaderButtonKind.Custom)
        {
            return CreateCustomHeaderButtonVm(config);
        }

        return config.Id switch
        {
            HeaderButtonConfig.IdClipboard => CreateBuiltInHeaderButtonVm(config, ToggleClipboardPanelCommand),
            HeaderButtonConfig.IdAutoComplete => CreateBuiltInHeaderButtonVm(config, command: null, isToggle: true),
            HeaderButtonConfig.IdOsk => CreateBuiltInHeaderButtonVm(config, SendOskCommand),
            HeaderButtonConfig.IdSettings => CreateBuiltInHeaderButtonVm(config, Settings.OpenSettingsCommand),
            HeaderButtonConfig.IdAi => CreateBuiltInHeaderButtonVm(config, ExecuteAiCommand),
            HeaderButtonConfig.IdScratchPad => CreateBuiltInHeaderButtonVm(config, ToggleScratchPadCommand),
            _ => null
        };
    }

    private HeaderButtonVm CreateBuiltInHeaderButtonVm(
        HeaderButtonConfig config,
        System.Windows.Input.ICommand? command,
        bool isToggle = false,
        double width = 32,
        double fontSize = 14)
    {
        return new HeaderButtonVm
        {
            Id = config.Id,
            Icon = HeaderButtonConfig.GetBuiltInIconText(config.Id),
            Label = HeaderButtonConfig.GetDisplayName(config.Id),
            ToolTip = HeaderButtonConfig.GetBuiltInTooltip(config.Id),
            AccessibleName = HeaderButtonConfig.GetBuiltInAccessibleName(config.Id),
            AccessibleHelp = BuildHeaderActionHelp(config.CustomAction, config.Id),
            Command = command,
            IsToggle = isToggle,
            Width = width,
            FontSize = fontSize
        };
    }

    private HeaderButtonVm? CreateCustomHeaderButtonVm(HeaderButtonConfig config)
    {
        if (config.CustomAction is null)
            return null;

        return new HeaderButtonVm
        {
            Id = config.Id,
            Icon = string.IsNullOrWhiteSpace(config.IconText) ? "새" : config.IconText,
            Label = HeaderButtonConfig.GetDisplayName(config.Id),
            ToolTip = string.IsNullOrWhiteSpace(config.Tooltip) ? "커스텀 상단바 단축키" : config.Tooltip,
            AccessibleName = string.IsNullOrWhiteSpace(config.AccessibleName) ? config.Tooltip : config.AccessibleName,
            AccessibleHelp = BuildHeaderActionHelp(config.CustomAction, null),
            Command = new RelayCommand(() => ExecuteHeaderButtonAction(config.CustomAction)),
            Width = 32,
            FontSize = 12
        };
    }

    private void ExecuteHeaderButtonAction(KeyAction? action)
    {
        if (action is null)
            return;

        if (action is SendKeyAction { Vk: "VK_HANGUL" })
        {
            _autoCompleteService.ToggleInputLanguage();
            return;
        }

        _inputService.HandleAction(action);
    }

    private static string BuildHeaderActionHelp(KeyAction? action, string? builtInId)
    {
        if (builtInId is not null)
        {
            return builtInId switch
            {
                HeaderButtonConfig.IdClipboard => "클립보드 패널을 엽니다.",
                HeaderButtonConfig.IdAutoComplete => "자동완성을 켜거나 끕니다.",
                HeaderButtonConfig.IdOsk => "화면 키보드를 열거나 닫습니다.",
                HeaderButtonConfig.IdSettings => "설정 창을 엽니다.",
                HeaderButtonConfig.IdAi => "선택한 텍스트를 AI로 가공합니다.",
                HeaderButtonConfig.IdScratchPad => "빠른 메모를 엽니다.",
                _ => ""
            };
        }

        return action switch
        {
            SendKeyAction sendKey => $"{sendKey.Vk} 키를 보냅니다.",
            SendComboAction sendCombo => $"{string.Join(" + ", sendCombo.Keys)} 조합키를 보냅니다.",
            ToggleStickyAction sticky => $"{sticky.Vk} 고정 상태를 전환합니다.",
            SwitchLayoutAction switchLayout => $"{switchLayout.Name} 레이아웃으로 전환합니다.",
            RunAppAction runApp => $"{runApp.Path} 프로그램을 실행합니다.",
            BoilerplateAction => "미리 지정한 텍스트를 입력합니다.",
            ShellCommandAction => "셸 명령을 실행합니다.",
            VolumeControlAction volume => $"볼륨을 {volume.Direction} 방향으로 조절합니다.",
            ClipboardPasteAction => "지정한 텍스트를 클립보드로 붙여넣습니다.",
            ToggleFunctionLayerAction => "Fn 레이어 상태를 전환합니다.",
            AiAction => "선택한 텍스트를 AI로 가공합니다.",
            _ => ""
        };
    }

    private void OnForegroundAppChanged(string processName)
    {
        WpfApp.Current.Dispatcher.Invoke(() =>
        {
            var config = _configService.Current;
            if (!config.AutoProfileSwitch) return;
            if (config.Profiles.TryGetValue(processName, out var layoutName))
            {
                try { SwitchLayout(layoutName); }
                catch { }
            }
        });
    }
}

public class HeaderButtonVm : ObservableObject
{
    public string Id { get; init; } = "";
    public string Icon { get; init; } = "";
    public string Label { get; init; } = "";
    public string ToolTip { get; init; } = "";
    public string AccessibleName { get; init; } = "";
    public string AccessibleHelp { get; init; } = "";
    public System.Windows.Input.ICommand? Command { get; init; }
    public bool IsToggle { get; init; }
    public double Width { get; init; } = 32;
    public double FontSize { get; init; } = 14;

    public bool IsAiButton => Id == HeaderButtonConfig.IdAi;
}
