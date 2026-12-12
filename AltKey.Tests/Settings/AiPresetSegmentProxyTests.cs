using System.IO;
using AltKey.Models;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests.Settings;

public class AiPresetSegmentProxyTests
{
    [Fact]
    public void AiPreset_proxy_set_writes_id_and_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.AiPresetIsToneFormal = true;

            Assert.Equal("tone_formal", viewModel.AiPresetId);
            Assert.Equal("tone_formal", configService.Current.AiPresetId);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void AiPresetId_set_reflects_in_all_proxies()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.AiPresetId = "expand";

            Assert.False(viewModel.AiPresetIsTranslate);
            Assert.False(viewModel.AiPresetIsProofread);
            Assert.True(viewModel.AiPresetIsExpand);
            Assert.False(viewModel.AiPresetIsToneCasual);
            Assert.False(viewModel.AiPresetIsToneProfessional);
            Assert.False(viewModel.AiPresetIsToneFormal);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void AiPresetUseEnabled_setter_writes_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            viewModel.AiPresetUseEnabled = false;

            Assert.False(configService.Current.AiPresetUseEnabled);

            viewModel.AiPresetUseEnabled = true;

            Assert.True(configService.Current.AiPresetUseEnabled);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Config_load_reflects_preset_id_in_proxy()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_preset_id": "proofread",
                  "ai_preset_use_enabled": false
                }
                """);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            Assert.Equal("proofread", viewModel.AiPresetId);
            Assert.True(viewModel.AiPresetIsProofread);
            Assert.False(viewModel.AiPresetIsTranslate);
            Assert.False(viewModel.AiPresetUseEnabled);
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