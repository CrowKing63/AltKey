using AltKey.Services;
using System.IO;

namespace AltKey.Tests.Services;

public class AiPresetMigrationTests
{
    [Fact]
    public void Load_legacy_config_with_legacy_translate_prompt_maps_to_translate()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_default_prompt": "너는 전문 번역가야. 문맥을 파악해서 영어 정서에 맞게 자연스럽게 의역해 줘."
                }
                """);

            var service = new ConfigService();

            Assert.Equal("translate", service.Current.AiPresetId);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Load_legacy_config_with_custom_prompt_disables_preset_use_and_saves()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_default_prompt": "비즈니스 이메일 답장을 정중하게 다듬어 줘."
                }
                """);

            var service = new ConfigService();

            Assert.False(service.Current.AiPresetUseEnabled);
            Assert.Equal("비즈니스 이메일 답장을 정중하게 다듬어 줘.", service.Current.AiDefaultPrompt);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Load_intermediate_custom_preset_id_normalized_to_disabled()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_default_prompt": "비즈니스 이메일 답장을 정중하게 다듬어 줘.",
                  "ai_preset_id": "custom"
                }
                """);

            var service = new ConfigService();

            Assert.Equal("translate", service.Current.AiPresetId);
            Assert.False(service.Current.AiPresetUseEnabled);
            Assert.Equal("비즈니스 이메일 답장을 정중하게 다듬어 줘.", service.Current.AiDefaultPrompt);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Load_new_config_with_use_key_untouched()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_preset_use_enabled": false,
                  "ai_preset_id": "expand",
                  "ai_default_prompt": "아무 문구"
                }
                """);

            var service = new ConfigService();

            Assert.Equal("expand", service.Current.AiPresetId);
            Assert.False(service.Current.AiPresetUseEnabled);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Load_legacy_config_with_empty_prompt_maps_to_translate()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_default_prompt": ""
                }
                """);

            var service = new ConfigService();

            Assert.Equal("translate", service.Current.AiPresetId);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Load_explicit_ai_preset_id_is_untouched()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_preset_id": "expand",
                  "ai_default_prompt": "아무 문구"
                }
                """);

            var service = new ConfigService();

            Assert.Equal("expand", service.Current.AiPresetId);
            Assert.True(service.Current.AiPresetUseEnabled);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Load_empty_config_maps_to_translate()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(PathResolver.ConfigPath, "{}");

            var service = new ConfigService();

            Assert.Equal("translate", service.Current.AiPresetId);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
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