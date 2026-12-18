using System.Collections.ObjectModel;
using AltKey.Models;
using AltKey.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfApp = System.Windows.Application;

namespace AltKey.ViewModels;

public partial class ClipboardItem : ObservableObject
{
    public string FullText { get; init; } = "";
    public string Preview { get; init; } = "";
    public DateTime? CopiedAt { get; init; }

    [ObservableProperty] private bool isFavorite;
    [ObservableProperty] private string timeText = "";
}

public partial class ClipboardViewModel : ObservableObject
{
    public ObservableCollection<ClipboardItem> Favorites { get; } = [];
    public ObservableCollection<ClipboardItem> HistoryItems { get; } = [];

    [ObservableProperty] private bool _showFavoritesSection;
    [ObservableProperty] private bool _hasAnyItems;
    [ObservableProperty] private string _emptyStateMessage = "아직 복사한 항목이 없습니다";
    [ObservableProperty] private bool _isDescending = true;
    [ObservableProperty] private string _searchQuery = "";
    [ObservableProperty] private bool _isSearchEmpty = true;

    private readonly ClipboardService _clipboardService;
    private readonly InputService _inputService;
    private readonly ConfigService _configService;
    private readonly SoundService _soundService;

    public Func<bool>? PrepareInputTarget { get; set; }

    public Func<bool>? RestoreInputTarget { get; set; }

    public Action? FinalizeCompositionBeforePaste { get; set; }

    internal Action RequestClose { get; set; } = () => { };

    public ClipboardViewModel(ClipboardService clipboardService, InputService inputService, ConfigService configService, SoundService soundService)
    {
        _clipboardService = clipboardService;
        _inputService = inputService;
        _configService = configService;
        _soundService = soundService;
        _clipboardService.HistoryChanged += RefreshItems;
        _clipboardService.FavoritesChanged += RefreshItems;

        WpfApp.Current.Dispatcher.Invoke(() => RefreshItems());
    }

    public static bool MatchesQuery(string text, string query)
    {
        var trimmed = query?.Trim() ?? "";
        if (trimmed.Length == 0) return true;
        return text.Contains(trimmed, StringComparison.OrdinalIgnoreCase)
            || KoreanDictionary.MatchesJamoQuery(text, trimmed);
    }

    partial void OnSearchQueryChanged(string value)
    {
        IsSearchEmpty = string.IsNullOrEmpty(value);
        RefreshItems();
    }

    private void RefreshItems()
    {
        WpfApp.Current.Dispatcher.Invoke(() =>
        {
            Favorites.Clear();
            HistoryItems.Clear();

            foreach (var text in _clipboardService.Favorites.Where(t => MatchesQuery(t, SearchQuery)))
                Favorites.Add(CreateItem(text, isFavorite: true));

            var history = _clipboardService.History
                .Where(t => !_clipboardService.IsFavorite(t) && MatchesQuery(t, SearchQuery));
            if (!IsDescending)
                history = history.Reverse();

            foreach (var text in history)
                HistoryItems.Add(CreateItem(text, isFavorite: false));

            ShowFavoritesSection = Favorites.Count > 0;
            HasAnyItems = Favorites.Count + HistoryItems.Count > 0;
            EmptyStateMessage = string.IsNullOrWhiteSpace(SearchQuery)
                ? "아직 복사한 항목이 없습니다"
                : "검색 결과가 없습니다";
        });
    }

    private ClipboardItem CreateItem(string text, bool isFavorite) => new()
    {
        FullText = text,
        Preview = Preview(text),
        CopiedAt = _clipboardService.CopiedAt(text),
        IsFavorite = isFavorite,
        TimeText = FormatCopiedAt(_clipboardService.CopiedAt(text))
    };


    public static string FormatCopiedAt(DateTime? copiedAt)
    {
        if (copiedAt is not { } t) return "";
        var diff = DateTime.Now - t;
        if (diff.TotalMinutes < 1) return "방금";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}분 전";
        if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}시간 전";
        return t.ToString("M/d");
    }

    internal void RefreshTimes()
    {
        foreach (var it in HistoryItems)
            it.TimeText = FormatCopiedAt(it.CopiedAt);
    }


    [RelayCommand]
    private void PasteItem(string text)
    {
        FinalizeCompositionBeforePaste?.Invoke();

        _clipboardService.PasteItem(text);
        bool ownTarget = PrepareInputTarget?.Invoke() ?? false;

        if (!ownTarget && RestoreInputTarget is not null && !RestoreInputTarget())
            return;
        _inputService.HandleAction(new SendComboAction(["VK_CONTROL", "VK_V"]));

        _soundService.Play();

        if (_configService.Current.ClipboardCloseAfterPaste)
            RequestClose();
    }

    [RelayCommand]
    private void ToggleFavorite(string text) => _clipboardService.ToggleFavorite(text);

    [RelayCommand]
    private void RemoveFavorite(string text) => _clipboardService.RemoveFavorite(text);

    [RelayCommand]
    private void DeleteItem(string text) => _clipboardService.RemoveFromHistory(text);

    [RelayCommand]
    private void ClearHistory() => _clipboardService.ClearHistory();

    [RelayCommand]
    private void ToggleSortOrder()
    {
        IsDescending = !IsDescending;
        RefreshItems();
    }


    private static string Preview(string text)
    {
        var singleLine = text.Replace("\n", " ").Replace("\r", " ").TrimStart();
        return singleLine.Length <= 120 ? singleLine : singleLine[..120] + "...";
    }
}
