using System.Collections.ObjectModel;
using System.Linq;
using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using WpfApp = System.Windows.Application;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AltKey.ViewModels;

public partial class SuggestionBarViewModel : ObservableObject
{
    private readonly AutoCompleteService _autoComplete;
    private readonly InputService        _inputService;
    private readonly ConfigService       _configService;
    private readonly KoreanDictionary    _koDict;
    private readonly EnglishDictionary   _enDict;
    private readonly SoundService        _soundService;

    private SuggestionMode _currentMode = SuggestionMode.Normal;

    [ObservableProperty]
    private ObservableCollection<string> suggestions = [];

    [ObservableProperty]
    private bool hasSuggestions;

    [ObservableProperty]
    private bool isVisible;

    [ObservableProperty]
    private string currentWord = "";

    [ObservableProperty]
    private bool hasCurrentWord;

    [ObservableProperty]
    private ObservableCollection<ScanTargetVm> scanTargets = [];
    [ObservableProperty]
    private ObservableCollection<ScanTargetVm> suggestionScanTargets = [];

    public event Action? ScanTargetsChanged;

    public Func<bool>? PrepareInputTarget { get; set; }

    public SuggestionBarViewModel(
        AutoCompleteService autoComplete,
        InputService inputService,
        ConfigService configService,
        KoreanDictionary koDict,
        EnglishDictionary enDict,
        SoundService soundService)
    {
        _autoComplete = autoComplete;
        _inputService = inputService;
        _configService = configService;
        _koDict = koDict;
        _enDict = enDict;
        _soundService = soundService;
        _autoComplete.SuggestionsChanged += OnSuggestionsChanged;
        _configService.ConfigChanged += OnConfigChanged;

        SetVisibleFromConfig();
    }

    private void SetVisibleFromConfig()
    {
        IsVisible = _configService.Current.AutoCompleteEnabled;
        RebuildScanTargets();
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName is null or nameof(AppConfig.AutoCompleteEnabled))
            SetVisibleFromConfig();
    }

    private void OnSuggestionsChanged(IReadOnlyList<string> newSuggestions, SuggestionMode mode)
    {
        _currentMode = mode;
        string captured = _autoComplete.CurrentWord;
        void Apply()
        {
            CurrentWord = captured;
            HasCurrentWord = captured.Length > 0;
            Suggestions = new ObservableCollection<string>(newSuggestions);
            HasSuggestions = Suggestions.Count > 0;
            RebuildScanTargets();
        }

        var app = WpfApp.Current;
        if (app?.Dispatcher is null)
            Apply();
        else
            app.Dispatcher.Invoke(Apply);
    }

    private void RebuildScanTargets()
    {
        var nextTargets = new List<ScanTargetVm>();
        if (IsVisible)
        {
            if (HasCurrentWord && !string.IsNullOrWhiteSpace(CurrentWord))
            {
                nextTargets.Add(new ScanTargetVm
                {
                    DisplayText = CurrentWord,
                    Kind = "CurrentWord",
                    AccessibleName = $"현재 단어 저장 {CurrentWord}",
                    Activate = () => CommitCurrentWordCommand.Execute(null),
                    SetScanFocused = isFocused => CurrentWordScanFocused = isFocused
                });
            }

            foreach (var suggestion in Suggestions)
            {
                string item = suggestion;
                nextTargets.Add(new ScanTargetVm
                {
                    DisplayText = item,
                    Kind = "Suggestion",
                    AccessibleName = $"제안 단어 {item}",
                    Activate = () => AcceptSuggestionCommand.Execute(item),
                    SetScanFocused = isFocused =>
                    {
                        if (isFocused) FocusedSuggestion = item;
                        else if (FocusedSuggestion == item) FocusedSuggestion = "";
                    }
                });
            }
        }

        ScanTargets = new ObservableCollection<ScanTargetVm>(nextTargets);
        SuggestionScanTargets = new ObservableCollection<ScanTargetVm>(
            nextTargets.Where(t => t.Kind == "Suggestion"));
        ScanTargetsChanged?.Invoke();
    }

    [ObservableProperty]
    private bool currentWordScanFocused;

    [ObservableProperty]
    private string focusedSuggestion = "";

    [RelayCommand]
    private void AcceptSuggestion(string suggestion)
    {
        _ = PrepareInputTarget?.Invoke();

        if (_currentMode == SuggestionMode.Bigram)
        {
            if (_inputService.Mode != InputMode.Unicode) return;
            var insertion = _autoComplete.AcceptBigramSuggestion(suggestion);
            _inputService.SendUnicode(insertion);
            _inputService.ResetTrackedLength();
        }
        else
        {
            var (bsCount, fullWord, prefixLength) = _autoComplete.AcceptSuggestion(suggestion);
            if (_inputService.Mode == InputMode.Unicode)
            {
                string textToType = fullWord.Substring(prefixLength);
                _inputService.SendAtomicReplace(bsCount, textToType, fullWord.Length);
                _inputService.ResetTrackedLength();
            }
            else
            {
                for (int i = 0; i < bsCount; i++)
                    _inputService.SendKeyPress(VirtualKeyCode.VK_BACK);
                if (fullWord.Length > 0)
                    _inputService.SendUnicode(fullWord);
            }
        }

        _soundService.Play();
    }

    [RelayCommand]
    private void CommitCurrentWord()
    {
        _autoComplete.CommitCurrentWord();
        CurrentWord = "";
        HasCurrentWord = false;
        RebuildScanTargets();
    }

    [RelayCommand]
    private void CancelCurrentWord()
    {
        _autoComplete.CancelComposition();
        CurrentWord = "";
        HasCurrentWord = false;
        RebuildScanTargets();
    }

    [RelayCommand]
    private void RemoveSuggestion(string suggestion)
    {
        if (string.IsNullOrWhiteSpace(suggestion)) return;

        bool removed = _autoComplete.ActiveSubmode == InputSubmode.HangulJamo
            ? _koDict.TryRemoveUserWord(suggestion)
            : _enDict.TryRemoveUserWord(suggestion);

        if (removed)
        {
            void Apply()
            {
                Suggestions.Remove(suggestion);
                HasSuggestions = Suggestions.Count > 0;
                RebuildScanTargets();
            }

            var app = WpfApp.Current;
            if (app?.Dispatcher is null)
                Apply();
            else
                app.Dispatcher.Invoke(Apply);
        }
    }
}
