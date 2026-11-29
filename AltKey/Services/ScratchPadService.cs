using System.IO;
using System.Text.Json;
using AltKey.Models;

namespace AltKey.Services;

public class ScratchPadService : IDisposable
{
    private const string DefaultFileName = "scratchpad.json";

    private readonly string _savePath;

    private readonly int _debounceMs;

    private readonly object _sync = new();
    private System.Threading.Timer? _timer;
    private string? _pendingText;
    private bool _dirty;
    private bool _disposed;

    public ScratchPadService(string? savePath = null, int debounceMs = 500)
    {
        _savePath = savePath ?? Path.Combine(PathResolver.DataDir, DefaultFileName);
        _debounceMs = Math.Max(debounceMs, 1);
    }

    public string Load()
    {
        if (!File.Exists(_savePath)) return "";
        try
        {
            var data = JsonSerializer.Deserialize<ScratchPadData>(File.ReadAllText(_savePath), JsonOptions.Default);
            return data?.Text ?? "";
        }
        catch
        {
            return "";
        }
    }

    public void ScheduleSave(string text)
    {
        lock (_sync)
        {
            if (_disposed) return;
            _pendingText = text;
            _dirty = true;

            if (_timer is null)
                _timer = new System.Threading.Timer(OnDebounceFired, null, _debounceMs, Timeout.Infinite);
            else
                _timer.Change(_debounceMs, Timeout.Infinite);
        }
    }

    public void SaveNow()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _timer?.Change(Timeout.Infinite, Timeout.Infinite);
            if (!_dirty || _pendingText is null) return;
            WriteFile(_pendingText);
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            if (_dirty && _pendingText is not null)
                WriteFile(_pendingText);
            _disposed = true;
        }

        _timer?.Dispose();
    }


    public void AbandonPending()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _pendingText = null;
            _dirty = false;
        }
    }

    public void ReanchorFromDisk()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _pendingText = Load();
            _dirty = true;
        }
    }

    private void OnDebounceFired(object? state)
    {
        lock (_sync)
        {
            if (_disposed || !_dirty || _pendingText is null) return;
            WriteFile(_pendingText);
        }
    }

    private void WriteFile(string text)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_savePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var data = new ScratchPadData
            {
                Text = text,
                UpdatedAt = DateTime.Now
            };
            File.WriteAllText(_savePath, JsonSerializer.Serialize(data, JsonOptions.Default));

            lock (_sync)
            {
                _dirty = false;
            }
        }
        catch {  }
    }

    private sealed class ScratchPadData
    {
        public string Text { get; set; } = "";
        public DateTime UpdatedAt { get; set; }
    }
}
