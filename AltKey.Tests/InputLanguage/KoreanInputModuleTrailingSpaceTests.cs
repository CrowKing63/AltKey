using AltKey.Models;
using AltKey.Platform;
using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class KoreanInputModuleTrailingSpaceTests : KoreanInputModuleTestBase
{
    private static KeySlot PeriodSlot => TestSlotFactory.Symbol(".", null, VirtualKeyCode.VK_OEM_PERIOD);
    private static KeySlot SpaceSlot => TestSlotFactory.Jamo(" ", null, VirtualKeyCode.VK_SPACE);

    private static bool HasRetraction(FakeInputService input) =>
        input.BackspaceCounts.Contains(1);

    [Fact]
    public void AcceptSuggestion_appends_trailing_space_and_marks_pending()
    {
        var module = CreateModule(out _);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);

        var (_, word, _) = module.AcceptSuggestion("해달");

        Assert.Equal("해달 ", word);
        Assert.True(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void Separator_after_accept_retracts_trailing_space_and_passes_key()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        bool handled = module.HandleKey(PeriodSlot, ctxNoModifiers);

        Assert.False(handled);
        Assert.True(HasRetraction(input));
        Assert.False(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void Space_after_accept_retracts_trailing_space()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        bool handled = module.HandleKey(SpaceSlot, ctxNoModifiers);

        Assert.False(handled);
        Assert.True(HasRetraction(input));
        Assert.False(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void OnSeparator_after_accept_retracts_trailing_space()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        module.OnSeparator();

        Assert.True(HasRetraction(input));
        Assert.False(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void OnSeparator_after_accept_with_foreground_change_does_not_retract()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        input.ForegroundHwnd = new IntPtr(9999);

        module.OnSeparator();

        Assert.False(module.HasPendingTrailingSpace);
        Assert.False(HasRetraction(input));
    }

    [Fact]
    public void NonSeparatorChar_after_accept_releases_pending_without_retraction()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        module.HandleKey(ㅎ_slot, ctxNoModifiers);

        Assert.False(module.HasPendingTrailingSpace);
        Assert.False(HasRetraction(input));
    }

    [Fact]
    public void Backspace_after_accept_clears_pending_without_retraction()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        module.HandleKey(TestSlotFactory.Backspace(), ctxNoModifiers);

        Assert.False(module.HasPendingTrailingSpace);
        Assert.False(HasRetraction(input));
    }

    [Fact]
    public void ForegroundChange_after_accept_separator_does_not_retract()
    {
        var module = CreateModule(out var input);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        input.ForegroundHwnd = new IntPtr(9999);

        module.HandleKey(PeriodSlot, ctxNoModifiers);

        Assert.False(module.HasPendingTrailingSpace);
        Assert.False(HasRetraction(input));
    }

    [Fact]
    public void CancelComposition_after_accept_clears_pending()
    {
        var module = CreateModule(out _);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        module.CancelComposition();

        Assert.False(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void Reset_after_accept_clears_pending()
    {
        var module = CreateModule(out _);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        module.Reset();

        Assert.False(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void ToggleSubmode_after_accept_clears_pending()
    {
        var module = CreateModule(out _);
        module.HandleKey(ㅎ_slot, ctxNoModifiers);
        module.HandleKey(ㅐ_slot, ctxNoModifiers);
        module.AcceptSuggestion("해달");

        module.ToggleSubmode();

        Assert.False(module.HasPendingTrailingSpace);
    }

    [Fact]
    public void QuietEnglish_accept_appends_trailing_space_and_separator_retracts()
    {
        var module = CreateModule(out var input);
        module.ToggleSubmode();
        TestSlotFactory.FeedEnglish(module, "he", ctxNoModifiers);

        var (_, word, _) = module.AcceptSuggestion("hello");
        Assert.Equal("hello ", word);
        Assert.True(module.HasPendingTrailingSpace);

        bool handled = module.HandleKey(PeriodSlot, ctxNoModifiers);

        Assert.False(handled);
        Assert.True(HasRetraction(input));
        Assert.False(module.HasPendingTrailingSpace);
    }
}
