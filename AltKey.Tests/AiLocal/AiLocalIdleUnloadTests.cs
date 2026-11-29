using System.IO;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests.AiLocal;

public class AiLocalIdleUnloadTests
{
    [Fact]
    public void SettingsViewModel_saves_idle_unload_minutes_to_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();

            var viewModel = CreateSettingsViewModel(configService);
            viewModel.AiLocalIdleUnloadMinutes = 15;

            Assert.Equal(15, configService.Current.AiLocalIdleUnloadMinutes);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_loads_idle_unload_minutes_from_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.AiLocalIdleUnloadMinutes = 25);

            var viewModel = CreateSettingsViewModel(configService);

            Assert.Equal(25, viewModel.AiLocalIdleUnloadMinutes);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_keeps_zero_idle_unload_minutes_on_load()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.AiLocalIdleUnloadMinutes = 0);

            var viewModel = CreateSettingsViewModel(configService);

            Assert.Equal(0, viewModel.AiLocalIdleUnloadMinutes);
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
