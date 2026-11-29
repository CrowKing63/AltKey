using AltKey.Models;
using Xunit;

namespace AltKey.Tests.HeaderButton;

public class HeaderButtonEnsureBuiltInsTests
{
    private static HeaderButtonConfig BuiltIn(string id) => new()
    {
        Id = id,
        Kind = HeaderButtonKind.BuiltIn
    };

    private static HeaderButtonConfig Custom(string id) => new()
    {
        Id = id,
        Kind = HeaderButtonKind.Custom,
        Position = "Right"
    };

    [Fact]
    public void missing_builtins_go_front_and_rest_fill_in_when_no_settings()
    {
        var buttons = new List<HeaderButtonConfig>
        {
            BuiltIn(HeaderButtonConfig.IdClipboard)
        };

        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        Assert.Equal(HeaderButtonConfig.CreateDefaults().Count, result.Count);
        Assert.Equal(
            [HeaderButtonConfig.IdScratchPad, HeaderButtonConfig.IdAi, HeaderButtonConfig.IdClipboard],
            [result[0].Id, result[1].Id, result[2].Id]);
        Assert.Equal(HeaderButtonConfig.IdSettings, result[^1].Id);
    }

    [Fact]
    public void builtins_after_settings_are_moved_to_front()
    {
        var buttons = new List<HeaderButtonConfig>
        {
            BuiltIn(HeaderButtonConfig.IdClipboard),
            BuiltIn(HeaderButtonConfig.IdSettings),
            BuiltIn(HeaderButtonConfig.IdAi),
        };

        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        Assert.Equal([HeaderButtonConfig.IdScratchPad, HeaderButtonConfig.IdAi], [result[0].Id, result[1].Id]);
        Assert.True(result.FindIndex(b => b.Id == HeaderButtonConfig.IdSettings) > 1, "설정은 새 기능 다음");
    }

    [Fact]
    public void old_order_with_scratchpad_after_ai_is_rearranged()
    {
        var buttons = new List<HeaderButtonConfig>
        {
            BuiltIn(HeaderButtonConfig.IdClipboard),
            BuiltIn(HeaderButtonConfig.IdOsk),
            BuiltIn(HeaderButtonConfig.IdAi),
            BuiltIn(HeaderButtonConfig.IdScratchPad),
            BuiltIn(HeaderButtonConfig.IdSettings),
        };

        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        Assert.Equal(
            [HeaderButtonConfig.IdScratchPad, HeaderButtonConfig.IdAi,
             HeaderButtonConfig.IdClipboard, HeaderButtonConfig.IdOsk,
             HeaderButtonConfig.IdAutoComplete,
             HeaderButtonConfig.IdSettings],
            result.Select(b => b.Id).ToArray());
    }

    [Fact]
    public void custom_buttons_after_settings_stay_put()
    {
        var buttons = new List<HeaderButtonConfig>
        {
            BuiltIn(HeaderButtonConfig.IdSettings),
            Custom("Custom-1"),
            BuiltIn(HeaderButtonConfig.IdAi),
        };

        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        int setIdx = result.FindIndex(b => b.Id == HeaderButtonConfig.IdSettings);
        int customIdx = result.FindIndex(b => b.Id == "Custom-1");
        int aiIdx = result.FindIndex(b => b.Id == HeaderButtonConfig.IdAi);

        Assert.True(aiIdx < setIdx, "AI(기본)는 설정 왼쪽으로 이동");
        Assert.True(customIdx > setIdx, "커스텀 버튼은 설정 오른쪽 그대로");
    }

    [Fact]
    public void existing_order_custom_buttons_and_visibility_are_untouched()
    {
        var clipboard = BuiltIn(HeaderButtonConfig.IdClipboard);
        var custom = Custom("Custom-1");
        var hiddenBuiltIn = new HeaderButtonConfig
        {
            Id = HeaderButtonConfig.IdOsk,
            Kind = HeaderButtonKind.BuiltIn,
            Visible = false
        };

        var buttons = new List<HeaderButtonConfig> { clipboard, custom, hiddenBuiltIn };
        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        Assert.Equal(7, result.Count);
        Assert.Equal([HeaderButtonConfig.IdScratchPad, HeaderButtonConfig.IdAi], [result[0].Id, result[1].Id]);

        int clipIdx = result.FindIndex(b => b.Id == clipboard.Id);
        int customIdx = result.FindIndex(b => b.Id == custom.Id);
        int hiddenIdx = result.FindIndex(b => b.Id == hiddenBuiltIn.Id);
        Assert.True(clipIdx < customIdx && customIdx < hiddenIdx, "기존 상대 순서 유지");

        Assert.True(result[clipIdx].Visible);
        Assert.False(result[hiddenIdx].Visible);
        Assert.Equal(HeaderButtonKind.Custom, result[customIdx].Kind);
    }

