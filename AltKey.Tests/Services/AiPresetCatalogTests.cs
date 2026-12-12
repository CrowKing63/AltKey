using AltKey.Models;

namespace AltKey.Tests.Services;

public class AiPresetCatalogTests
{
    [Theory]
    [InlineData("translate")]
    [InlineData("proofread")]
    [InlineData("expand")]
    [InlineData("tone_casual")]
    [InlineData("tone_professional")]
    [InlineData("tone_formal")]
    public void ResolvePrompt_built_in_ids_return_catalog_prompts(string id)
    {
        var config = new AppConfig { AiPresetId = id };

        var result = AiPresetCatalog.ResolvePrompt(config, "");

        var builtIn = AiPresetCatalog.BuiltIns.First(p => p.Id == id);
        Assert.Equal(builtIn.Prompt, result);
    }

    [Fact]
    public void ResolvePrompt_preset_use_disabled_returns_default_prompt()
    {
        var config = new AppConfig { AiPresetId = "translate", AiPresetUseEnabled = false, AiDefaultPrompt = "내 커스텀 프롬프트" };

        var result = AiPresetCatalog.ResolvePrompt(config, "");

        Assert.Equal("내 커스텀 프롬프트", result);
    }

    [Fact]
    public void ResolvePrompt_explicit_prompt_wins_over_preset()
    {
        var config = new AppConfig { AiPresetId = "translate" };

        var result = AiPresetCatalog.ResolvePrompt(config, "명시적 프롬프트");

        Assert.Equal("명시적 프롬프트", result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolvePrompt_blank_explicit_prompt_falls_through_to_preset(string explicitPrompt)
    {
        var config = new AppConfig { AiPresetId = "expand" };

        var result = AiPresetCatalog.ResolvePrompt(config, explicitPrompt);

        var builtIn = AiPresetCatalog.BuiltIns.First(p => p.Id == "expand");
        Assert.Equal(builtIn.Prompt, result);
    }

    [Theory]
    [InlineData("unknown_preset")]
    [InlineData("")]
    public void ResolvePrompt_unknown_or_empty_id_falls_back_to_default_prompt(string id)
    {
        var config = new AppConfig { AiPresetId = id, AiDefaultPrompt = "기본 프롬프트" };

        var result = AiPresetCatalog.ResolvePrompt(config, "");

        Assert.Equal("기본 프롬프트", result);
    }

    [Fact]
    public void BuiltIns_ids_and_labels_are_unique()
    {
        Assert.Equal(AiPresetCatalog.BuiltIns.Length, AiPresetCatalog.BuiltIns.Select(p => p.Id).Distinct().Count());
        Assert.Equal(AiPresetCatalog.BuiltIns.Length, AiPresetCatalog.BuiltIns.Select(p => p.Label).Distinct().Count());
        Assert.All(AiPresetCatalog.BuiltIns, p => Assert.False(string.IsNullOrWhiteSpace(p.Prompt)));
    }

    [Fact]
    public void AppConfig_defaults_to_translate_preset_with_new_prompt()
    {
        var config = new AppConfig();

        Assert.Equal("translate", config.AiPresetId);
        Assert.True(config.AiPresetUseEnabled);
        Assert.Equal(AiPresetCatalog.TranslatePrompt, config.AiDefaultPrompt);
    }
}