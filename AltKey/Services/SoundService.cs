using System.IO;
using System.Media;
using System.Windows.Media;

namespace AltKey.Services;

public class SoundService : IDisposable
{
    private MediaPlayer? _player;
    private SoundPlayer? _fallback;
    private bool _enabled;
    private bool _mediaBroken;
    private double _volume;
    private string? _resolvedPath;

    public void Configure(bool enabled, string? customPath, int volumePercent = 100, int preset = 1)
    {
        _enabled = enabled;
        _mediaBroken = false;

        DisposePlayers();

        if (!enabled) return;

        var path = ResolvePath(preset, customPath);
        if (path is null) return;
        _resolvedPath = path;

        _volume = Math.Clamp(volumePercent, 0, 100) / 100.0;
        _player = new MediaPlayer { Volume = _volume };
        _player.MediaOpened += (_, _) => _player.Position = TimeSpan.Zero;
        _player.MediaFailed += (_, _) => _mediaBroken = true;

        try
        {
            _player.Open(new Uri(path, UriKind.Absolute));
        }
        catch
        {
            _mediaBroken = true;
        }
    }

    internal static string? ResolvePath(int preset, string? customPath)
    {
        if (!string.IsNullOrEmpty(customPath) && File.Exists(customPath))
            return customPath;

        if (preset is >= 1 and <= 7)
        {
            var presetPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds", $"{preset}.wav");
            if (File.Exists(presetPath)) return presetPath;
        }

        return null;
    }

    public void Play()
    {
        if (!_enabled || _resolvedPath is null) return;

        if (_player is not null && !_mediaBroken)
        {
            _player.Position = TimeSpan.Zero;
            _player.Play();
            return;
        }

        try
        {
            _fallback ??= new SoundPlayer(_resolvedPath);
            _fallback.Play();
        }
        catch
        {
        }
    }

    public void Preview()
    {
        if (!_enabled || _resolvedPath is null) return;
        var path = _resolvedPath;

        try
        {
            var played = false;
            var player = new MediaPlayer { Volume = _volume };
            player.MediaOpened += (_, _) =>
            {
                played = true;
                try
                {
                    player.Position = TimeSpan.Zero;
                    player.Play();
                }
                catch
                {
                }
            };
            player.MediaFailed += (_, _) =>
            {
                if (played) return;
                try { new SoundPlayer(path).Play(); } catch { }
            };
            player.MediaEnded += (_, _) => player.Close();
            player.Open(new Uri(path, UriKind.Absolute));
        }
        catch
        {
            try { new SoundPlayer(path).Play(); } catch { }
        }
    }

    private void DisposePlayers()
    {
        _player?.Stop();
        _player?.Close();
        _player = null;
        _fallback?.Dispose();
        _fallback = null;
        _resolvedPath = null;
    }

    public void Dispose() => DisposePlayers();
}
