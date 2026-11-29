using System.Diagnostics;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Timers;

namespace AltKey.Services;

public class WordFrequencyStore
{
    private readonly int _maxWords;

    private readonly string _filePath;
    private Dictionary<string, int> _freq = [];
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false
    };

    private readonly System.Timers.Timer _debounceTimer;
    private readonly object _saveLock = new();
    private bool _pending;

    public Exception? LastSaveError { get; private set; }

    public int Count
    {
        get { lock (_saveLock) { return _freq.Count; } }
    }

    public virtual bool Contains(string word)
    {
        lock (_saveLock) { return _freq.ContainsKey(word); }
    }

    public WordFrequencyStore(string languageCode)
        : this(PathResolver.DataDir, languageCode)
    {
    }

    public WordFrequencyStore(string baseDir, string languageCode, int maxWords = 50000)
    {
        _maxWords = maxWords;
        _filePath = Path.Combine(baseDir, $"user-words.{languageCode}.json");
        Load();
        _debounceTimer = new System.Timers.Timer(1000) { AutoReset = false };
        _debounceTimer.Elapsed += (_, _) => FlushIfPending();
    }

    public virtual void RecordWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        word = word.Trim();
        if (word.Length == 0) return;
        lock (_saveLock)
        {
            _freq[word] = (_freq.TryGetValue(word, out var c) ? c : 0) + 1;
            if (_freq.Count > _maxWords) PruneLowest();
        }
        ScheduleSave();
    }

    public void SetFrequency(string word, int frequency)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        word = word.Trim();
        if (word.Length == 0) return;

        lock (_saveLock)
        {
            if (frequency <= 0)
            {
                _freq.Remove(word);
            }
            else
            {
                _freq[word] = frequency;
                if (_freq.Count > _maxWords) PruneLowest();
            }
        }
        ScheduleSave();
    }

    public IReadOnlyList<(string Word, int Frequency)> GetAllWords()
    {
        lock (_saveLock)
        {
            return _freq
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Select(kv => (kv.Key, kv.Value))
                .ToList();
        }
    }

    public void Clear()
    {
        lock (_saveLock) { _freq.Clear(); }
        ScheduleSave();
    }

    public virtual bool RemoveWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return false;
        word = word.Trim();
        bool removed;
        lock (_saveLock)
        {
            removed = _freq.Remove(word);
        }
        if (removed) ScheduleSave();
        return removed;
    }

    public virtual IReadOnlyList<string> GetSuggestions(string prefix, int count = 20)
    {
        if (string.IsNullOrEmpty(prefix)) return [];
        lock (_saveLock)
        {
            return _freq
                .Where(kv => kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                             && kv.Key.Length > prefix.Length)
                .OrderByDescending(kv => kv.Value)
                .Take(count)
                .Select(kv => kv.Key)
                .ToList();
        }
    }

    public virtual IReadOnlyList<string> GetSuggestionsByPrefixes(
        IReadOnlyCollection<string> prefixes, int minimumLength, int count = 20)
    {
        if (prefixes.Count == 0) return [];
        var prefixSet = new HashSet<string>(prefixes, StringComparer.Ordinal);
        lock (_saveLock)
        {
            return _freq
                .Where(kv => kv.Key.Length > minimumLength
                             && prefixSet.Any(prefix => kv.Key.StartsWith(prefix, StringComparison.Ordinal)))
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Take(count)
                .Select(kv => kv.Key)
                .ToList();
        }
    }

    public virtual IReadOnlyList<string> GetSuggestionsForContinuations(
        IReadOnlyCollection<string> prefixes, string exactPrefix, string? codaMovedPrefix,
        char? codaMovedChoseong, int minimumLength, int count = 20)
    {
        if (prefixes.Count == 0 && codaMovedPrefix is null) return [];
        var prefixSet = new HashSet<string>(prefixes, StringComparer.Ordinal);
        lock (_saveLock)
        {
            return _freq
                .Where(kv => (kv.Key.Length > minimumLength
                              || (exactPrefix.Length == 1
                                  && exactPrefix[0] >= '\uAC00' && exactPrefix[0] <= '\uD7A3'
                                  && kv.Key == exactPrefix))
                             && (prefixSet.Any(prefix => kv.Key.StartsWith(prefix, StringComparison.Ordinal))
                                 || (codaMovedPrefix is not null && codaMovedChoseong.HasValue
                                     && kv.Key.Length > codaMovedPrefix.Length
                                     && kv.Key.StartsWith(codaMovedPrefix, StringComparison.Ordinal)
                                     && kv.Key[codaMovedPrefix.Length] >= '\uAC00'
                                     && kv.Key[codaMovedPrefix.Length] <= '\uD7A3'
                                     && GetChoseongChar(kv.Key[codaMovedPrefix.Length]) == codaMovedChoseong.Value)))
                .OrderByDescending(kv => kv.Value)
                .ThenByDescending(kv => kv.Key.StartsWith(exactPrefix, StringComparison.Ordinal))
                .ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Take(count)
                .Select(kv => kv.Key)
                .ToList();
        }
    }

    public virtual IReadOnlyList<string> GetSuggestionsByChoseongAfterPrefix(
        string prefix, char choseong, int minimumLength, int count = 20)
    {
        if (string.IsNullOrEmpty(prefix)) return [];
        lock (_saveLock)
        {
            return _freq
                .Where(kv => kv.Key.Length > minimumLength
                             && kv.Key.Length > prefix.Length
                             && kv.Key.StartsWith(prefix, StringComparison.Ordinal)
                             && kv.Key[prefix.Length] >= '\uAC00' && kv.Key[prefix.Length] <= '\uD7A3'
                             && GetChoseongChar(kv.Key[prefix.Length]) == choseong)
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.Ordinal)
                .Take(count)
                .Select(kv => kv.Key)
                .ToList();
        }
    }

    public virtual IReadOnlyList<string> GetSuggestionsByChoseong(char choseong, int count = 20)
    {
        lock (_saveLock)
        {
            return _freq
                .Where(kv => kv.Key.Length > 0
                             && kv.Key[0] >= '\uAC00' && kv.Key[0] <= '\uD7A3'
                             && GetChoseongChar(kv.Key[0]) == choseong)
                .OrderByDescending(kv => kv.Value)
                .Take(count)
                .Select(kv => kv.Key)
                .ToList();
        }
    }

    private static char GetChoseongChar(char syllable)
    {
        const string choseong = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        int idx = (syllable - 0xAC00) / (21 * 28);
        return choseong[idx];
    }

    private void ScheduleSave()
    {
        lock (_saveLock) { _pending = true; }
        _debounceTimer.Stop();
        _debounceTimer.Start();
    }

    public void FlushIfPending()
    {
        bool shouldSave;
        lock (_saveLock) { shouldSave = _pending; _pending = false; }
        if (shouldSave) Save();
    }

    public void Flush()
    {
        _debounceTimer.Stop();
        FlushIfPending();
    }

    public void Save()
    {
        try
        {
            Dictionary<string, int> snapshot;
            lock (_saveLock) { snapshot = new(_freq); }

            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var json = JsonSerializer.Serialize(snapshot, _jsonOptions);
            var tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[WordFrequencyStore] Save failed ({_filePath}): {ex}");
            LastSaveError = ex;
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                File.WriteAllText(_filePath, "{}");
            }
            var json = File.ReadAllText(_filePath);
            _freq = JsonSerializer.Deserialize<Dictionary<string, int>>(json) ?? [];
        }
        catch { _freq = []; }
    }

    public void ReloadFromDisk()
    {
        Flush();
        lock (_saveLock)
        {
            _freq = [];
        }
        Load();
    }

    private void PruneLowest()
    {
        int targetRemoveCount = _freq.Count / 5;
        if (targetRemoveCount == 0) return;

        var toRemove = _freq
            .OrderBy(kv => kv.Value)
            .ThenBy(kv => kv.Key)
            .Take(targetRemoveCount)
            .Select(kv => kv.Key)
            .ToList();

        Debug.WriteLine(
            $"[WordFrequencyStore] Pruned {toRemove.Count} of {_freq.Count} words.");

        foreach (var k in toRemove) _freq.Remove(k);
    }
}
