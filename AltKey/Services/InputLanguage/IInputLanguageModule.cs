using AltKey.Models;
using AltKey.Services;

namespace AltKey.Services.InputLanguage;

public interface IInputLanguageModule
{
    string LanguageCode { get; }

    InputSubmode ActiveSubmode { get; }

    string ComposeStateLabel { get; }

    string CurrentWord { get; }

    event Action<IReadOnlyList<string>>? SuggestionsChanged;

    event Action<InputSubmode>? SubmodeChanged;

    bool HandleKey(KeySlot slot, KeyContext ctx);

    (int backspaceCount, string fullWord, int prefixLength) AcceptSuggestion(string suggestion);

    void MarkTrailingSpacePending();

    void ClearPendingTrailingSpace();

    void NotifyWordCommitted(string word);

    string? LastCommittedWord { get; }

    void ToggleSubmode();

    void SetInputLanguage(InputSubmode submode);

    void OnSeparator();

    void Reset();

    void CommitCurrentWord();

    void CancelComposition();
}

public sealed record KeyContext(
    bool ShowUpperCase,
    bool HasActiveModifiers,
    bool HasActiveModifiersExcludingShift,
    InputMode InputMode,
    int TrackedOnScreenLength
);
