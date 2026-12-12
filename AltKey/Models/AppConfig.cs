using System.Text.Json.Serialization;

namespace AltKey.Models;

public class WindowConfig
{
    public double Left   { get; set; } = -1;
    
    public double Top    { get; set; } = -1;

    public int Scale { get; set; } = 100;
}

public class AppConfig
{
    public string Version           { get; set; } = "1.0.0";
    
    public string DefaultLayout     { get; set; } = "Basic";
    
    public bool   AlwaysOnTop       { get; set; } = true;
    
    public bool   ActiveOpacityEnabled { get; set; } = false;

    public double OpacityActive        { get; set; } = 1.0;

    public bool   IdleOpacityEnabled   { get; set; } = false;
    
    public double OpacityIdle          { get; set; } = 1.0;
    
    public int    FadeDelayMs       { get; set; } = 5000;
    
    public bool   DwellEnabled      { get; set; } = false;
    
    public int    DwellTimeMs       { get; set; } = 800;
    
    public bool   StickyKeysEnabled { get; set; } = true;
    
    public string Theme             { get; set; } = "system";

    public string Material          { get; set; } = "plastic";
    
    public bool   AutoProfileSwitch { get; set; } = false;
    
    public Dictionary<string, string> Profiles { get; set; } = [];
    
    public WindowConfig Window      { get; set; } = new();

    public bool RunOnStartup        { get; set; } = false;

    public bool SoundPresetMigratedV2 { get; set; } = false;

    public bool SoundEnabled        { get; set; } = true;
    
    public string? SoundFilePath    { get; set; } = null;

    public int SoundPreset          { get; set; } = 1;

    public int SoundVolumePercent   { get; set; } = 100;

    public bool AskBeforeHideToTray { get; set; } = true;

    public bool ClipboardPanelEnabled { get; set; } = false;

    public bool ClipboardCloseAfterPaste { get; set; } = true;

    public bool AutoCompleteEnabled   { get; set; } = false;

    public bool KeyRepeatEnabled      { get; set; } = false;
    
    public int  KeyRepeatDelayMs      { get; set; } = 300;
    
    public int  KeyRepeatIntervalMs   { get; set; } = 50;

    public int  KeyFontScalePercent   { get; set; } = 100;

    public bool KeyboardA11yNavigationEnabled { get; set; } = false;
    
    public KeyboardA11yNavigationScope KeyboardA11yNavigationScope { get; set; } = KeyboardA11yNavigationScope.KeysOnly;
    
    public string KeyboardA11yExitKey { get; set; } = "VK_ESCAPE";
    
    public bool KeyboardA11yAnnounceFocus { get; set; } = false;


    public string AiEndpoint { get; set; } = "";

    public string AiApiKeyEncrypted { get; set; } = "";

    public string AiModel { get; set; } = "";

    public string AiPresetId { get; set; } = "translate";

    public bool AiPresetUseEnabled { get; set; } = true;

    public string AiDefaultPrompt { get; set; } = AiPresetCatalog.TranslatePrompt;

    public int AiTimeoutSeconds { get; set; } = 30;

    public string AiBackend { get; set; } = "local";

    public int AiLocalIdleUnloadMinutes { get; set; } = 10;


    public List<HeaderButtonConfig> HeaderButtons { get; set; } = [];


    public bool TtsEnabled { get; set; } = false;

    public bool TtsOnHover { get; set; } = false;

    public int TtsRate { get; set; } = 0;

    public bool ReducedMotionEnabled { get; set; } = false;

    public bool SwitchScanEnabled { get; set; } = false;

    public int SwitchScanIntervalMs { get; set; } = 800;

    public bool SwitchScanTwoSwitch { get; set; } = false;

    public SwitchScanMode SwitchScanMode { get; set; } = SwitchScanMode.Linear;

    public int SwitchScanInitialDelayMs { get; set; } = 800;

    public int SwitchScanSelectPauseMs { get; set; } = 500;

    public int SwitchScanCyclesBeforePause { get; set; } = 0;

    public bool SwitchScanWrapEnabled { get; set; } = true;

    public string SwitchScanNextKey { get; set; } = "VK_TAB";

    public string SwitchScanSelectKey { get; set; } = "VK_RETURN";

    public string SwitchScanSecondarySelectKey { get; set; } = "VK_SPACE";

    public string SwitchScanPreviousKey { get; set; } = "";

    public string SwitchScanPauseKey { get; set; } = "";

    public bool SwitchScanIncludeSuggestions { get; set; } = true;

    public SwitchScanSuggestionPriority SwitchScanSuggestionPriority { get; set; } = SwitchScanSuggestionPriority.BeforeKeyboard;

    public SwitchScanAnnounceMode SwitchScanAnnounceMode { get; set; } = SwitchScanAnnounceMode.SelectionOnly;
}
