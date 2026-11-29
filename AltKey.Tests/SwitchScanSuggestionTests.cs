using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using AltKey.Tests.InputLanguage;
using AltKey.ViewModels;

namespace AltKey.Tests;

public class SwitchScanSuggestionTests
{
    [Fact]
    public void SuggestionBar_scan_targets_include_current_word_and_suggestions()
    {
        var module = new FakeInputLanguageModule();
        var config = new ConfigService();
        config.Current.AutoCompleteEnabled = true;
        var autoComplete = new AutoCompleteService(module, new KoreanDictionaryTestable(), new EnglishDictionaryTestable(), config, new FakeInputService(), new StubImeStateService());
        var vm = new SuggestionBarViewModel(
            autoComplete,
            new FakeInputService(),
            config,
            new KoreanDictionaryTestable(),
            new EnglishDictionaryTestable(),
            new SoundService());

        module.SetState("해", ["해요", "해도"]);

        Assert.Equal(3, vm.ScanTargets.Count);
        Assert.Equal("CurrentWord", vm.ScanTargets[0].Kind);
        Assert.Equal("Suggestion", vm.ScanTargets[1].Kind);
        Assert.Equal("Suggestion", vm.ScanTargets[2].Kind);
    }

    [Fact]
    public void SuggestionBar_scan_targets_empty_when_autocomplete_off()
    {
        var module = new FakeInputLanguageModule();
        var config = new ConfigService();
        config.Current.AutoCompleteEnabled = false;
        var autoComplete = new AutoCompleteService(module, new KoreanDictionaryTestable(), new EnglishDictionaryTestable(), config, new FakeInputService(), new StubImeStateService());
        var vm = new SuggestionBarViewModel(
            autoComplete,
            new FakeInputService(),
            config,
            new KoreanDictionaryTestable(),
            new EnglishDictionaryTestable(),
            new SoundService());

        module.SetState("해", ["해요"]);

        Assert.Empty(vm.ScanTargets);
    }

    private sealed class FakeInputLanguageModule : IInputLanguageModule
    {
        public string LanguageCode => "ko";
        public InputSubmode ActiveSubmode { get; private set; } = InputSubmode.HangulJamo;
        public string ComposeStateLabel => "가";
        public string CurrentWord { get; private set; } = "";

        public event Action<IReadOnlyList<string>>? SuggestionsChanged;

        public event Action<InputSubmode>? SubmodeChanged
        {
            add { }
            remove { }
        }

        public bool HandleKey(KeySlot slot, KeyContext ctx) => false;
        public (int backspaceCount, string fullWord, int prefixLength) AcceptSuggestion(string suggestion) => (0, suggestion, 0);
        public string? LastCommittedWord => null;
        public void NotifyWordCommitted(string word) { }
        public void ToggleSubmode() { }
        public void SetInputLanguage(InputSubmode submode) => ActiveSubmode = submode;
        public void OnSeparator() { }
        public void Reset() { }
        public void CommitCurrentWord() { }
        public void CancelComposition() { }
        public void MarkTrailingSpacePending() { }
        public void ClearPendingTrailingSpace() { }

        public void SetState(string currentWord, IReadOnlyList<string> suggestions)
        {
            CurrentWord = currentWord;
            SuggestionsChanged?.Invoke(suggestions);
        }
    }
}
