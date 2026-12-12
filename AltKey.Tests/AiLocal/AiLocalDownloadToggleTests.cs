using System.IO;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests.AiLocal;

public class AiLocalDownloadToggleTests
{
    [Fact]
    public void Toggle_command_enabled_when_not_ready()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var viewModel = CreateSettingsViewModel(new ConfigService());

            Assert.True(viewModel.ToggleLocalAiDownloadCommand.CanExecute(null));
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Toggle_command_stays_enabled_while_downloading_so_it_can_pause()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var viewModel = CreateSettingsViewModel(new ConfigService());

            viewModel.LocalAiDownloading = true;

            Assert.True(viewModel.ToggleLocalAiDownloadCommand.CanExecute(null));
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Toggle_command_disabled_when_already_ready()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var viewModel = CreateSettingsViewModel(new ConfigService());

            viewModel.LocalAiReady = true;

            Assert.False(viewModel.ToggleLocalAiDownloadCommand.CanExecute(null));
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Button_label_switches_to_pause_while_downloading()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var viewModel = CreateSettingsViewModel(new ConfigService());

            Assert.Equal("엔진 + 모델 다운로드", viewModel.LocalAiDownloadButtonLabel);

            viewModel.LocalAiDownloading = true;
            Assert.Equal("일시정지", viewModel.LocalAiDownloadButtonLabel);

            viewModel.LocalAiDownloading = false;
            Assert.Equal("엔진 + 모델 다운로드", viewModel.LocalAiDownloadButtonLabel);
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
            Directory.Delete(tempDir, recursive: true);
    }
}