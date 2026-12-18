using AltKey.Models;
using AltKey.Services.InputLanguage;

namespace AltKey.Services;

public sealed class AutoCompleteService
{
    private readonly IInputLanguageModule _module;
    private readonly KoreanDictionary _koDict;
    private readonly EnglishDictionary _enDict;
    private readonly ConfigService _config;
    private readonly InputService _inputService;
    private readonly ImeStateService _imeState;
    private readonly LiveRegionService? _liveRegion;

    private InputSubmode _scratchPadSubmode = InputSubmode.HangulJamo;
    private bool _scratchPadSessionActive;
    private long _padFocusSequence = -1;
    private long _clipboardSearchFocusSequence = -1;

    public AutoCompleteService(IInputLanguageModule module, KoreanDictionary koDict, EnglishDictionary enDict, ConfigService config,
        InputService inputService, ImeStateService imeState, LiveRegionService? liveRegion = null)
    {
        _module = module;
        _koDict = koDict;
        _enDict = enDict;
        _config = config;
        _inputService = inputService;
        _imeState = imeState;
        _liveRegion = liveRegion;
        _module.SuggestionsChanged += list => SuggestionsChanged?.Invoke(list, SuggestionMode.Normal);
        _module.SubmodeChanged += OnSubmodeChanged;
    }

    public string CurrentWord => _module.CurrentWord;

    public event Action<IReadOnlyList<string>, SuggestionMode>? SuggestionsChanged;
    public event Action<InputSubmode>? SubmodeChanged;

    public bool OnKey(KeySlot slot, KeyContext ctx)
    {
        return _module.HandleKey(slot, ctx);
    }

    public (int backspaceCount, string fullWord, int prefixLength) AcceptSuggestion(string suggestion)
    {
        var result = _module.AcceptSuggestion(suggestion);

        var bigramStore = GetActiveBigramStore();
        var nexts = bigramStore.GetNexts(suggestion, "");
        if (nexts.Count > 0)
        {
            var bigramSuggestions = nexts.Select(n => n.Next).ToList();
            SuggestionsChanged?.Invoke(bigramSuggestions, SuggestionMode.Bigram);
        }

        return result;
    }

    public string AcceptBigramSuggestion(string suggestion)
    {
        if (ContainsRawJamo(suggestion))
        {
            _module.ClearPendingTrailingSpace();
            FlushEngineState();
            return suggestion + " ";
        }

        if (_config.Current.AutoCompleteEnabled)
            RecordThroughDictionary(suggestion);

        _module.NotifyWordCommitted(suggestion);

        _module.ClearPendingTrailingSpace();
        FlushEngineState();
        _module.MarkTrailingSpacePending();

        var nexts = GetActiveBigramStore().GetNexts(suggestion, "");
        if (nexts.Count > 0)
        {
            var bigramSuggestions = nexts.Select(n => n.Next).ToList();
            SuggestionsChanged?.Invoke(bigramSuggestions, SuggestionMode.Bigram);
        }
        else
        {
            SuggestionsChanged?.Invoke(Array.Empty<string>(), SuggestionMode.Normal);
        }

        return suggestion + " ";
    }

    public void OnSeparator() => _module.OnSeparator();

    private void FlushEngineState() => _module.OnSeparator();

    public void ResetState()
    {
        _module.Reset();
        if (_scratchPadSessionActive)
            _scratchPadSubmode = InputSubmode.HangulJamo;
    }

    public void BeginScratchPadSession()
    {
        _scratchPadSessionActive = true;
        _scratchPadSubmode = InputSubmode.HangulJamo;
        if (_module.ActiveSubmode != _scratchPadSubmode)
            _module.SetInputLanguage(_scratchPadSubmode);
    }

    public void EndScratchPadSession()
    {
        _scratchPadSessionActive = false;
        _padFocusSequence = -1;
    }

