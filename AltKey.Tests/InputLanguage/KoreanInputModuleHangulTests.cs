using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using System.Linq;

namespace AltKey.Tests.InputLanguage;

public class KoreanInputModuleHangulTests : KoreanInputModuleTestBase
{
    [Fact]
    public void Feed_해_해_separator_records_해()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        Assert.Equal("해", module.CurrentWord);

        module.OnSeparator();
        Assert.Equal("", module.CurrentWord);
    }

    [Fact]
    public void 해_plus_Shift_ㅆ_feeds_ssang_siot_not_T()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);

        module.HandleKey(ㅅ_with_shift_ㅆ_slot, ctxShiftOnly);

        Assert.DoesNotContain("T", module.CurrentWord);
        Assert.True(module.CurrentWord is "했" or "해ㅆ");
    }

    [Fact]
    public void Feed_ㄷ_ㅏ_ㄹ_ㄱ_composes_닭()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㄷ_slot, ctxNoModifiers);
        module.HandleKey(ㅏ_slot, ctxNoModifiers);
        module.HandleKey(ㄹ_slot, ctxNoModifiers);
        module.HandleKey(ㄱ_slot, ctxNoModifiers);

        Assert.Equal("닭", module.CurrentWord);
    }

    [Fact]
    public void Feed_ㄱ_ㅏ_ㅇ_ㅣ_composes_가_then_이()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㄱ_slot, ctxNoModifiers);
        module.HandleKey(ㅏ_slot, ctxNoModifiers);
        module.HandleKey(ㅇ_slot, ctxNoModifiers);
        module.HandleKey(ㅣ_slot, ctxNoModifiers);

        Assert.Equal("가이", module.CurrentWord);
    }

    [Fact]
    public void Feed_ㅇ_ㅏ_ㄴ_ㄴ_ㅕ_ㅇ_composes_안녕()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㅇ_slot, ctxNoModifiers);
        module.HandleKey(ㅏ_slot, ctxNoModifiers);
        module.HandleKey(ㄴ_slot, ctxNoModifiers);
        module.HandleKey(ㄴ_slot, ctxNoModifiers);
        module.HandleKey(ㅕ_slot, ctxNoModifiers);
        module.HandleKey(ㅇ_slot, ctxNoModifiers);

        Assert.Equal("안녕", module.CurrentWord);
    }

    [Fact]
    public void SsangConsonants_via_ShiftLabel_compose_correctly()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㅃ_slot, ctxShiftOnly);
        Assert.Contains("ㅃ", module.CurrentWord);

        module.HandleKey(ㄲ_slot, ctxShiftOnly);
        Assert.Contains("ㄲ", module.CurrentWord);
    }

    [Fact]
    public void SsangVowels_via_ShiftLabel_compose_correctly()
    {
        var module = CreateModule(out _);

        module.HandleKey(ㅒ_slot, ctxShiftOnly);
        Assert.Contains("ㅒ", module.CurrentWord);

        module.HandleKey(ㅖ_slot, ctxShiftOnly);
        Assert.Contains("ㅖ", module.CurrentWord);
    }

    [Fact]
    public void Reset_clears_all_state()
    {
        var module = CreateModule(out _);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);

        module.Reset();

        Assert.Equal("", module.CurrentWord);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void ToggleSubmode_back_to_HangulJamo_resets_correctly()
    {
        var module = CreateModule(out _);
        module.ToggleSubmode();
        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);

        module.ToggleSubmode();
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
        Assert.Equal("가", module.ComposeStateLabel);
    }

    [Fact]
    public void CancelComposition_resets_composer_and_tracked_length()
    {
        var (module, input, _) = TestSlotFactory.CreateModuleWithInput();

        module.HandleKey(ㅅ_slot, ctxNoModifiers);
        module.HandleKey(ㅣ_slot, ctxNoModifiers);
        module.HandleKey(ㄱ_slot, ctxNoModifiers);
        module.HandleKey(ㅏ_slot, ctxNoModifiers);
        module.HandleKey(ㄴ_slot, ctxNoModifiers);

        Assert.Equal("시간", module.CurrentWord);

        module.CancelComposition();

        Assert.Equal("", module.CurrentWord);
        Assert.Equal(0, input.TrackedOnScreenLength);
    }

    [Fact]
    public void CommitCurrentWord_resets_composer_and_tracked_length()
    {
        var (module, input, koDict) = TestSlotFactory.CreateModuleWithInput();

        module.HandleKey(ㅊ_slot, CtxFromInput(input));
        module.HandleKey(ㅣ_slot, CtxFromInput(input));
        module.HandleKey(ㄴ_slot, CtxFromInput(input));
        module.HandleKey(ㅊ_slot, CtxFromInput(input));
        module.HandleKey(ㅓ_slot, CtxFromInput(input));
        module.HandleKey(ㄱ_slot, CtxFromInput(input));

        Assert.Equal("친척", module.CurrentWord);

        module.CommitCurrentWord();

        Assert.Equal("", module.CurrentWord);
        Assert.Equal(0, input.TrackedOnScreenLength);

        module.HandleKey(ㅇ_slot, CtxFromInput(input));
        Assert.Equal("ㅇ", module.CurrentWord);

        module.HandleKey(ㅔ_slot, CtxFromInput(input));
        module.HandleKey(ㄱ_slot, CtxFromInput(input));
        module.HandleKey(ㅔ_slot, CtxFromInput(input));
        Assert.Equal("에게", module.CurrentWord);

        module.OnSeparator();

        Assert.DoesNotContain("친척에게", koDict.GetSuggestions("친척", 10));
    }

    [Fact]
    public void Feed_number_one_without_shift_finalizes_composition()
    {
        var (module, _, _) = TestSlotFactory.CreateModuleWithInput();

        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);

        var numberSlot = TestSlotFactory.Symbol("1", "!", VirtualKeyCode.VK_1);
        module.HandleKey(numberSlot, ctxNoModifiers);

        Assert.Equal("", module.CurrentWord);
    }

    [Fact]
    public void HangulMode_ShiftButton_Tap_DoesNotFinalizeComposition()
    {
        var (module, input, _) = TestSlotFactory.CreateModuleWithInput();

        module.HandleKey(ㄱ_slot, ctxNoModifiers);
        module.HandleKey(ㅏ_slot, ctxNoModifiers);
        Assert.Equal("가", module.CurrentWord);

        var shiftSlot = new KeySlot(
            Label: "Shift",
            ShiftLabel: null,
            Action: new ToggleStickyAction(VirtualKeyCode.VK_SHIFT.ToString()));
        module.HandleKey(shiftSlot, CtxFromInput(input));

        Assert.Equal("가", module.CurrentWord);
        Assert.Equal(1, input.TrackedOnScreenLength);

        module.HandleKey(ㅅ_with_shift_ㅆ_slot, ctxShiftOnly);

        Assert.Equal("갔", module.CurrentWord);
        Assert.Contains((1, "갔"), input.AtomicReplaces);
    }

    [Fact]
    public void HangulMode_ShiftTap_DoesNotRecordWord_WhenAutoCompleteOn()
    {
        var (module, input, koDict) = TestSlotFactory.CreateModuleWithInput(autoCompleteEnabled: true);

        module.HandleKey(ㄱ_slot, ctxNoModifiers);
        module.HandleKey(ㅏ_slot, ctxNoModifiers);

        var shiftSlot = new KeySlot(
            Label: "Shift",
            ShiftLabel: null,
            Action: new ToggleStickyAction(VirtualKeyCode.VK_SHIFT.ToString()));
        module.HandleKey(shiftSlot, CtxFromInput(input));

        Assert.Equal(0, koDict.UserWordCount);
        Assert.Equal("가", module.CurrentWord);
    }

    [Fact]
    public void Jamo_taps_rewrite_only_the_changed_suffix()
    {
        var (module, input, _) = TestSlotFactory.CreateModuleWithInput();

        module.HandleKey(ㅇ_slot, CtxFromInput(input));
        module.HandleKey(ㅏ_slot, CtxFromInput(input));
        module.HandleKey(ㄴ_slot, CtxFromInput(input));
        module.HandleKey(ㄴ_slot, CtxFromInput(input));
        module.HandleKey(ㅕ_slot, CtxFromInput(input));
        module.HandleKey(ㅇ_slot, CtxFromInput(input));

        Assert.Equal("안녕", module.CurrentWord);

        Assert.Equal(
            [(1, "\uB155"), (1, "\uB140"), (0, "\u3134"), (1, "\uC548"), (1, "\uC544"), (0, "\u3147")],
            input.AtomicReplaces.Select(r => (r.prevLen, r.next)).ToArray());
        Assert.Equal(4, input.AtomicReplaces.Sum(r => r.prevLen));
    }
}
