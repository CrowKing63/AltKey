using System.IO;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests.Services;

public class SoundSettingsTests
{
    [Fact]
    public void ConfigService_uses_default_sound_volume_when_field_is_missing()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "SoundEnabled": true
                }
                """);

            var configService = new ConfigService();

            Assert.Equal(100, configService.Current.SoundVolumePercent);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_loads_sound_volume_from_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.SoundVolumePercent = 40);

            var viewModel = CreateSettingsViewModel(configService);

            Assert.Equal(40, viewModel.SoundVolume);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_saves_sound_volume_to_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();

            var viewModel = CreateSettingsViewModel(configService);
            viewModel.SoundVolume = 60;

            Assert.Equal(60, configService.Current.SoundVolumePercent);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void ConfigService_uses_default_sound_preset_when_field_is_missing()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "SoundEnabled": true
                }
                """);

            var configService = new ConfigService();

            Assert.Equal(1, configService.Current.SoundPreset);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_loads_sound_preset_from_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.SoundPreset = 1);

            var viewModel = CreateSettingsViewModel(configService);

            Assert.True(viewModel.SoundIsOne);
            Assert.False(viewModel.SoundIsThree);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_saves_sound_preset_to_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();

            var viewModel = CreateSettingsViewModel(configService);
            viewModel.SoundPreset = 2;

            Assert.Equal(2, configService.Current.SoundPreset);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SettingsViewModel_treats_legacy_custom_file_as_custom_state()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var customWav = Path.Combine(tempDir, "my.wav");
            File.WriteAllText(customWav, "RIFF");
            configService.Update(config => config.SoundFilePath = customWav);

            var viewModel = CreateSettingsViewModel(configService);

            Assert.Equal(0, viewModel.SoundPreset);
            Assert.False(viewModel.SoundIsOne);
            Assert.False(viewModel.SoundIsTwo);
            Assert.False(viewModel.SoundIsThree);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SoundService_resolves_preset_paths_with_fallback()
    {
        var baseDir = AppContext.BaseDirectory;
        var soundsDir = Path.Combine(baseDir, "Assets", "Sounds");

        foreach (var preset in new[] { 1, 2, 3, 4, 5, 6, 7 })
        {
            var path = SoundService.ResolvePath(preset, null);
            Assert.NotNull(path);
            Assert.True(File.Exists(path!));
            Assert.EndsWith($"Assets/Sounds/{preset}.wav".Replace('/', Path.DirectorySeparatorChar), path!);
        }

        var customWav = Path.Combine(soundsDir, "1.wav");
        Assert.Equal(customWav, SoundService.ResolvePath(2, customWav));

        Assert.Null(SoundService.ResolvePath(0, null));
        Assert.Null(SoundService.ResolvePath(99, null));
    }

    [Fact]
    public void SettingsViewModel_loads_preset_four_to_seven_from_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.SoundPreset = 7);

            var viewModel = CreateSettingsViewModel(configService);

            Assert.True(viewModel.SoundIsSeven);
            Assert.False(viewModel.SoundIsSix);
            Assert.False(viewModel.SoundIsOne);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void ConfigService_migrates_legacy_sound_preset_numbers_once()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            File.WriteAllText(PathResolver.ConfigPath, """{"sound_preset": 8, "sound_volume_percent": 80}""");

            var configService = new ConfigService();

            Assert.Equal(6, configService.Current.SoundPreset);
            Assert.True(configService.Current.SoundPresetMigratedV2);
            Assert.Equal(80, configService.Current.SoundVolumePercent);

            var reloaded = new ConfigService();
            Assert.Equal(6, reloaded.Current.SoundPreset);
            Assert.True(reloaded.Current.SoundPresetMigratedV2);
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
