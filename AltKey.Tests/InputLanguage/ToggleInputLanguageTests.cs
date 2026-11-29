using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class ToggleInputLanguageTests
{
    private static (AutoCompleteService service, KoreanInputModule module, FakeInputService input, StubImeStateService ime) Build()
    {
        var input = new FakeInputService { Mode = InputMode.Unicode };
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        var module = new KoreanInputModule(input, koDict, enDict, config);
        var ime = new StubImeStateService();
        var service = new AutoCompleteService(module, koDict, enDict, config, input, ime);
        return (service, module, input, ime);
    }

    private static (AutoCompleteService service, KoreanInputModule module, FakeInputService input, StubImeStateService ime) BuildVirtualKey()
    {
        var input = new FakeInputService { Mode = InputMode.VirtualKey };
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        var module = new KoreanInputModule(input, koDict, enDict, config);
        var ime = new StubImeStateService();
        var service = new AutoCompleteService(module, koDict, enDict, config, input, ime);
        return (service, module, input, ime);
    }

    [Fact]
    public void unicode_mode_toggles_submode_without_sending_key()
    {
        var (service, module, input, _) = Build();

        service.ToggleInputLanguage();

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
        Assert.Empty(input.KeyPresses);
    }

    [Fact]
    public void force_unicode_always_goes_unicode_path()
    {
        var (service, module, input, ime) = BuildVirtualKey();

        service.ToggleInputLanguage(forceUnicode: true);

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
        Assert.Empty(input.KeyPresses);
    }

    [Fact]
    public void virtualkey_korean_sync_internal_state()
    {
        var (service, module, input, ime) = BuildVirtualKey();
        module.SetInputLanguage(InputSubmode.QuietEnglish);
        ime.StubbedState = ImeState.Korean;

        service.ToggleInputLanguage();

        Assert.Contains(VirtualKeyCode.VK_HANGUL, input.KeyPresses);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void virtualkey_english_sync_internal_state()
    {
        var (service, module, input, ime) = BuildVirtualKey();
        ime.StubbedState = ImeState.English;

        service.ToggleInputLanguage();

        Assert.Contains(VirtualKeyCode.VK_HANGUL, input.KeyPresses);
        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    [Fact]
    public void ime_event_sync_applies_in_virtualkey_mode()
    {
        var (service, module, _, _) = BuildVirtualKey();

        service.SyncFromImeStateWhenVirtualKey(ImeState.English);

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    [Fact]
    public void ime_event_sync_is_ignored_in_unicode_mode()
    {
        var (service, module, _, _) = Build();

        service.SyncFromImeStateWhenVirtualKey(ImeState.English);

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void virtualkey_unknown_keeps_internal_state()
    {
        var (service, module, input, ime) = BuildVirtualKey();
        ime.StubbedState = ImeState.Unknown;

        service.ToggleInputLanguage();

        Assert.Contains(VirtualKeyCode.VK_HANGUL, input.KeyPresses);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }
}

public class ToggleInputLanguagePollTests
{
    private static (AutoCompleteService service, KoreanInputModule module, SequenceImeStateService ime) BuildVirtualKey(
        SequenceImeStateService ime)
    {
        var input = new FakeInputService { Mode = InputMode.VirtualKey };
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        var module = new KoreanInputModule(input, koDict, enDict, config);
        var service = new AutoCompleteService(module, koDict, enDict, config, input, ime);
        return (service, module, ime);
    }

    [Fact]
    public void virtualkey_poll_waits_for_post_toggle_state()
    {
        var ime = new SequenceImeStateService(ImeState.English, ImeState.Korean);
        var (service, module, _) = BuildVirtualKey(ime);
        module.SetInputLanguage(InputSubmode.QuietEnglish);

        service.ToggleInputLanguage();

        Assert.Equal(InputSubmode.HangulJamo, service.ActiveSubmode);
    }

    [Fact]
    public void virtualkey_poll_stays_unknown_when_foreground_never_reports()
    {
        var ime = new SequenceImeStateService(ImeState.Unknown, ImeState.Unknown, ImeState.Unknown);
        var (service, module, _) = BuildVirtualKey(ime);

        service.ToggleInputLanguage();

        Assert.Equal(InputSubmode.HangulJamo, service.ActiveSubmode);
    }

    [Fact]
    public void virtualkey_poll_syncs_english_when_toggle_confirms_english()
    {
        var ime = new SequenceImeStateService(ImeState.Korean, ImeState.English);
        var (service, module, _) = BuildVirtualKey(ime);
        module.SetInputLanguage(InputSubmode.HangulJamo);

        service.ToggleInputLanguage();

        Assert.Equal(InputSubmode.QuietEnglish, service.ActiveSubmode);
    }

    [Fact]
    public void virtualkey_toggle_refreshes_cached_ime_state()
    {
        var ime = new SequenceImeStateService(ImeState.Korean, ImeState.English);
        var (service, _, observedIme) = BuildVirtualKey(ime);

        service.ToggleInputLanguage();

        Assert.Equal(ImeState.English, observedIme.CurrentState);
    }
}
