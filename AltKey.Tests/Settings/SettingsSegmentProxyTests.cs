using System.IO;
using AltKey.Models;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests.Settings;

public class SettingsSegmentProxyTests
{
    [Fact]
    public void AnnounceMode_proxy_set_writes_enum_and_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.AnnounceModeIsEveryMove = true;

            Assert.Equal(SwitchScanAnnounceMode.EveryMove, viewModel.SwitchScanAnnounceMode);
            Assert.Equal(SwitchScanAnnounceMode.EveryMove, configService.Current.SwitchScanAnnounceMode);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void AnnounceMode_enum_set_reflects_in_proxies()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.SwitchScanAnnounceMode = SwitchScanAnnounceMode.Off;

            Assert.True(viewModel.AnnounceModeIsOff);
            Assert.False(viewModel.AnnounceModeIsSelectionOnly);
            Assert.False(viewModel.AnnounceModeIsEveryMove);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void NavigationScope_proxy_set_writes_enum_and_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.ScopeIsAllControls = true;

            Assert.Equal(KeyboardA11yNavigationScope.AllControls, viewModel.KeyboardA11yNavigationScope);
            Assert.Equal(KeyboardA11yNavigationScope.AllControls, configService.Current.KeyboardA11yNavigationScope);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void NavigationScope_enum_set_reflects_in_proxies()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.KeyboardA11yNavigationScope = KeyboardA11yNavigationScope.KeysAndSuggestions;

            Assert.False(viewModel.ScopeIsKeysOnly);
            Assert.True(viewModel.ScopeIsKeysAndSuggestions);
            Assert.False(viewModel.ScopeIsAllControls);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void ScanMode_proxy_set_writes_enum_and_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.ScanModeIsManual = true;

            Assert.Equal(SwitchScanMode.Manual, viewModel.SwitchScanMode);
            Assert.Equal(SwitchScanMode.Manual, configService.Current.SwitchScanMode);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void ScanMode_enum_set_reflects_in_proxies()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.SwitchScanMode = SwitchScanMode.RowColumn;

            Assert.False(viewModel.ScanModeIsLinear);
            Assert.True(viewModel.ScanModeIsRowColumn);
            Assert.False(viewModel.ScanModeIsManual);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SuggestionPriority_proxy_set_writes_enum_and_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.PriorityIsAfterKeyboard = true;

            Assert.Equal(SwitchScanSuggestionPriority.AfterKeyboard, viewModel.SwitchScanSuggestionPriority);
            Assert.Equal(SwitchScanSuggestionPriority.AfterKeyboard, configService.Current.SwitchScanSuggestionPriority);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SuggestionPriority_enum_set_reflects_in_proxies()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.SwitchScanSuggestionPriority = SwitchScanSuggestionPriority.BeforeKeyboard;

            Assert.True(viewModel.PriorityIsBeforeKeyboard);
            Assert.False(viewModel.PriorityIsAfterKeyboard);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    private static SettingsViewModel CreateSettingsViewModel(ConfigService configService)
    {
        var localBackend = new LocalGgufBackend(new SidecarProcessManager(), new ModelStore(), configService);
        return new SettingsViewModel(
            configService,
            new ThemeService(configService),
            new LayoutService(),
            new StartupService(),
            new SoundService(),
            new UpdateService(),
            new DownloadService(),
            new InstallerService(),
            new AiService(configService, localBackend),
            new ModelStore(),
            localBackend,
            new SettingsBackupService(),
            new ClipboardService(),
            new ScratchPadService(),
            new KoreanDictionary(lang => new WordFrequencyStore(lang), lang => new BigramFrequencyStore(lang)),
            new EnglishDictionary(lang => new WordFrequencyStore(lang), lang => new BigramFrequencyStore(lang)));
    }

    private static string CreateTempDataDir()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "AltKeyTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        return tempDir;
    }

    private static void ResetDataDir(string tempDir)
    {
        PathResolver.OverrideDataDir(null);

        if (Directory.Exists(tempDir))
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}