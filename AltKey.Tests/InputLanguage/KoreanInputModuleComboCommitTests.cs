using AltKey.Models;
using AltKey.Platform;
using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class KoreanInputModuleComboCommitTests : KoreanInputModuleTestBase
{
    private static KeySlot SpaceSlot => TestSlotFactory.Jamo(" ", null, VirtualKeyCode.VK_SPACE);

    private static (KoreanInputModule Module, FakeInputService Input, KoreanDictionaryTestable Dict) CreateModuleWithDict()
    {
        var input = new FakeInputService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        config.Current.AutoCompleteEnabled = true;
        return (new KoreanInputModule(input, koDict, enDict, config), input, koDict);
    }

    [Fact]
    public void ComboWillBeSent_cancels_hangul_composition()
    {
        var (module, input, dict) = CreateModuleWithDict();
        int wordsBefore = dict.UserWordCount;
        TestSlotFactory.FeedSyllables(module, "아", ctxNoModifiers);
        Assert.True(input.TrackedOnScreenLength > 0);

        int replacesBefore = input.AtomicReplaces.Count;
        input.FireComboWillBeSent([VirtualKeyCode.VK_CONTROL, VirtualKeyCode.VK_A]);

        Assert.Equal("", module.CurrentWord);
        Assert.Equal(0, input.TrackedOnScreenLength);

        Assert.Equal(wordsBefore, dict.UserWordCount);
        Assert.Null(module.LastCommittedWord);

        bool handled = module.HandleKey(TestSlotFactory.Backspace(), ctxNoModifiers);
        Assert.False(handled);
        Assert.Equal(replacesBefore, input.AtomicReplaces.Count);
    }

    [Fact]
    public void ComboWillBeSent_cancels_quiet_english_prefix()
    {
        var module = CreateModule(out var input);
        module.ToggleSubmode();
        TestSlotFactory.FeedEnglish(module, "he", ctxNoModifiers);
        Assert.Equal("he", module.CurrentWord);

        input.FireComboWillBeSent([VirtualKeyCode.VK_CONTROL, VirtualKeyCode.VK_A]);

        Assert.Equal("", module.CurrentWord);
        Assert.Null(module.LastCommittedWord);
    }

    [Fact]
    public void ComboWillBeSent_without_composition_is_noop()
    {
        var module = CreateModule(out var input);

        input.FireComboWillBeSent([VirtualKeyCode.VK_CONTROL, VirtualKeyCode.VK_A]);

        Assert.Equal("", module.CurrentWord);
        Assert.Equal(0, input.TrackedOnScreenLength);
    }

    [Fact]
    public void ComboWillBeSent_clears_pending_trailing_space_without_retraction()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");
        Assert.True(module.HasPendingTrailingSpace);

        input.FireComboWillBeSent([VirtualKeyCode.VK_CONTROL, VirtualKeyCode.VK_A]);

        Assert.False(module.HasPendingTrailingSpace);
        Assert.Empty(input.BackspaceCounts);

        module.HandleKey(SpaceSlot, ctxNoModifiers);
        Assert.Empty(input.BackspaceCounts);
    }
}
