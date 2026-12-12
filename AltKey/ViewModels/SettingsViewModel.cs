using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using AltKey.Models;
using AltKey.Services;
using WpfApp = System.Windows.Application;
using WpfMsgBox = System.Windows.MessageBox;
using WpfMsgBoxButton = System.Windows.MessageBoxButton;
using WpfMsgBoxImage = System.Windows.MessageBoxImage;
using WpfMsgBoxResult = System.Windows.MessageBoxResult;
using WpfDialog = Microsoft.Win32;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AltKey.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly ConfigService        _configService;
    private readonly ThemeService         _themeService;
    private readonly LayoutService        _layoutService;
    private readonly StartupService       _startupService;
    private readonly SoundService         _soundService;
    private readonly UpdateService        _updateService;
    private readonly DownloadService      _downloadService;
    private readonly InstallerService     _installerService;
    private readonly AiService            _aiService;
    private readonly ModelStore           _modelStore;
    private readonly LocalGgufBackend     _localBackend;
    private readonly SettingsBackupService _backupService;
    private readonly ClipboardService      _clipboardService;
    private readonly ScratchPadService     _scratchPadService;
    private readonly KoreanDictionary      _koreanDictionary;
    private readonly EnglishDictionary     _englishDictionary;

    private CancellationTokenSource?      _downloadCts;
    private CancellationTokenSource?      _localAiDownloadCts;

    private AltKey.Views.SettingsWindow? _settingsWindow;
    private AltKey.Views.SwitchScanSettingsWindow? _switchScanSettingsWindow;
    private AltKey.Views.FocusA11ySettingsWindow? _focusA11ySettingsWindow;


    [ObservableProperty] private string themeMode      = "system";
    [ObservableProperty] private string materialMode   = "plastic";
    [ObservableProperty] private bool   alwaysOnTop    = true;
    [ObservableProperty] private bool   activeOpacityEnabled;
    [ObservableProperty] private double opacityActive  = 1.0;
    [ObservableProperty] private bool   idleOpacityEnabled;
    [ObservableProperty] private double opacityIdle    = 1.0;
    [ObservableProperty] private int    fadeDelaySec   = 5;
    [ObservableProperty] private bool   dwellEnabled   = false;
    [ObservableProperty] private int    dwellTimeMs    = 800;
    [ObservableProperty] private string selectedLayout = "";
    [ObservableProperty] private bool   autoProfileSwitch = false;
    [ObservableProperty] private int    windowScale    = 100;
    [ObservableProperty] private bool   skipCloseConfirm = false;
    [ObservableProperty] private bool   clipboardCloseAfterPaste = true;

    [ObservableProperty] private bool runOnStartup;

    public bool IsPackagedStartup => StartupService.IsPackaged;

    [ObservableProperty] private bool soundEnabled;
    [ObservableProperty] private string soundFilePath = "";
    [ObservableProperty] private int soundPreset = 1;
    [ObservableProperty] private int soundVolume = 100;

    public bool SoundIsOne   { get => SoundPreset == 1; set { if (value) SoundPreset = 1; } }
    public bool SoundIsTwo   { get => SoundPreset == 2; set { if (value) SoundPreset = 2; } }
    public bool SoundIsThree { get => SoundPreset == 3; set { if (value) SoundPreset = 3; } }
    public bool SoundIsFour  { get => SoundPreset == 4; set { if (value) SoundPreset = 4; } }
    public bool SoundIsFive  { get => SoundPreset == 5; set { if (value) SoundPreset = 5; } }
    public bool SoundIsSix   { get => SoundPreset == 6; set { if (value) SoundPreset = 6; } }
    public bool SoundIsSeven { get => SoundPreset == 7; set { if (value) SoundPreset = 7; } }



    [ObservableProperty]
    private bool keyRepeatEnabled;
    [ObservableProperty]
    private int keyRepeatDelayMs;
    [ObservableProperty]
    private int keyRepeatIntervalMs;

    [ObservableProperty]
    private int keyFontScalePercent = 100;

    [ObservableProperty]
    private bool keyboardA11yNavigationEnabled;
    [ObservableProperty]
    private KeyboardA11yNavigationScope keyboardA11yNavigationScope = KeyboardA11yNavigationScope.KeysOnly;
    public bool ScopeIsKeysOnly { get => KeyboardA11yNavigationScope == KeyboardA11yNavigationScope.KeysOnly; set { if (value) KeyboardA11yNavigationScope = KeyboardA11yNavigationScope.KeysOnly; } }
    public bool ScopeIsKeysAndSuggestions { get => KeyboardA11yNavigationScope == KeyboardA11yNavigationScope.KeysAndSuggestions; set { if (value) KeyboardA11yNavigationScope = KeyboardA11yNavigationScope.KeysAndSuggestions; } }
    public bool ScopeIsAllControls { get => KeyboardA11yNavigationScope == KeyboardA11yNavigationScope.AllControls; set { if (value) KeyboardA11yNavigationScope = KeyboardA11yNavigationScope.AllControls; } }
    [ObservableProperty]
    private bool keyboardA11yAnnounceFocus;
    [ObservableProperty]
    private string keyboardA11yExitKey = "VK_ESCAPE";

    [ObservableProperty]
    private bool ttsEnabled;
    [ObservableProperty]
    private bool ttsOnHover;
    [ObservableProperty]
    private int ttsRate;

    [ObservableProperty]
    private bool reducedMotionEnabled;

    [ObservableProperty]
    private bool switchScanEnabled;
    [ObservableProperty]
    private int switchScanIntervalMs;
    [ObservableProperty]
    private bool switchScanTwoSwitch;
    [ObservableProperty]
    private SwitchScanMode switchScanMode = SwitchScanMode.Linear;
    public bool ScanModeIsLinear { get => SwitchScanMode == SwitchScanMode.Linear; set { if (value) SwitchScanMode = SwitchScanMode.Linear; } }
    public bool ScanModeIsRowColumn { get => SwitchScanMode == SwitchScanMode.RowColumn; set { if (value) SwitchScanMode = SwitchScanMode.RowColumn; } }
    public bool ScanModeIsManual { get => SwitchScanMode == SwitchScanMode.Manual; set { if (value) SwitchScanMode = SwitchScanMode.Manual; } }
    [ObservableProperty]
    private int switchScanInitialDelayMs;
    [ObservableProperty]
    private int switchScanSelectPauseMs;
    [ObservableProperty]
    private int switchScanCyclesBeforePause;
    [ObservableProperty]
    private bool switchScanWrapEnabled;
    [ObservableProperty]
    private string switchScanNextKey = "VK_TAB";
    [ObservableProperty]
    private string switchScanSelectKey = "VK_RETURN";
    [ObservableProperty]
    private string switchScanSecondarySelectKey = "VK_SPACE";
    [ObservableProperty]
    private string switchScanPreviousKey = "";
    [ObservableProperty]
    private string switchScanPauseKey = "";
    [ObservableProperty]
    private bool switchScanIncludeSuggestions;
    [ObservableProperty]
    private SwitchScanSuggestionPriority switchScanSuggestionPriority = SwitchScanSuggestionPriority.BeforeKeyboard;
    public bool PriorityIsBeforeKeyboard { get => SwitchScanSuggestionPriority == SwitchScanSuggestionPriority.BeforeKeyboard; set { if (value) SwitchScanSuggestionPriority = SwitchScanSuggestionPriority.BeforeKeyboard; } }
    public bool PriorityIsAfterKeyboard { get => SwitchScanSuggestionPriority == SwitchScanSuggestionPriority.AfterKeyboard; set { if (value) SwitchScanSuggestionPriority = SwitchScanSuggestionPriority.AfterKeyboard; } }
    [ObservableProperty]
    private SwitchScanAnnounceMode switchScanAnnounceMode = SwitchScanAnnounceMode.SelectionOnly;
    public bool AnnounceModeIsOff { get => SwitchScanAnnounceMode == SwitchScanAnnounceMode.Off; set { if (value) SwitchScanAnnounceMode = SwitchScanAnnounceMode.Off; } }
    public bool AnnounceModeIsSelectionOnly { get => SwitchScanAnnounceMode == SwitchScanAnnounceMode.SelectionOnly; set { if (value) SwitchScanAnnounceMode = SwitchScanAnnounceMode.SelectionOnly; } }
    public bool AnnounceModeIsEveryMove { get => SwitchScanAnnounceMode == SwitchScanAnnounceMode.EveryMove; set { if (value) SwitchScanAnnounceMode = SwitchScanAnnounceMode.EveryMove; } }

    [ObservableProperty] private string currentVersion = "";

    [ObservableProperty] private string aiEndpoint = "";
    [ObservableProperty] private string aiApiKey = "";
    [ObservableProperty] private string aiModel = "";
    [ObservableProperty] private string aiPresetId = "translate";
    [ObservableProperty] private bool aiPresetUseEnabled = true;
    [ObservableProperty] private string aiDefaultPrompt = "";
    [ObservableProperty] private int aiTimeoutSeconds;

    public bool AiPresetIsTranslate { get => AiPresetId == "translate"; set { if (value) AiPresetId = "translate"; } }
    public bool AiPresetIsProofread { get => AiPresetId == "proofread"; set { if (value) AiPresetId = "proofread"; } }
    public bool AiPresetIsExpand { get => AiPresetId == "expand"; set { if (value) AiPresetId = "expand"; } }
    public bool AiPresetIsToneCasual { get => AiPresetId == "tone_casual"; set { if (value) AiPresetId = "tone_casual"; } }
    public bool AiPresetIsToneProfessional { get => AiPresetId == "tone_professional"; set { if (value) AiPresetId = "tone_professional"; } }
    public bool AiPresetIsToneFormal { get => AiPresetId == "tone_formal"; set { if (value) AiPresetId = "tone_formal"; } }

    [ObservableProperty]
    private ObservableCollection<HeaderButtonConfig> headerButtons = [];

    private HeaderButtonConfig? _selectedHeaderButton;

    public HeaderButtonConfig? SelectedHeaderButton
    {
        get => _selectedHeaderButton;
        set
        {
            if (ReferenceEquals(_selectedHeaderButton, value))
                return;
            _selectedHeaderButton = value;
            RaiseHeaderButtonSelectionChanged();
        }
    }

    public string? SelectedHeaderButtonId => SelectedHeaderButton?.Id;

    public bool HasSelectedHeaderButton => SelectedHeaderButton is not null;

    public bool HasLeftHeaderButtons => LeftHeaderButtons.Any();

    public bool HasRightHeaderButtons => RightHeaderButtons.Any();

    public bool CanMoveSelectedHeaderButtonUp =>
        SelectedHeaderButton is { } item && HasSameSideNeighbor(item, up: true);

    public bool CanMoveSelectedHeaderButtonDown =>
        SelectedHeaderButton is { } item && HasSameSideNeighbor(item, up: false);

    public string SelectedHeaderButtonDetail =>
        SelectedHeaderButton is { } item ? BuildHeaderButtonDetail(item) : "";

    public IEnumerable<HeaderButtonConfig> LeftHeaderButtons =>
        HeaderButtons.Where(button => button.Position == "Left");

    public IEnumerable<HeaderButtonConfig> RightHeaderButtons =>
        HeaderButtons.Where(button => button.Position == "Right");

    public int CustomHeaderButtonCount =>
        HeaderButtons.Count(button => button.Kind == HeaderButtonKind.Custom);

    public bool CanAddMoreCustomHeaderButtons =>
        CustomHeaderButtonCount < HeaderButtonConfig.MaxCustomButtonCount;

    public string HeaderButtonLimitSummary =>
        $"커스텀 단축키 최대 {HeaderButtonConfig.MaxCustomButtonCount}개, 상단바 좌우 각 {HeaderButtonConfig.MaxVisibleButtonsLeft}개까지 표시할 수 있습니다.";

    public bool IsRunningAsAdmin { get; } = System.Security.Principal.WindowsIdentity.GetCurrent() is { } identity
        && new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

    [ObservableProperty] private bool isCheckingUpdate;
    [ObservableProperty] private bool isDownloading;
    [ObservableProperty] private double downloadProgress;
    [ObservableProperty] private bool isInstalling;
    [ObservableProperty] private string updateStatusMessage = "";
    [ObservableProperty] private bool hasUpdateAvailable;
    [ObservableProperty] private string latestVersion = "";
    [ObservableProperty] private string updateInstallerUrl = "";
    [ObservableProperty] private string updateReleaseUrl = "";

    [ObservableProperty]
    private ObservableCollection<ProfileEntry> profiles = [];

    [ObservableProperty]
    private ObservableCollection<string> availableLayouts = [];

     public bool ThemeIsSystem { get => ThemeMode == "system"; set { if (value) ThemeMode = "system"; } }
     public bool ThemeIsLight  { get => ThemeMode == "Light";  set { if (value) ThemeMode = "Light";  } }
     public bool ThemeIsDark   { get => ThemeMode == "Dark";   set { if (value) ThemeMode = "Dark";   } }
     public bool ThemeIsHighContrast { get => ThemeMode == "HighContrast"; set { if (value) ThemeMode = "HighContrast"; } }

     public bool MaterialIsPlastic { get => MaterialMode == "plastic"; set { if (value) MaterialMode = "plastic"; } }
     public bool MaterialIsMetal   { get => MaterialMode == "metal";   set { if (value) MaterialMode = "metal";   } }
     public bool MaterialIsWood    { get => MaterialMode == "wood";    set { if (value) MaterialMode = "wood";    } }

     public bool IsMaterialEnabled =>
         !(ThemeMode == "HighContrast" || (ThemeMode == "system" && SystemParameters.HighContrast));
     public double IdleOpacityMaximum => ActiveOpacityEnabled ? Math.Clamp(OpacityActive, 0.1, 1.0) : 1.0;
     public bool CanUseIdleOpacity => ActiveOpacityEnabled;
     public bool CanEditIdleOpacity => ActiveOpacityEnabled && IdleOpacityEnabled;

     public double OpacityActivePercent
     {
         get => Math.Round(OpacityActive * 100);
         set => OpacityActive = Math.Clamp(value / 100.0, 0.1, 1.0);
     }

     public double OpacityIdlePercent
     {
         get => Math.Round(OpacityIdle * 100);
         set => OpacityIdle = Math.Clamp(value / 100.0, 0.1, 1.0);
     }

     public double IdleOpacityMaximumPercent => Math.Round(IdleOpacityMaximum * 100);

    [ObservableProperty] private bool isLocalAi;
    [ObservableProperty] private double localAiDownloadProgress;
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleLocalAiDownloadCommand))]
    private bool localAiDownloading;
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleLocalAiDownloadCommand))]
    private bool localAiReady;
    [ObservableProperty] private string localAiStateText = "미로드";
    [ObservableProperty] private int aiLocalIdleUnloadMinutes = 10;

    public string LocalAiDownloadButtonLabel => LocalAiDownloading ? "일시정지" : "엔진 + 모델 다운로드";

    partial void OnLocalAiDownloadingChanged(bool value)
    {
        OnPropertyChanged(nameof(LocalAiDownloadButtonLabel));
    }


    public SettingsViewModel(
        ConfigService        configService,
        ThemeService         themeService,
        LayoutService        layoutService,
        StartupService       startupService,
        SoundService         soundService,
        UpdateService        updateService,
        DownloadService      downloadService,
        InstallerService     installerService,
        AiService            aiService,
        ModelStore           modelStore,
        LocalGgufBackend     localBackend,
        SettingsBackupService backupService,
        ClipboardService     clipboardService,
        ScratchPadService    scratchPadService,
        KoreanDictionary     koreanDictionary,
        EnglishDictionary    englishDictionary)
    {
        _configService  = configService;
        _themeService   = themeService;
        _layoutService  = layoutService;
        _startupService = startupService;
        _soundService   = soundService;
        _updateService  = updateService;
        _downloadService = downloadService;
        _installerService = installerService;
        _aiService      = aiService;
        _modelStore     = modelStore;
        _localBackend   = localBackend;
        _backupService  = backupService;
        _clipboardService = clipboardService;
        _scratchPadService = scratchPadService;
        _koreanDictionary = koreanDictionary;
        _englishDictionary = englishDictionary;
        _configService.ConfigChanged += OnConfigChanged;

        SystemParameters.StaticPropertyChanged += OnSystemPropertyChanged;

        _localBackend.Unloaded += () => LocalAiStateText = "미로드";
        _localBackend.Loaded += () => LocalAiStateText = "로드됨";

        var asmVersion = Assembly.GetExecutingAssembly().GetName().Version;
        CurrentVersion = asmVersion?.ToString(3) ?? "0.1.0";

        _layoutService.LayoutsChanged += OnLayoutsChanged;
        LoadFromConfig();
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName is not nameof(AppConfig.AiDefaultPrompt)
            and not nameof(AppConfig.AiPresetId)
            and not nameof(AppConfig.AiPresetUseEnabled)
            and not nameof(AppConfig.AskBeforeHideToTray)
            and not nameof(AppConfig.Profiles)
            and not nameof(AppConfig.HeaderButtons))
        {
            return;
        }

        LoadFromConfig();
    }

    private void OnLayoutsChanged()
    {
        AvailableLayouts = new ObservableCollection<string>(
            _layoutService.GetAvailableLayouts());
    }

    private void ClampIdleOpacityIfNeeded(bool saveIfChanged)
    {
        var maxIdleOpacity = IdleOpacityMaximum;
        if (OpacityIdle <= maxIdleOpacity + 0.0001)
        {
            return;
        }

        OpacityIdle = maxIdleOpacity;

        if (saveIfChanged && !_isLoading)
        {
            _configService.Update(c => c.OpacityIdle = maxIdleOpacity, nameof(AppConfig.OpacityIdle));
        }
    }

    private bool _isLoading;

    private void LoadFromConfig()
    {
        _isLoading = true;
        try
        {
            var c = _configService.Current;
            ThemeMode      = c.Theme;
            MaterialMode   = c.Material;
            AlwaysOnTop    = c.AlwaysOnTop;
            ActiveOpacityEnabled = c.ActiveOpacityEnabled;
            OpacityActive  = c.OpacityActive;
            IdleOpacityEnabled = c.IdleOpacityEnabled;
            OpacityIdle    = c.OpacityIdle;
            FadeDelaySec   = c.FadeDelayMs / 1000;
            DwellEnabled   = c.DwellEnabled;
            DwellTimeMs    = c.DwellTimeMs;
            SelectedLayout = c.DefaultLayout;
            AutoProfileSwitch = c.AutoProfileSwitch;
            WindowScale    = c.Window.Scale;
            SkipCloseConfirm = !c.AskBeforeHideToTray;
            ClipboardCloseAfterPaste = c.ClipboardCloseAfterPaste;

            RunOnStartup = _startupService.IsEnabled;

            SoundEnabled = c.SoundEnabled;
            SoundFilePath = c.SoundFilePath ?? "";
            SoundPreset = string.IsNullOrEmpty(SoundFilePath)
                ? (c.SoundPreset is >= 1 and <= 7 ? c.SoundPreset : 1)
                : 0;
            SoundVolume = c.SoundVolumePercent;



             KeyRepeatEnabled = c.KeyRepeatEnabled;
             KeyRepeatDelayMs = c.KeyRepeatDelayMs;
             KeyRepeatIntervalMs = c.KeyRepeatIntervalMs;

             KeyFontScalePercent = c.KeyFontScalePercent;

             KeyboardA11yNavigationEnabled = c.KeyboardA11yNavigationEnabled;
             KeyboardA11yNavigationScope = c.KeyboardA11yNavigationScope;
             KeyboardA11yAnnounceFocus = c.KeyboardA11yAnnounceFocus;
             KeyboardA11yExitKey = c.KeyboardA11yExitKey;

             TtsEnabled = c.TtsEnabled;
             TtsOnHover = c.TtsOnHover;
             TtsRate = c.TtsRate;
             ReducedMotionEnabled = c.ReducedMotionEnabled;
             SwitchScanEnabled = c.SwitchScanEnabled;
             SwitchScanIntervalMs = c.SwitchScanIntervalMs;
             SwitchScanTwoSwitch = c.SwitchScanTwoSwitch;
             SwitchScanMode = c.SwitchScanMode;
             SwitchScanInitialDelayMs = c.SwitchScanInitialDelayMs;
             SwitchScanSelectPauseMs = c.SwitchScanSelectPauseMs;
             SwitchScanCyclesBeforePause = c.SwitchScanCyclesBeforePause;
             SwitchScanWrapEnabled = c.SwitchScanWrapEnabled;
             SwitchScanNextKey = c.SwitchScanNextKey;
             SwitchScanSelectKey = c.SwitchScanSelectKey;
             SwitchScanSecondarySelectKey = c.SwitchScanSecondarySelectKey;
             SwitchScanPreviousKey = c.SwitchScanPreviousKey;
             SwitchScanPauseKey = c.SwitchScanPauseKey;
             SwitchScanIncludeSuggestions = c.SwitchScanIncludeSuggestions;
             SwitchScanSuggestionPriority = c.SwitchScanSuggestionPriority;
             SwitchScanAnnounceMode = c.SwitchScanAnnounceMode;

             AiEndpoint = c.AiEndpoint;
             AiApiKey = SecureStorage.Decrypt(c.AiApiKeyEncrypted);
             AiModel = c.AiModel;
             AiPresetId = c.AiPresetId;
             AiPresetUseEnabled = c.AiPresetUseEnabled;
             AiDefaultPrompt = c.AiDefaultPrompt;
             AiTimeoutSeconds = c.AiTimeoutSeconds <= 0 ? 30 : c.AiTimeoutSeconds;
             IsLocalAi = c.AiBackend == "local";
            AiLocalIdleUnloadMinutes = c.AiLocalIdleUnloadMinutes < 0 ? 10 : c.AiLocalIdleUnloadMinutes;
             LocalAiStateText = _localBackend.IsLoaded ? "로드됨" : "미로드";
             UpdateLocalAiReady();

             HeaderButtons = new ObservableCollection<HeaderButtonConfig>(
                 c.HeaderButtons.Select(CloneHeaderButtonConfig));

             RaiseHeaderButtonCollectionChanged();

            Profiles = new ObservableCollection<ProfileEntry>(
                c.Profiles.Select(p => new ProfileEntry(p.Key, p.Value)));
            foreach (var p in Profiles) SubscribeToProfileChanges(p);

            AvailableLayouts = new ObservableCollection<string>(
                _layoutService.GetAvailableLayouts());

            ClampIdleOpacityIfNeeded(saveIfChanged: false);
        }
        finally
        {
            _isLoading = false;
        }

        _soundService.Configure(SoundEnabled, string.IsNullOrEmpty(SoundFilePath) ? null : SoundFilePath, SoundVolume, SoundPreset);
    }


    partial void OnThemeModeChanged(string value)
    {
        if (_isLoading) return;
        _themeService.Apply(value);
        _configService.Update(c => c.Theme = value);
        OnPropertyChanged(nameof(ThemeIsSystem));
        OnPropertyChanged(nameof(ThemeIsLight));
        OnPropertyChanged(nameof(ThemeIsDark));
        OnPropertyChanged(nameof(ThemeIsHighContrast));
        OnPropertyChanged(nameof(IsMaterialEnabled));
    }

    partial void OnMaterialModeChanged(string value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.Material = value);
        _themeService.Apply(ThemeMode);
        OnPropertyChanged(nameof(MaterialIsPlastic));
        OnPropertyChanged(nameof(MaterialIsMetal));
        OnPropertyChanged(nameof(MaterialIsWood));
    }

    private void OnSystemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.HighContrast))
            OnPropertyChanged(nameof(IsMaterialEnabled));
    }

    partial void OnAlwaysOnTopChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.AlwaysOnTop = value);
        if (WpfApp.Current.MainWindow is not null)
            WpfApp.Current.MainWindow.Topmost = value;
    }

    partial void OnActiveOpacityEnabledChanged(bool value)
    {
        if (_isLoading) return;
        OnPropertyChanged(nameof(IdleOpacityMaximum));
        OnPropertyChanged(nameof(IdleOpacityMaximumPercent));
        OnPropertyChanged(nameof(CanUseIdleOpacity));
        OnPropertyChanged(nameof(CanEditIdleOpacity));

        if (!value && IdleOpacityEnabled)
        {
            IdleOpacityEnabled = false;
        }

        ClampIdleOpacityIfNeeded(saveIfChanged: false);
        _configService.Update(c => c.ActiveOpacityEnabled = value, nameof(AppConfig.ActiveOpacityEnabled));
    }

    partial void OnOpacityActiveChanged(double value)
    {
        if (_isLoading) return;
        OnPropertyChanged(nameof(IdleOpacityMaximum));
        OnPropertyChanged(nameof(IdleOpacityMaximumPercent));
        OnPropertyChanged(nameof(CanUseIdleOpacity));
        OnPropertyChanged(nameof(CanEditIdleOpacity));
        ClampIdleOpacityIfNeeded(saveIfChanged: true);
        _configService.Update(c => c.OpacityActive = value, nameof(AppConfig.OpacityActive));
    }

    partial void OnIdleOpacityEnabledChanged(bool value)
    {
        if (_isLoading) return;
        OnPropertyChanged(nameof(CanEditIdleOpacity));
        _configService.Update(c => c.IdleOpacityEnabled = value, nameof(AppConfig.IdleOpacityEnabled));
    }

    partial void OnOpacityIdleChanged(double value)
    {
        if (_isLoading) return;
        var clamped = Math.Min(value, IdleOpacityMaximum);
        if (Math.Abs(clamped - value) > 0.0001)
        {
            OpacityIdle = clamped;
            return;
        }

        _configService.Update(c => c.OpacityIdle = clamped, nameof(AppConfig.OpacityIdle));
    }

    partial void OnFadeDelaySecChanged(int value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.FadeDelayMs = value * 1000, nameof(AppConfig.FadeDelayMs));
    }

    partial void OnDwellEnabledChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.DwellEnabled = value);
    }

    partial void OnDwellTimeMsChanged(int value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.DwellTimeMs = value);
    }

    partial void OnSkipCloseConfirmChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.AskBeforeHideToTray = !value, nameof(AppConfig.AskBeforeHideToTray));
    }

    partial void OnClipboardCloseAfterPasteChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.ClipboardCloseAfterPaste = value, nameof(AppConfig.ClipboardCloseAfterPaste));
    }

    partial void OnAutoProfileSwitchChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.AutoProfileSwitch = value);
    }

    partial void OnSelectedLayoutChanged(string value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.DefaultLayout = value, "DefaultLayout");
    }

    partial void OnWindowScaleChanged(int value)
    {
        if (_isLoading) return;
        var clamped = Math.Clamp(value, 60, 200);
        if (clamped != value) { WindowScale = clamped; return; }
        _configService.Update(c => c.Window.Scale = clamped, "Window.Scale");
    }


    partial void OnRunOnStartupChanged(bool value)
    {
        if (_isLoading) return;
        if (!StartupService.IsPackaged)
        {
            if (value) _startupService.Enable();
            else        _startupService.Disable();
        }
        _configService.Update(c => c.RunOnStartup = value);
    }

    [RelayCommand]
    private void OpenStartupAppsSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"시작 앱 관리 창을 열 수 없습니다: {ex.Message}", "오류", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }


    partial void OnSoundEnabledChanged(bool value)
    {
        if (_isLoading) return;
        _soundService.Configure(value, string.IsNullOrEmpty(SoundFilePath) ? null : SoundFilePath, SoundVolume, SoundPreset);
        _configService.Update(c => c.SoundEnabled = value);
    }

    partial void OnSoundFilePathChanged(string value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.SoundFilePath = string.IsNullOrEmpty(value) ? null : value);
        if (string.IsNullOrEmpty(value)) return;
        _soundService.Configure(SoundEnabled, value, SoundVolume, SoundPreset);
        _soundService.Preview();
    }

    partial void OnSoundPresetChanged(int value)
    {
        if (_isLoading) return;
        if (value != 0)
            SoundFilePath = "";
        _soundService.Configure(SoundEnabled, string.IsNullOrEmpty(SoundFilePath) ? null : SoundFilePath, SoundVolume, value);
        _configService.Update(c => c.SoundPreset = value);
        OnPropertyChanged(nameof(SoundIsOne));
        OnPropertyChanged(nameof(SoundIsTwo));
        OnPropertyChanged(nameof(SoundIsThree));
        OnPropertyChanged(nameof(SoundIsFour));
        OnPropertyChanged(nameof(SoundIsFive));
        OnPropertyChanged(nameof(SoundIsSix));
        OnPropertyChanged(nameof(SoundIsSeven));
        if (value != 0) _soundService.Preview();
    }

    partial void OnSoundVolumeChanged(int value)
    {
        if (_isLoading) return;
        _soundService.Configure(SoundEnabled, string.IsNullOrEmpty(SoundFilePath) ? null : SoundFilePath, value, SoundPreset);
        _configService.Update(c => c.SoundVolumePercent = value);
    }

    [RelayCommand]
    private void BrowseSoundFile()
    {
        var dlg = new WpfDialog.OpenFileDialog { Filter = "WAV 파일|*.wav|모든 파일|*.*" };
        if (dlg.ShowDialog() == true)
        {
            SoundPreset = 0;
            SoundFilePath = dlg.FileName;
        }
    }

    [RelayCommand]
    private void ResetSoundFile()
    {
        SoundPreset = 1;
    }

    partial void OnKeyRepeatEnabledChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.KeyRepeatEnabled = value);
    }

    partial void OnKeyRepeatDelayMsChanged(int value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.KeyRepeatDelayMs = value);
    }

     partial void OnKeyRepeatIntervalMsChanged(int value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.KeyRepeatIntervalMs = value);
     }

     partial void OnKeyFontScalePercentChanged(int value)
     {
         if (_isLoading) return;
         var clamped = Math.Clamp(value, 80, 220);
         if (clamped != value) { KeyFontScalePercent = clamped; return; }
         _configService.Update(c => c.KeyFontScalePercent = clamped, "KeyFontScalePercent");
     }

     partial void OnKeyboardA11yNavigationEnabledChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.KeyboardA11yNavigationEnabled = value, "KeyboardA11yNavigationEnabled");
     }

     partial void OnKeyboardA11yNavigationScopeChanged(KeyboardA11yNavigationScope value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.KeyboardA11yNavigationScope = value, "KeyboardA11yNavigationScope");
         OnPropertyChanged(nameof(ScopeIsKeysOnly));
         OnPropertyChanged(nameof(ScopeIsKeysAndSuggestions));
         OnPropertyChanged(nameof(ScopeIsAllControls));
     }

     partial void OnKeyboardA11yAnnounceFocusChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.KeyboardA11yAnnounceFocus = value, "KeyboardA11yAnnounceFocus");
     }

     partial void OnKeyboardA11yExitKeyChanged(string value)
     {
         if (_isLoading) return;
         string normalized = string.IsNullOrWhiteSpace(value) ? "VK_ESCAPE" : value.Trim().ToUpperInvariant();
         if (normalized != value) { KeyboardA11yExitKey = normalized; return; }
         _configService.Update(c => c.KeyboardA11yExitKey = normalized, "KeyboardA11yExitKey");
     }

     partial void OnTtsEnabledChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.TtsEnabled = value);
     }

     partial void OnTtsOnHoverChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.TtsOnHover = value);
     }

     partial void OnTtsRateChanged(int value)
     {
         if (_isLoading) return;
         var clamped = Math.Clamp(value, -5, 5);
         if (clamped != value) { TtsRate = clamped; return; }
         _configService.Update(c => c.TtsRate = clamped);
     }

     partial void OnReducedMotionEnabledChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.ReducedMotionEnabled = value);
     }

     partial void OnSwitchScanEnabledChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanEnabled = value);
     }

     partial void OnSwitchScanIntervalMsChanged(int value)
     {
         if (_isLoading) return;
         var clamped = Math.Clamp(value, 200, 3000);
         if (clamped != value) { SwitchScanIntervalMs = clamped; return; }
         _configService.Update(c => c.SwitchScanIntervalMs = clamped);
     }

     partial void OnSwitchScanTwoSwitchChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanTwoSwitch = value);
     }

     partial void OnSwitchScanModeChanged(SwitchScanMode value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanMode = value);
         OnPropertyChanged(nameof(ScanModeIsLinear));
         OnPropertyChanged(nameof(ScanModeIsRowColumn));
         OnPropertyChanged(nameof(ScanModeIsManual));
     }

     partial void OnSwitchScanInitialDelayMsChanged(int value)
     {
         if (_isLoading) return;
         var clamped = Math.Clamp(value, 0, 5000);
         if (clamped != value) { SwitchScanInitialDelayMs = clamped; return; }
         _configService.Update(c => c.SwitchScanInitialDelayMs = clamped);
     }

     partial void OnSwitchScanSelectPauseMsChanged(int value)
     {
         if (_isLoading) return;
         var clamped = Math.Clamp(value, 0, 5000);
         if (clamped != value) { SwitchScanSelectPauseMs = clamped; return; }
         _configService.Update(c => c.SwitchScanSelectPauseMs = clamped);
     }

     partial void OnSwitchScanCyclesBeforePauseChanged(int value)
     {
         if (_isLoading) return;
         var clamped = Math.Clamp(value, 0, 20);
         if (clamped != value) { SwitchScanCyclesBeforePause = clamped; return; }
         _configService.Update(c => c.SwitchScanCyclesBeforePause = clamped);
     }

     partial void OnSwitchScanWrapEnabledChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanWrapEnabled = value);
     }

     partial void OnSwitchScanNextKeyChanged(string value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanNextKey = value?.Trim() ?? "");
     }

     partial void OnSwitchScanSelectKeyChanged(string value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanSelectKey = value?.Trim() ?? "");
     }

     partial void OnSwitchScanSecondarySelectKeyChanged(string value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanSecondarySelectKey = value?.Trim() ?? "");
     }

     partial void OnSwitchScanPreviousKeyChanged(string value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanPreviousKey = value?.Trim() ?? "");
     }

     partial void OnSwitchScanPauseKeyChanged(string value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanPauseKey = value?.Trim() ?? "");
     }

     partial void OnSwitchScanIncludeSuggestionsChanged(bool value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanIncludeSuggestions = value);
     }

     partial void OnSwitchScanSuggestionPriorityChanged(SwitchScanSuggestionPriority value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanSuggestionPriority = value);
         OnPropertyChanged(nameof(PriorityIsBeforeKeyboard));
         OnPropertyChanged(nameof(PriorityIsAfterKeyboard));
     }

     partial void OnSwitchScanAnnounceModeChanged(SwitchScanAnnounceMode value)
     {
         if (_isLoading) return;
         _configService.Update(c => c.SwitchScanAnnounceMode = value);
         OnPropertyChanged(nameof(AnnounceModeIsOff));
         OnPropertyChanged(nameof(AnnounceModeIsSelectionOnly));
         OnPropertyChanged(nameof(AnnounceModeIsEveryMove));
     }


    [RelayCommand]
    private void AddProfile()
    {
        var entry = new ProfileEntry("", "");
        SubscribeToProfileChanges(entry);
        Profiles.Add(entry);
        SaveProfiles();
    }

    [RelayCommand]
    private void RemoveProfile(ProfileEntry entry)
    {
        UnsubscribeFromProfileChanges(entry);
        Profiles.Remove(entry);
        SaveProfiles();
    }

    private void SubscribeToProfileChanges(ProfileEntry entry)
    {
        entry.PropertyChanged += OnProfileEntryPropertyChanged;
    }

    private void UnsubscribeFromProfileChanges(ProfileEntry entry)
    {
        entry.PropertyChanged -= OnProfileEntryPropertyChanged;
    }

    private void OnProfileEntryPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_isLoading) return;
        SaveProfiles();
    }

    [RelayCommand]
    private void SaveProfiles()
    {
        _configService.Update(c =>
            c.Profiles = Profiles
                .Where(p => !string.IsNullOrWhiteSpace(p.ProcessName))
                .ToDictionary(p => p.ProcessName.ToLower(), p => p.LayoutName));
    }

    partial void OnAiEndpointChanged(string value) { if (_isLoading) return; _configService.Update(c => c.AiEndpoint = value); }
    partial void OnAiApiKeyChanged(string value) { if (_isLoading) return; _configService.Update(c => c.AiApiKeyEncrypted = SecureStorage.Encrypt(value)); }
    partial void OnAiModelChanged(string value) { if (_isLoading) return; _configService.Update(c => c.AiModel = value); }
    partial void OnAiDefaultPromptChanged(string value) { if (_isLoading) return; _configService.Update(c => c.AiDefaultPrompt = value); }
    partial void OnAiPresetIdChanged(string value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.AiPresetId = value);
        OnPropertyChanged(nameof(AiPresetIsTranslate));
        OnPropertyChanged(nameof(AiPresetIsProofread));
        OnPropertyChanged(nameof(AiPresetIsExpand));
        OnPropertyChanged(nameof(AiPresetIsToneCasual));
        OnPropertyChanged(nameof(AiPresetIsToneProfessional));
        OnPropertyChanged(nameof(AiPresetIsToneFormal));
    }

    partial void OnAiPresetUseEnabledChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.AiPresetUseEnabled = value);
    }
    partial void OnAiTimeoutSecondsChanged(int value)
    {
        if (_isLoading) return;
        var clamped = Math.Clamp(value, 5, 300);
        if (clamped != value) { AiTimeoutSeconds = clamped; return; }
        _configService.Update(c => c.AiTimeoutSeconds = clamped);
    }

    partial void OnIsLocalAiChanged(bool value)
    {
        if (_isLoading) return;
        _configService.Update(c => c.AiBackend = value ? "local" : "api");
    }

    partial void OnAiLocalIdleUnloadMinutesChanged(int value)
    {
        if (_isLoading) return;
        var clamped = Math.Clamp(value, 0, 60);
        if (clamped != value) { AiLocalIdleUnloadMinutes = clamped; return; }
        _configService.Update(c => c.AiLocalIdleUnloadMinutes = clamped);
    }

    [RelayCommand]
    private async Task UnloadLocalAiAsync()
    {
        await _localBackend.UnloadAsync();
        LocalAiStateText = "미로드";
    }

    public void UpdateLocalAiReady()
    {
        LocalAiReady = File.Exists(_modelStore.EnginePath)
                     && File.Exists(_modelStore.ModelPath("gemma-4-E2B_q4_0-it.gguf"));
    }

    [RelayCommand(CanExecute = nameof(CanToggleLocalAiDownload))]
    private void ToggleLocalAiDownload()
    {
        if (LocalAiDownloading)
        {
            _localAiDownloadCts?.Cancel();
            return;
        }

        _ = DownloadLocalAiCoreAsync();
    }

    private bool CanToggleLocalAiDownload() => !LocalAiReady;

    private async Task DownloadLocalAiCoreAsync()
    {
        var manifest = ModelManifest.Default;
        var engineEntry = manifest.GetEntry("engine")!;
        var modelEntry  = manifest.GetEntry("model")!;

        string engineDir = Path.GetDirectoryName(_modelStore.EnginePath)!;

        _localAiDownloadCts = new CancellationTokenSource();
        var ct = _localAiDownloadCts.Token;
        LocalAiDownloading = true;

        LocalAiDownloadProgress = 0;
        var progress = new Progress<double>(p => LocalAiDownloadProgress = p);

        try
        {
            string engineZip = Path.Combine(engineDir, engineEntry.FileName);
            await _modelStore.DownloadAsync(engineEntry.SourceUrl, engineZip, engineEntry.Sha256, ct: ct);

            System.IO.Compression.ZipFile.ExtractToDirectory(engineZip, engineDir, overwriteFiles: true);

            await _modelStore.DownloadAsync(modelEntry.SourceUrl, _modelStore.ModelPath(modelEntry.FileName), modelEntry.Sha256, progress, ct);

            LocalAiDownloadProgress = 100;
            UpdateLocalAiReady();
        }
        catch (OperationCanceledException) when (_localAiDownloadCts?.IsCancellationRequested == true)
        {
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"다운로드에 실패했습니다: {ex.Message}", "로컬 AI", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
        finally
        {
            LocalAiDownloading = false;
            _localAiDownloadCts?.Dispose();
            _localAiDownloadCts = null;
        }
    }

    [RelayCommand]
    private async Task UninstallLocalAiAsync()
    {
        var result = WpfMsgBox.Show(
            "로컬 AI 엔진과 모델(약 3.2GB)을 삭제합니다.\n삭제 후에는 '엔진 + 모델 다운로드'로 다시 받을 수 있습니다.\n\n계속하시겠습니까?",
            "로컬 AI 삭제",
            WpfMsgBoxButton.YesNo,
            WpfMsgBoxImage.Warning);
        if (result != WpfMsgBoxResult.Yes) return;

        try
        {
            await _localBackend.UnloadAsync();
            LocalAiStateText = "미로드";

            var engineDir = Path.GetDirectoryName(_modelStore.EnginePath)!;
            if (Directory.Exists(engineDir))
                Directory.Delete(engineDir, recursive: true);

            var modelFile = _modelStore.ModelPath("gemma-4-E2B_q4_0-it.gguf");
            if (File.Exists(modelFile))
                File.Delete(modelFile);

            var modelPartFile = modelFile + ".part";
            if (File.Exists(modelPartFile))
                File.Delete(modelPartFile);

            LocalAiDownloadProgress = 0;
            UpdateLocalAiReady();
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"로컬 AI 삭제에 실패했습니다: {ex.Message}", "로컬 AI", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task TestAiConnection()
    {
        try
        {
            var msg = await _aiService.TestConnectionAsync();
            WpfMsgBox.Show(msg, "AI 연결", WpfMsgBoxButton.OK, WpfMsgBoxImage.Information);
        }
        catch (AiServiceException ex)
        {
            WpfMsgBox.Show(ex.Message, "AI 연결 실패", WpfMsgBoxButton.OK, WpfMsgBoxImage.Warning);
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"연결 테스트 중 오류: {ex.Message}", "AI 연결", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }

    private static HeaderButtonConfig CloneHeaderButtonConfig(HeaderButtonConfig source) => new()
    {
        Id = source.Id,
        Kind = source.Kind,
        Visible = source.Visible,
        Position = HeaderButtonConfig.NormalizePosition(source.Position),
        DisplayMode = HeaderButtonDisplayMode.IconOnly,
        IconText = source.IconText,
        Tooltip = source.Tooltip,
        AccessibleName = source.AccessibleName,
        CustomAction = CloneKeyAction(source.CustomAction)
    };

    private static KeyAction? CloneKeyAction(KeyAction? action) => action switch
    {
        SendKeyAction sendKey => new SendKeyAction(sendKey.Vk),
        SendComboAction sendCombo => new SendComboAction(sendCombo.Keys.ToList()),
        ToggleStickyAction sticky => new ToggleStickyAction(sticky.Vk),
        SwitchLayoutAction switchLayout => new SwitchLayoutAction(switchLayout.Name),
        RunAppAction runApp => new RunAppAction(runApp.Path, runApp.Args),
        BoilerplateAction boilerplate => new BoilerplateAction(boilerplate.Text),
        ShellCommandAction shell => new ShellCommandAction(shell.Command, shell.Shell),
        VolumeControlAction volume => new VolumeControlAction(volume.Direction, volume.Step),
        ClipboardPasteAction clipboard => new ClipboardPasteAction(clipboard.Text),
        ToggleFunctionLayerAction => new ToggleFunctionLayerAction(),
        AiAction ai => new AiAction(ai.Prompt),
        _ => null
    };

    private static string GetHeaderButtonDisplayName(HeaderButtonConfig item)
    {
        if (item.Kind == HeaderButtonKind.BuiltIn)
        {
            return HeaderButtonConfig.GetDisplayName(item.Id);
        }

        return string.IsNullOrWhiteSpace(item.Tooltip) ? "커스텀 단축키" : item.Tooltip;
    }

    public string DescribeHeaderButton(HeaderButtonConfig item) => GetHeaderButtonDisplayName(item);

    public string DescribeHeaderButtonAction(HeaderButtonConfig item)
    {
        if (item.Kind == HeaderButtonKind.BuiltIn)
        {
            return HeaderButtonConfig.GetBuiltInTooltip(item.Id);
        }

        return item.CustomAction switch
        {
            SendKeyAction sendKey => sendKey.Vk,
            SendComboAction sendCombo => string.Join(" + ", sendCombo.Keys),
            ToggleStickyAction sticky => $"{sticky.Vk} 고정 토글",
            SwitchLayoutAction switchLayout => $"{switchLayout.Name} 레이아웃 전환",
            RunAppAction runApp => runApp.Path,
            BoilerplateAction => "텍스트 입력",
            ShellCommandAction => "셸 명령 실행",
            VolumeControlAction volume => $"볼륨 {volume.Direction}",
            ClipboardPasteAction => "클립보드 붙여넣기",
            ToggleFunctionLayerAction => "Fn 레이어 전환",
            AiAction => "AI 텍스트 처리",
            _ => "액션 미지정"
        };
    }

    private void RaiseHeaderButtonCollectionChanged()
    {
        var selectedId = SelectedHeaderButton?.Id;

        OnPropertyChanged(nameof(LeftHeaderButtons));
        OnPropertyChanged(nameof(RightHeaderButtons));
        OnPropertyChanged(nameof(HasLeftHeaderButtons));
        OnPropertyChanged(nameof(HasRightHeaderButtons));
        OnPropertyChanged(nameof(CustomHeaderButtonCount));
        OnPropertyChanged(nameof(CanAddMoreCustomHeaderButtons));
        OnPropertyChanged(nameof(HeaderButtonLimitSummary));

        SelectedHeaderButton = selectedId is null
            ? null
            : HeaderButtons.FirstOrDefault(button => button.Id == selectedId);
        RaiseHeaderButtonSelectionChanged();
    }

    private void RaiseHeaderButtonSelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedHeaderButton));
        OnPropertyChanged(nameof(SelectedHeaderButtonId));
        OnPropertyChanged(nameof(HasSelectedHeaderButton));
        OnPropertyChanged(nameof(CanMoveSelectedHeaderButtonUp));
        OnPropertyChanged(nameof(CanMoveSelectedHeaderButtonDown));
        OnPropertyChanged(nameof(SelectedHeaderButtonDetail));
    }

    private bool HasSameSideNeighbor(HeaderButtonConfig item, bool up)
    {
        var buttons = HeaderButtons.ToList();
        var index = buttons.FindIndex(button => ReferenceEquals(button, item));
        if (index < 0)
            return false;

        var side = HeaderButtonConfig.NormalizePosition(item.Position);
        var step = up ? -1 : 1;
        for (var next = index + step; next >= 0 && next < buttons.Count; next += step)
        {
            if (HeaderButtonConfig.NormalizePosition(buttons[next].Position) == side)
                return true;
        }

        return false;
    }

    private string BuildHeaderButtonDetail(HeaderButtonConfig item)
    {
        var side = HeaderButtonConfig.NormalizePosition(item.Position);
        var sideName = side == "Left" ? "좌측" : "우측";
        var sameSide = HeaderButtons
            .Where(button => HeaderButtonConfig.NormalizePosition(button.Position) == side)
            .ToList();
        var ordinal = sameSide.FindIndex(button => ReferenceEquals(button, item)) + 1;
        var kind = item.Kind == HeaderButtonKind.BuiltIn ? "내장" : "커스텀";
        var visibility = item.Visible ? "표시 중" : "숨김";
        var action = item.Kind == HeaderButtonKind.Custom
            ? $" · 실행: {DescribeHeaderButtonAction(item)}"
            : $" · {item.EffectiveTooltip}";

        return $"{item.DisplayName} · {kind} · {sideName} {ordinal}번째 · {visibility}{action}";
    }

    private bool TryValidateHeaderButtonLayout()
    {
        var (valid, sideName) = HeaderButtonConfig.TryValidateLayout(HeaderButtons);
        if (!valid && sideName is not null)
        {
            ShowHeaderButtonSideLimitMessage(sideName, HeaderButtonConfig.GetMaxVisibleButtons(sideName));
            RestoreHeaderButtonsFromConfig();
            return false;
        }

        return true;
    }

    private void RestoreHeaderButtonsFromConfig()
    {
        HeaderButtons = new ObservableCollection<HeaderButtonConfig>(
            _configService.Current.HeaderButtons.Select(CloneHeaderButtonConfig));

        RaiseHeaderButtonCollectionChanged();
    }

    protected virtual void ShowHeaderButtonSideLimitMessage(string sideName, int maxCount)
    {
        WpfMsgBox.Show(
            $"상단바 {sideName}에는 최대 {maxCount}개까지만 표시할 수 있습니다.\n초과 항목은 위치를 바꾸거나 표시를 꺼 주세요.",
            "상단바 표시 한도",
            WpfMsgBoxButton.OK,
            WpfMsgBoxImage.Information);
    }

    private bool EnsureCanAddCustomHeaderButton()
    {
        if (CanAddMoreCustomHeaderButtons)
            return true;

        WpfMsgBox.Show(
            $"커스텀 상단바 단축키는 최대 {HeaderButtonConfig.MaxCustomButtonCount}개까지 만들 수 있습니다.",
            "상단바 단축키 한도",
            WpfMsgBoxButton.OK,
            WpfMsgBoxImage.Information);
        return false;
    }

    [RelayCommand]
    private void MoveHeaderButtonUp(HeaderButtonConfig? item)
    {
        if (item is null) return;

        var moved = HeaderButtonConfig.MoveWithinSide(HeaderButtons.ToList(), item.Id, up: true);
        if (moved.Select(button => button.Id).SequenceEqual(HeaderButtons.Select(button => button.Id)))
            return;

        HeaderButtons = new ObservableCollection<HeaderButtonConfig>(moved);
        RaiseHeaderButtonCollectionChanged();
        SaveHeaderButtons();
    }

    [RelayCommand]
    private void MoveHeaderButtonDown(HeaderButtonConfig? item)
    {
        if (item is null) return;

        var moved = HeaderButtonConfig.MoveWithinSide(HeaderButtons.ToList(), item.Id, up: false);
        if (moved.Select(button => button.Id).SequenceEqual(HeaderButtons.Select(button => button.Id)))
            return;

        HeaderButtons = new ObservableCollection<HeaderButtonConfig>(moved);
        RaiseHeaderButtonCollectionChanged();
        SaveHeaderButtons();
    }
    [RelayCommand]
    private void ToggleHeaderButtonPosition(HeaderButtonConfig item)
    {
        if (item is null) return;

        var moved = HeaderButtonConfig.MoveToOtherSideEnd(HeaderButtons.ToList(), item.Id);
        HeaderButtons = new ObservableCollection<HeaderButtonConfig>(moved);
        RaiseHeaderButtonCollectionChanged();

        SaveHeaderButtons();
    }

    [RelayCommand]
    private void SelectHeaderButton(HeaderButtonConfig? item)
    {
        SelectedHeaderButton = SelectedHeaderButton is not null
            && item is not null
            && SelectedHeaderButton.Id == item.Id
            ? null
            : item;
    }

    [RelayCommand]
    private void ToggleSelectedHeaderButtonVisibility()
    {
        if (SelectedHeaderButton is not { } item)
            return;

        item.Visible = !item.Visible;
        HeaderButtons = new ObservableCollection<HeaderButtonConfig>(HeaderButtons);
        RaiseHeaderButtonCollectionChanged();
        SaveHeaderButtons();
    }

    [RelayCommand]
    private void SaveHeaderButtons()
    {
        if (_isLoading) return;
        if (!TryValidateHeaderButtonLayout()) return;
        _configService.Update(c => c.HeaderButtons = HeaderButtons.Select(CloneHeaderButtonConfig).ToList(), "HeaderButtons");
    }

    [RelayCommand]
    private void AddCustomHeaderButton()
    {
        if (!EnsureCanAddCustomHeaderButton())
            return;

        LaunchTools("header-shortcut", "--header-button-mode create");
    }

    [RelayCommand]
    private void EditCustomHeaderButton(HeaderButtonConfig? item)
    {
        if (item is null || item.Kind != HeaderButtonKind.Custom)
            return;

        var hasWhitespace = false;
        foreach (var c in item.Id)
        {
            if (char.IsWhiteSpace(c))
            {
                hasWhitespace = true;
                break;
            }
        }
        if (hasWhitespace)
        {
            return;
        }

        LaunchTools("header-shortcut", $"--header-button-id {item.Id}");
    }

    [RelayCommand]
    private void DuplicateCustomHeaderButton(HeaderButtonConfig? item)
    {
        if (item is null || item.Kind != HeaderButtonKind.Custom)
            return;

        if (!EnsureCanAddCustomHeaderButton())
            return;

        var copy = CloneHeaderButtonConfig(item);
        copy.Id = HeaderButtonConfig.CreateCustomDefault().Id;
        copy.Tooltip = string.IsNullOrWhiteSpace(copy.Tooltip) ? "커스텀 단축키 복사본" : $"{copy.Tooltip} 복사본";
        copy.AccessibleName = string.IsNullOrWhiteSpace(copy.AccessibleName) ? copy.Tooltip : $"{copy.AccessibleName} 복사본";

        var index = HeaderButtons.IndexOf(item);
        if (index < 0)
            HeaderButtons.Add(copy);
        else
            HeaderButtons.Insert(index + 1, copy);

        RaiseHeaderButtonCollectionChanged();
        SaveHeaderButtons();
    }

    [RelayCommand]
    private void RemoveCustomHeaderButton(HeaderButtonConfig? item)
    {
        if (item is null || item.Kind != HeaderButtonKind.Custom)
            return;

        var result = WpfMsgBox.Show(
            $"상단바 단축키 \"{item.DisplayName}\"을(를) 삭제하시겠습니까?",
            "상단바 단축키 삭제",
            WpfMsgBoxButton.YesNo,
            WpfMsgBoxImage.Warning);
        if (result != WpfMsgBoxResult.Yes) return;

        HeaderButtons.Remove(item);
        RaiseHeaderButtonCollectionChanged();
        SaveHeaderButtons();
    }


    [RelayCommand]
    private void OpenSettings()
    {
        if (_settingsWindow is { } win)
        {
            ReactivateAuxiliaryWindow(win);
            return;
        }

        _settingsWindow = new AltKey.Views.SettingsWindow(this);
        AuxiliaryWindowPlacement.CenterOnScreen(_settingsWindow);
        ShowAuxiliaryWindow(_settingsWindow);
    }

    internal void OnSettingsWindowClosed() => _settingsWindow = null;

    private static void ShowAuxiliaryWindow(Window window)
    {
        window.Show();

        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
        window.Focus();
    }

    private static void ReactivateAuxiliaryWindow(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    [RelayCommand]
    private void OpenSwitchScanSettings()
    {
        if (_switchScanSettingsWindow is { } existing)
        {
            ReactivateAuxiliaryWindow(existing);
            return;
        }

        _switchScanSettingsWindow = new AltKey.Views.SwitchScanSettingsWindow(this);
        AuxiliaryWindowPlacement.CenterNear(
            _switchScanSettingsWindow,
            _settingsWindow ?? WpfApp.Current.MainWindow);
        _switchScanSettingsWindow.Closed += (_, _) => _switchScanSettingsWindow = null;
        ShowAuxiliaryWindow(_switchScanSettingsWindow);
    }

    [RelayCommand]
    private void OpenFocusA11ySettings()
    {
        if (_focusA11ySettingsWindow is { } existing)
        {
            ReactivateAuxiliaryWindow(existing);
            return;
        }

        _focusA11ySettingsWindow = new AltKey.Views.FocusA11ySettingsWindow(this);
        AuxiliaryWindowPlacement.CenterNear(
            _focusA11ySettingsWindow,
            _settingsWindow ?? WpfApp.Current.MainWindow);
        _focusA11ySettingsWindow.Closed += (_, _) => _focusA11ySettingsWindow = null;
        ShowAuxiliaryWindow(_focusA11ySettingsWindow);
    }


    [RelayCommand]
    private void OpenLayoutEditor()
    {
        LaunchTools("layout");
    }


    [RelayCommand]
    private void OpenUserDictionaryEditor()
    {
        LaunchTools("dictionary");
    }

    [RelayCommand]
    private void OpenProfileMappingEditor()
    {
        LaunchTools("profile");
    }

    [RelayCommand]
    private void OpenAiPromptEditor()
    {
        LaunchTools("ai-prompt");
    }

    private static void LaunchTools(string? toolName, string? extraArguments = null)
    {
        var ipcMessage = string.IsNullOrWhiteSpace(toolName)
            ? "open hub"
            : string.IsNullOrWhiteSpace(extraArguments)
                ? $"open {toolName}"
                : $"open {toolName} {extraArguments.Trim()}";
        if (ToolsIpc.TrySend(ipcMessage))
        {
            return;
        }

        var toolsExePath = PathResolver.ToolsExePath;
        if (!File.Exists(toolsExePath))
        {
            WpfMsgBox.Show(
                "편집 도구 앱(AltKey.Tools.exe)을 찾을 수 없습니다.\n" +
                "앱을 최신 버전으로 업데이트하거나 AltKey.Tools 파일이 같은 폴더에 있는지 확인해 주세요.",
                "편집 도구를 열 수 없음",
                WpfMsgBoxButton.OK,
                WpfMsgBoxImage.Warning);
            return;
        }

        try
        {
            var toolArgument = string.IsNullOrWhiteSpace(toolName) ? "" : $"--tool {toolName}";
            var extraArgument = string.IsNullOrWhiteSpace(extraArguments) ? "" : extraArguments.Trim();
            var dataDirArgument = $"--data-dir \"{PathResolver.DataDir}\"";
            var mainPidArgument = $"--main-pid {Environment.ProcessId}";
            var argumentParts = new[] { toolArgument, extraArgument, dataDirArgument, mainPidArgument }
                .Where(part => !string.IsNullOrWhiteSpace(part));
            var arguments = string.Join(" ", argumentParts);
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = toolsExePath,
                Arguments = arguments,
                UseShellExecute = true
            });

            if (process is not null)
            {
                _ = Task.Run(() =>
                {
                    if (!process.WaitForExit(1200))
                    {
                        return;
                    }

                    WpfApp.Current.Dispatcher.BeginInvoke(() =>
                    {
                        WpfMsgBox.Show(
                            $"편집 도구 앱이 시작 직후 종료되었습니다.\n\n경로: {toolsExePath}\n도구 앱에서 표시된 오류 대화상자를 확인해 주세요.",
                            "편집 도구 시작 실패",
                            WpfMsgBoxButton.OK,
                            WpfMsgBoxImage.Error);
                    });
                });
            }
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show(
                $"편집 도구 앱을 실행하지 못했습니다: {ex.Message}",
                "실행 오류",
                WpfMsgBoxButton.OK,
                WpfMsgBoxImage.Error);
        }
    }


    [RelayCommand]
    private void OpenUserSettingsFolder()
    {
        try
        {
            Directory.CreateDirectory(PathResolver.DataDir);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{PathResolver.DataDir}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"폴더를 열 수 없습니다: {ex.Message}", "오류", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }


    [RelayCommand]
    private void BackupUserSettings()
    {
        var dialog = new WpfDialog.SaveFileDialog
        {
            Title = "사용자 설정 백업",
            Filter = "ZIP 압축 파일 (*.zip)|*.zip",
            FileName = $"AltKey-backup-{DateTime.Now:yyyyMMdd-HHmm}.zip",
            DefaultExt = ".zip",
            AddExtension = true,
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var path = _backupService.CreateBackup(dialog.FileName);
            WpfMsgBox.Show(
                $"백업이 완료되었습니다:\n{path}",
                "사용자 설정 백업",
                WpfMsgBoxButton.OK,
                WpfMsgBoxImage.Information);
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"백업에 실패했습니다: {ex.Message}", "오류", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }

    [RelayCommand]
    private void RestoreUserSettings()
    {
        var dialog = new WpfDialog.OpenFileDialog
        {
            Title = "사용자 설정 복원",
            Filter = "ZIP 압축 파일 (*.zip)|*.zip",
            DefaultExt = ".zip",
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            SettingsBackupService.ValidateBackup(dialog.FileName);
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show(
                $"복원할 수 없는 파일입니다:\n{ex.Message}",
                "사용자 설정 복원",
                WpfMsgBoxButton.OK,
                WpfMsgBoxImage.Warning);
            return;
        }

        var result = WpfMsgBox.Show(
            "선택한 백업 파일로 사용자 설정을 복원합니다.\n\n" +
            "아래 항목이 백업 시점의 상태로 덮어써집니다:\n" +
            "• 모든 앱 설정 (config.json)\n" +
            "• 레이아웃 전체 (백업에 없는 커스텀 레이아웃은 삭제됨)\n" +
            "• 사용자 단어·바이그램 학습 데이터\n" +
            "• 빠른 메모·클립보드 히스토리\n\n" +
            "복원 후 앱이 재시작됩니다.\n계속하시겠습니까?",
            "사용자 설정 복원",
            WpfMsgBoxButton.YesNo,
            WpfMsgBoxImage.Warning);
        if (result != WpfMsgBoxResult.Yes) return;

        try
        {
            _backupService.RestoreFromZip(dialog.FileName);
            ApplyRestoredStateToMemory();
            RestartAppAfterSettingsChange();
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"복원에 실패했습니다: {ex.Message}", "오류", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ResetUserSettings()
    {
        var result = WpfMsgBox.Show(
            "사용자 설정을 처음 설치한 상태로 초기화합니다.\n\n" +
            "아래 항목이 삭제됩니다:\n" +
            "• 모든 앱 설정 (기본값으로 재설정됨)\n" +
            "• 커스텀 레이아웃 (내장 Basic/Basic Plus는 자동 복원됨)\n" +
            "• 사용자 단어·바이그램 학습 데이터\n" +
            "• 빠른 메모·클립보드 히스토리\n\n" +
            "로컬 AI 엔진·모델은 유지됩니다.\n" +
            "삭제 전에 '사용자 설정 백업'을 먼저 하는 것을 권장합니다.\n\n" +
            "계속하시겠습니까?",
            "사용자 설정 초기화",
            WpfMsgBoxButton.YesNo,
            WpfMsgBoxImage.Warning);
        if (result != WpfMsgBoxResult.Yes) return;

        try
        {
            _backupService.ResetUserSettings();
            ApplyResetStateToMemory();
            RestartAppAfterSettingsChange();
        }
        catch (Exception ex)
        {
            WpfMsgBox.Show($"초기화에 실패했습니다: {ex.Message}", "오류", WpfMsgBoxButton.OK, WpfMsgBoxImage.Error);
        }
    }

    private void ApplyRestoredStateToMemory()
    {
        _configService.ReloadFromDiskAndNotify(null);
        _koreanDictionary.ReloadUserWords();
        _englishDictionary.ReloadUserWords();
        _koreanDictionary.ReloadBigrams();
        _englishDictionary.ReloadBigrams();
        _clipboardService.ReloadFromDisk();
        _scratchPadService.ReanchorFromDisk();
        _layoutService.InvalidateCache();
        _layoutService.NotifyExternalLayoutsChanged();
    }

    private void ApplyResetStateToMemory()
    {
        _configService.ResetToDefaults();
        _koreanDictionary.ClearUserWords();
        _englishDictionary.ClearUserWords();
        _koreanDictionary.ClearBigrams();
        _englishDictionary.ClearBigrams();
        _clipboardService.ClearAll();
        _scratchPadService.AbandonPending();
        _layoutService.InvalidateCache();
        _layoutService.NotifyExternalLayoutsChanged();
    }

    private void RestartAppAfterSettingsChange()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath)) return;

        try
        {
            if (WpfApp.Current.MainWindow is MainWindow mw)
                mw.ResetPending = true;
            Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                UseShellExecute = true,
            });
            ShutdownCurrentApp();
        }
        catch (Win32Exception) { }
    }


    [RelayCommand]
    private void ResetWindowLayout()
    {
        _configService.Update(c =>
        {
            c.Window = new WindowConfig();
            c.AutoCompleteEnabled = false;
        });

        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath)) return;

        try
        {
            if (WpfApp.Current.MainWindow is MainWindow mw)
                mw.ResetPending = true;

            Process.Start(new ProcessStartInfo
            {
                FileName = executablePath,
                UseShellExecute = true,
            });
            ShutdownCurrentApp();
        }
        catch (Win32Exception) { }
    }

    [RelayCommand]
    private void RestartAsAdmin()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath)) return;

        var psi = new ProcessStartInfo
        {
            FileName = executablePath,
            Verb = "runas",
            UseShellExecute = true,
        };

        try
        {
            Process.Start(psi);
            ShutdownCurrentApp();
        }
        catch (Win32Exception)
        {
        }
    }

    [RelayCommand]
    private void RestartAsUser()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath)) return;

        var psi = new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"\"{executablePath}\"",
            UseShellExecute = true
        };

        try
        {
            Process.Start(psi);
            ShutdownCurrentApp();
        }
        catch (Win32Exception)
        {
        }
    }

    private static void ShutdownCurrentApp()
    {
        WpfApp.Current.Dispatcher.Invoke(() =>
        {
            if (WpfApp.Current.MainWindow is MainWindow mw)
                mw.IsShuttingDown = true;
            WpfApp.Current.Shutdown();
        });
    }


    [RelayCommand]
    private async Task CheckForUpdate()
    {
        IsCheckingUpdate = true;
        UpdateStatusMessage = "업데이트 확인 중...";
        HasUpdateAvailable = false;

        try
        {
            if (PathResolver.IsMsix)
            {
                UpdateStatusMessage = "스토어 버전은 자동으로 업데이트됩니다.";
                ShowUpdateMessage("스토어 버전은 Microsoft Store에서 자동으로 업데이트됩니다.");
                return;
            }

            var (hasUpdate, version, url, installerUrl) = await _updateService.CheckAsync();

            if (string.IsNullOrEmpty(version))
            {
                UpdateStatusMessage = "업데이트 확인 실패 (네트워크 오류)";
                ShowUpdateMessage("업데이트를 확인할 수 없습니다.\n네트워크 연결을 확인해 주세요.");
                return;
            }

            LatestVersion = version;
            UpdateReleaseUrl = url;
            UpdateInstallerUrl = installerUrl;

            if (hasUpdate)
            {
                HasUpdateAvailable = true;
                UpdateStatusMessage = $"새 버전 {version}이 있습니다!";
            }
            else
            {
                HasUpdateAvailable = false;
                UpdateStatusMessage = "최신 버전입니다.";
                ShowUpdateMessage($"현재 최신 버전을 사용 중입니다.\n현재 버전: {CurrentVersion}");
            }
        }
        catch (Exception ex)
        {
            UpdateStatusMessage = "업데이트 확인 오류";
            ShowUpdateMessage($"업데이트 확인 중 오류:\n{ex.Message}");
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    [RelayCommand]
    private async Task DownloadAndInstallFromSettings()
    {
        if (string.IsNullOrEmpty(UpdateInstallerUrl))
        {
            ShowUpdateMessage("인스톨러 URL을 찾을 수 없습니다.\nGitHub 페이지에서 수동으로 다운로드해주세요.");
            OpenReleasePage();
            return;
        }

        if (PathResolver.IsPortable)
        {
            ShowUpdateMessage("포터블 버전에서는 자동 업데이트를 지원하지 않습니다.\nGitHub 페이지에서 최신 버전을 다운로드해주세요.");
            OpenReleasePage();
            return;
        }

        try
        {
            _downloadCts = new CancellationTokenSource();

            IsDownloading = true;
            DownloadProgress = 0;
            UpdateStatusMessage = $"{LatestVersion} 다운로드 중...";

            var tempDir = Path.GetTempPath();
            var installerFileName = $"AltKey-Setup-{LatestVersion}.exe";
            var installerPath = Path.Combine(tempDir, installerFileName);

            var progress = new Progress<double>(p => DownloadProgress = p);

            await _downloadService.DownloadAsync(
                UpdateInstallerUrl,
                installerPath,
                progress,
                _downloadCts.Token);

            IsDownloading = false;
            UpdateStatusMessage = "설치 준비 중...";

            var result = WpfMsgBox.Show(
                $"AltKey {LatestVersion} 설치를 시작합니다.\n\n앱이 자동으로 종료되고, 설치 후 재시작됩니다.\n\n계속하시겠습니까?",
                "설치 확인",
                WpfMsgBoxButton.YesNo,
                WpfMsgBoxImage.Question);

            if (result != WpfMsgBoxResult.Yes)
            {
                UpdateStatusMessage = "설치가 취소되었습니다.";
                try { File.Delete(installerPath); } catch { }
                return;
            }

            IsInstalling = true;

            _installerService.StartInstaller(
                installerPath,
                autoRestart: true,
                requestElevation: false);

            if (WpfApp.Current.MainWindow is MainWindow mw)
                mw.IsShuttingDown = true;

            WpfApp.Current.Dispatcher.Invoke(() => WpfApp.Current.Shutdown());
        }
        catch (OperationCanceledException)
        {
            UpdateStatusMessage = "다운로드 취소됨";
        }
        catch (Exception ex)
        {
            IsDownloading = false;
            IsInstalling = false;
            UpdateStatusMessage = "업데이트 실패";

            ShowUpdateMessage($"업데이트 중 오류:\n{ex.Message}\n\nGitHub에서 수동으로 다운로드해주세요.");
            OpenReleasePage();
        }
        finally
        {
            _downloadCts?.Dispose();
            _downloadCts = null;
            IsDownloading = false;
        }
    }

    [RelayCommand]
    private void OpenReleasePage()
    {
        if (!string.IsNullOrEmpty(UpdateReleaseUrl))
            Process.Start(new ProcessStartInfo(UpdateReleaseUrl) { UseShellExecute = true });
    }

    [RelayCommand]
    private void CancelDownload()
    {
        _downloadCts?.Cancel();
        IsDownloading = false;
    }

    private static void ShowUpdateMessage(string message)
    {
        WpfMsgBox.Show(message, "업데이트", WpfMsgBoxButton.OK, WpfMsgBoxImage.Information);
    }
}

public partial class ProfileEntry : ObservableObject
{
    [ObservableProperty] private string processName = "";
    [ObservableProperty] private string layoutName = "";

    public ProfileEntry(string processName, string layoutName)
    {
        ProcessName = processName;
        LayoutName = layoutName;
    }
}
