using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using AltKey.Models;

namespace AltKey.Services;

public class ClipboardService : IDisposable
{
    private const int MaxHistory = 200;

    public event Action? HistoryChanged;
    public event Action? FavoritesChanged;

    public IReadOnlyList<string> History => _history;
    public IReadOnlyList<string> Favorites => _favorites;

    private readonly List<string> _history = [];
    private readonly List<string> _favorites = [];
    private readonly Dictionary<string, DateTime> _timestamps = new();
    private readonly DispatcherTimer _pollTimer;
    private uint _lastSeq;

    private static string SavePath => Path.Combine(PathResolver.DataDir, "clipboard_history.json");

    public ClipboardService()
    {
        Load();

        _lastSeq = ClipboardHelper.GetSequenceNumberWithRetry();

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _pollTimer.Tick += OnPollTick;
        _pollTimer.Start();
    }


    private void OnPollTick(object? sender, EventArgs e)
    {
        var seq = ClipboardHelper.GetSequenceNumberWithRetry();
        if (seq == _lastSeq) return;
        _lastSeq = seq;

        if (!ClipboardHelper.ContainsTextWithRetry()) return;
        var current = ClipboardHelper.GetTextWithRetry();
        if (current == null) return;
        AddToHistory(current);
    }


    private void AddToHistory(string text)
    {
        _history.Remove(text);
        _history.Insert(0, text);
        if (_history.Count > MaxHistory)
        {
            var removed = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            if (!_favorites.Contains(removed))
                _timestamps.Remove(removed);
        }
        _timestamps[text] = DateTime.Now;
        HistoryChanged?.Invoke();
        Save();
    }

    public DateTime? CopiedAt(string text) => _timestamps.TryGetValue(text, out var t) ? t : null;

    public void PromoteItem(string text)
    {
        if (!_history.Contains(text)) return;
        _history.Remove(text);
        _history.Insert(0, text);
        _timestamps[text] = DateTime.Now;
        HistoryChanged?.Invoke();
        Save();
    }

    public void PasteItem(string text)
    {
        ClipboardHelper.SetTextWithRetry(text);
        _lastSeq = ClipboardHelper.GetSequenceNumberWithRetry();

        PromoteItem(text);
        PromoteFavorite(text);
    }

    public void ClearHistory()
    {
        _history.Clear();
        _timestamps.Clear();
        _lastSeq = ClipboardHelper.GetSequenceNumberWithRetry();
        HistoryChanged?.Invoke();
        Save();
    }

    public void RemoveFromHistory(string text)
    {
        if (!_history.Remove(text)) return;
        _timestamps.Remove(text);
        HistoryChanged?.Invoke();
        Save();
    }


    public void AddFavorite(string text)
    {
        if (_favorites.Contains(text)) return;
        _favorites.Insert(0, text);
        FavoritesChanged?.Invoke();
        Save();
    }

    public void PromoteFavorite(string text)
    {
        if (!_favorites.Contains(text)) return;
        _favorites.Remove(text);
        _favorites.Insert(0, text);
        FavoritesChanged?.Invoke();
        Save();
    }

    public void RemoveFavorite(string text)
    {
        if (!_favorites.Remove(text)) return;
        FavoritesChanged?.Invoke();
        Save();
    }

    public void ToggleFavorite(string text)
    {
        if (_favorites.Contains(text))
            RemoveFavorite(text);
        else
            AddFavorite(text);
    }

    public bool IsFavorite(string text) => _favorites.Contains(text);


    public void ReloadFromDisk()
    {
        _history.Clear();
        _favorites.Clear();
        Load();
        HistoryChanged?.Invoke();
        FavoritesChanged?.Invoke();
    }

    public void ClearAll()
    {
        _history.Clear();
        _favorites.Clear();
        _timestamps.Clear();
        _lastSeq = ClipboardHelper.GetSequenceNumberWithRetry();
        HistoryChanged?.Invoke();
        FavoritesChanged?.Invoke();
        Save();
    }


    private void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SavePath);
            if (dir != null) Directory.CreateDirectory(dir);

            var data = new ClipboardData
            {
                History = [.. _history],
                Favorites = [.. _favorites],
                Timestamps = _timestamps.ToDictionary(kv => kv.Key, kv => kv.Value.ToString("o"))
            };
            File.WriteAllText(SavePath,
                JsonSerializer.Serialize(data, JsonOptions.Default));
        }
        catch {  }
    }

    private void Load()
    {
        if (!File.Exists(SavePath)) return;
        try
        {
            var json = File.ReadAllText(SavePath);
            var data = JsonSerializer.Deserialize<ClipboardData>(json, JsonOptions.Default);
            if (data == null) return;

            _history.Clear();
            _history.AddRange(data.History.Take(MaxHistory));

            _favorites.Clear();
            _favorites.AddRange(data.Favorites);

            _timestamps.Clear();
            if (data.Timestamps is not null)
            {
                foreach (var kv in data.Timestamps)
                {
                    if (!_history.Contains(kv.Key) && !_favorites.Contains(kv.Key)) continue;
                    if (DateTime.TryParse(kv.Value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t))
                        _timestamps[kv.Key] = t;
                }
            }
        }
        catch
        {
        }
    }


    public void Dispose()
    {
        _pollTimer.Stop();
        Save();
    }
}

file class ClipboardData
{
    public List<string> History { get; set; } = [];
    public List<string> Favorites { get; set; } = [];
    public Dictionary<string, string>? Timestamps { get; set; }
}
