using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class ScratchPadSubmodeTests
{
    private static (AutoCompleteService service, KoreanInputModule module) Build()
    {
        var input = new FakeInputService { Mode = InputMode.VirtualKey };
        var ko = new KoreanDictionaryTestable();
        var en = new EnglishDictionaryTestable();
        var config = new ConfigService();
        var module = new KoreanInputModule(input, ko, en, config);
        var service = new AutoCompleteService(module, ko, en, config, input, new StubImeStateService());
        return (service, module);
    }

    [Fact]
    public void opening_pad_starts_korean_even_when_module_was_english()
    {
        var (service, module) = Build();
        module.SetInputLanguage(InputSubmode.QuietEnglish);

        service.BeginScratchPadSession();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void pad_toggle_survives_external_ime_sync()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);

        service.SyncFromImeStateWhenVirtualKey(ImeState.Korean);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);

        service.ApplyScratchPadSubmode();
        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    [Fact]
    public void external_ime_sync_never_overwrites_pad_state()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);

        service.SyncFromImeStateWhenVirtualKey(ImeState.Korean);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);

        service.ApplyScratchPadSubmode();
        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    [Fact]
    public void reopening_pad_resets_to_korean()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);
        service.EndScratchPadSession();

        service.BeginScratchPadSession();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void apply_without_pad_session_leaves_state_untouched()
    {
        var (service, module) = Build();
        module.SetInputLanguage(InputSubmode.QuietEnglish);

        service.ApplyScratchPadSubmode();

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    [Fact]
    public void reset_state_resets_pad_submode_to_korean()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);

        service.ResetState();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
        service.ApplyScratchPadSubmode();
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void pad_target_is_detected_only_until_external_foreground_changes()
    {
        var (service, _) = Build();
        service.MarkScratchPadFocused(5);

        Assert.True(service.IsScratchPadTarget(5));
        Assert.False(service.IsScratchPadTarget(6));

        service.EndScratchPadSession();
        Assert.False(service.IsScratchPadTarget(5));
    }

    [Fact]
    public void restore_notifies_submode_change_for_key_labels()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);
        service.SyncFromImeStateWhenVirtualKey(ImeState.Korean);

        var seen = new List<InputSubmode>();
        service.SubmodeChanged += seen.Add;
        service.ApplyScratchPadSubmode();

        Assert.Equal(new[] { InputSubmode.QuietEnglish }, seen);
    }
}