    public void MarkScratchPadFocused(long externalForegroundSequence)
    {
        if (_padFocusSequence != externalForegroundSequence)
            _module.CancelComposition();
        _padFocusSequence = externalForegroundSequence;
        _clipboardSearchFocusSequence = -1;
    }

    public bool IsScratchPadTarget(long currentExternalForegroundSequence) =>
        _padFocusSequence >= 0 && _padFocusSequence == currentExternalForegroundSequence;

    public void MarkClipboardSearchFocused(long externalForegroundSequence)
    {
        if (_clipboardSearchFocusSequence != externalForegroundSequence)
            _module.CancelComposition();
        _clipboardSearchFocusSequence = externalForegroundSequence;
        _padFocusSequence = -1;
    }

    public bool IsClipboardSearchTarget(long currentExternalForegroundSequence) =>
        _clipboardSearchFocusSequence >= 0 && _clipboardSearchFocusSequence == currentExternalForegroundSequence;

    public void EndClipboardSearchSession() => _clipboardSearchFocusSequence = -1;

    public void ApplyScratchPadSubmode()
    {
        if (_scratchPadSessionActive && _module.ActiveSubmode != _scratchPadSubmode)
            _module.SetInputLanguage(_scratchPadSubmode);
    }

    public void ToggleInputLanguage(bool forceUnicode = false)
    {
        var effectiveMode = (forceUnicode || _inputService.Mode == InputMode.Unicode)
            ? InputMode.Unicode
            : InputMode.VirtualKey;

        if (effectiveMode == InputMode.Unicode)
        {
            _module.ToggleSubmode();
            if (forceUnicode) _scratchPadSubmode = _module.ActiveSubmode;
            return;
        }

        var pre = _imeState.QueryForegroundImeState();
        _inputService.SendKeyPress(VirtualKeyCode.VK_HANGUL);

        var observed = _imeState.QueryForegroundImeStateAfterToggle(pre);
        _imeState.ObserveState(observed);

        switch (observed)
        {
            case ImeState.Korean:
                _module.SetInputLanguage(InputSubmode.HangulJamo);
                return;
            case ImeState.English:
                _module.SetInputLanguage(InputSubmode.QuietEnglish);
                return;
            default:
                _liveRegion?.Announce("OS IME 상태를 알 수 없음");
                return;
        }
    }

    public void SyncFromImeStateWhenVirtualKey(ImeState state)
    {
        if (_inputService.Mode != InputMode.VirtualKey) return;
        SyncFromImeState(state);
    }

    public void SyncFromImeState(ImeState state)
    {
        switch (state)
        {
            case ImeState.Korean:
                _module.SetInputLanguage(InputSubmode.HangulJamo);
                break;
            case ImeState.English:
                _module.SetInputLanguage(InputSubmode.QuietEnglish);
                break;
        }
    }

    public void CommitCurrentWord() => _module.CommitCurrentWord();

    public void CancelComposition() => _module.CancelComposition();

    public InputSubmode ActiveSubmode => _module.ActiveSubmode;
    public string ComposeStateLabel => _module.ComposeStateLabel;

    private static bool ContainsRawJamo(string word) =>
        word.Any(c => c is (>= '\u3131' and <= '\u314E')
                        or (>= '\u3161' and <= '\u3175'));

    private BigramFrequencyStore GetActiveBigramStore() =>
        _module.ActiveSubmode == InputSubmode.HangulJamo
            ? _koDict.BigramStore
            : _enDict.BigramStore;

    private void RecordThroughDictionary(string word)
    {
        var prev = _module.LastCommittedWord;
        if (_module.ActiveSubmode == InputSubmode.QuietEnglish)
        {
            _enDict.RecordWord(word);
            if (prev is { Length: > 0 })
                _enDict.RecordBigram(prev, word);
        }
        else
        {
            _koDict.RecordWord(word);
            if (prev is { Length: > 0 })
                _koDict.RecordBigram(prev, word);
        }
    }

    private void OnSubmodeChanged(InputSubmode submode)
    {
        SubmodeChanged?.Invoke(submode);
    }
}