    [Fact]
    public void legacy_emoji_entry_is_removed_and_custom_order_preserved()
    {
        var emoji = new HeaderButtonConfig
        {
            Id = "Emoji",
            Kind = HeaderButtonKind.BuiltIn,
            Visible = true
        };
        var custom = Custom("Custom-1");

        var buttons = new List<HeaderButtonConfig> { BuiltIn(HeaderButtonConfig.IdSettings), emoji, custom };
        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        Assert.DoesNotContain(result, b => b.Id == "Emoji");
        int setIdx = result.FindIndex(b => b.Id == HeaderButtonConfig.IdSettings);
        Assert.True(setIdx < result.FindIndex(b => b.Id == "Custom-1"), "커스텀 버튼 상대 순서 유지");

        var twice = HeaderButtonConfig.EnsureAllBuiltIns(result);
        Assert.DoesNotContain(twice, b => b.Id == "Emoji");
    }

    [Fact]
    public void legacy_os_ime_entry_is_removed_and_custom_order_preserved()
    {
        var legacyOscime = new HeaderButtonConfig
        {
            Id = "OsIme",
            Kind = HeaderButtonKind.BuiltIn,
            Visible = true
        };
        var custom = Custom("Custom-1");

        var buttons = new List<HeaderButtonConfig> { BuiltIn(HeaderButtonConfig.IdSettings), legacyOscime, custom };
        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        Assert.DoesNotContain(result, b => b.Id == "OsIme");
        int setIdx = result.FindIndex(b => b.Id == HeaderButtonConfig.IdSettings);
        Assert.True(setIdx < result.FindIndex(b => b.Id == "Custom-1"), "커스텀 버튼 상대 순서 유지");

        var twice = HeaderButtonConfig.EnsureAllBuiltIns(result);
        Assert.DoesNotContain(twice, b => b.Id == "OsIme");
    }

    [Fact]
    public void calling_twice_does_not_duplicate()
    {
        var buttons = new List<HeaderButtonConfig>
        {
            BuiltIn(HeaderButtonConfig.IdClipboard)
        };

        var once = HeaderButtonConfig.EnsureAllBuiltIns(buttons);
        var twice = HeaderButtonConfig.EnsureAllBuiltIns(once);

        Assert.Equal(once.Count, twice.Count);
        Assert.Single(twice.Where(b => b.Id == HeaderButtonConfig.IdScratchPad));
    }

    [Fact]
    public void scratchpad_default_is_hidden()
    {
        var defaults = HeaderButtonConfig.CreateDefaults();

        var scratchPad = Assert.Single(defaults, b => b.Id == HeaderButtonConfig.IdScratchPad);
        Assert.False(scratchPad.Visible);
        Assert.True(HeaderButtonConfig.IsBuiltInId(HeaderButtonConfig.IdScratchPad));
    }

    [Fact]
    public void custom_entry_with_known_builtin_id_is_repaired_to_builtin()
    {
        var broken = new HeaderButtonConfig
        {
            Id = HeaderButtonConfig.IdScratchPad,
            Kind = HeaderButtonKind.Custom,
            Visible = true,
            Position = "Right",
            IconText = "새",
            Tooltip = "커스텀 상단바 단축키",
            AccessibleName = "커스텀 상단바 단축키",
            CustomAction = new SendKeyAction("VK_A")
        };

        var buttons = new List<HeaderButtonConfig> { broken, BuiltIn(HeaderButtonConfig.IdSettings) };
        var result = HeaderButtonConfig.EnsureAllBuiltIns(buttons);

        var sp = Assert.Single(result, b => b.Id == HeaderButtonConfig.IdScratchPad);
        Assert.Equal(HeaderButtonKind.BuiltIn, sp.Kind);
        Assert.Null(sp.CustomAction);
        Assert.True(sp.Visible);
    }
}
