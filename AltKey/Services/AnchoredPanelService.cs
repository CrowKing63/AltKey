using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;

namespace AltKey.Services;

public class AnchoredPanelService
{
    private sealed record PanelEntry(
        string Id, int Order, Func<Window> Factory, Action? OnBeforeShow, Action? OnShow, Action? OnHide);

    private MainWindow? _host;
    private readonly List<PanelEntry> _panels = [];
    private readonly Dictionary<string, Window> _windows = new();
    private readonly Dictionary<string, bool> _wasOpenBeforeTrayHide = new();

    public void Register(string id, int order, Func<Window> factory,
        Action? onBeforeShow = null, Action? onShow = null, Action? onHide = null)
        => _panels.Add(new PanelEntry(id, order, factory, onBeforeShow, onShow, onHide));

    public void AttachHost(MainWindow host)
    {
        _host = host;
        host.LocationChanged += OnHostMovedOrResized;
        host.SizeChanged += OnHostMovedOrResized;
        host.IsVisibleChanged += OnHostVisibilityChanged;

        host.OpacityStateApplied += OnHostOpacityStateApplied;
    }

    public void Toggle(string id)
    {
        if (_host is null) return;
        var w = GetOrCreate(id);
        if (w.IsVisible) HidePanel(w, FindEntry(id));
        else ShowPanel(w, FindEntry(id));
    }

    public void Hide(string id)
    {
        if (_windows.TryGetValue(id, out var w) && w.IsVisible)
            HidePanel(w, FindEntry(id));
    }

    public bool IsVisible(string id) => _windows.TryGetValue(id, out var w) && w.IsVisible;


    private PanelEntry FindEntry(string id) => _panels.First(p => p.Id == id);

    private Window GetOrCreate(string id)
    {
        if (_windows.TryGetValue(id, out var w)) return w;

        var entry = FindEntry(id);
        var window = entry.Factory();
        if (_host is not { } host)
        {
            _windows[id] = window;
            return window;
        }

        if (window.Owner is null)
            window.Owner = host;

        window.MouseEnter += (_, _) => host.ResetIdleFade();
        window.MouseLeave += (_, _) => host.ResumeIdleFade();

        _windows[id] = window;
        return window;
    }

    private void ShowPanel(Window w, PanelEntry entry, bool userActivity = true)
    {
        if (_host is { } host)
        {
            if (userActivity)
            {
                host.ResetIdleFade();
                w.Opacity = host.Opacity;
                host.SyncPanelOpacity(w);
            }
            else
            {
                w.Opacity = host.Opacity;
            }
        }

        entry.OnBeforeShow?.Invoke();
        w.Show();
        entry.OnShow?.Invoke();
        RelayoutAll();
    }

    private void HidePanel(Window w, PanelEntry entry)
    {
        entry.OnHide?.Invoke();
        w.Hide();
        RelayoutAll();
    }

    private void OnHostMovedOrResized(object? sender, EventArgs e) => RelayoutAll();

    private void OnHostVisibilityChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        if (_host is not { } host) return;

        if (!host.IsVisible)
        {
            foreach (var entry in _panels)
            {
                if (_windows.TryGetValue(entry.Id, out var w) && w.IsVisible)
                {
                    _wasOpenBeforeTrayHide[entry.Id] = true;
                    HidePanel(w, entry);
                }
            }
        }
        else
        {
            foreach (var entry in _panels)
            {
                if (_wasOpenBeforeTrayHide.GetValueOrDefault(entry.Id))
                {
                    _wasOpenBeforeTrayHide[entry.Id] = false;
                    ShowPanel(GetOrCreate(entry.Id), entry, userActivity: false);
                }
            }
        }
    }

    private void OnHostOpacityStateApplied(double targetOpacity, int durationMs)
    {
        foreach (var entry in _panels)
        {
            if (!_windows.TryGetValue(entry.Id, out var w) || !w.IsVisible) continue;

            if (durationMs <= 0)
            {
                w.BeginAnimation(Window.OpacityProperty, null);
                w.Opacity = targetOpacity;
            }
            else
            {
                w.BeginAnimation(Window.OpacityProperty, new DoubleAnimation
                {
                    From = w.Opacity,
                    To = targetOpacity,
                    Duration = new Duration(TimeSpan.FromMilliseconds(durationMs))
                });
            }
        }
    }

    private void RelayoutAll()
    {
        if (_host is not { } host) return;

        var visible = _panels
            .Where(p => _windows.TryGetValue(p.Id, out var w) && w.IsVisible)
            .Select(p => new AnchoredPanelsLayout.PanelSpec(
                p.Id, p.Order, _windows[p.Id].Width, _windows[p.Id].Height))
            .ToList();
        if (visible.Count == 0) return;

        var placements = AnchoredPanelsLayout.PlacePanels(
            new Rect(host.Left, host.Top, host.ActualWidth, host.ActualHeight),
            GetWorkAreaFor(host),
            visible);

        foreach (var (id, pos) in placements)
        {
            _windows[id].Left = pos.left;
            _windows[id].Top = pos.top;
        }
    }

    private static Rect GetWorkAreaFor(Window host)
    {
        var hwnd = new WindowInteropHelper(host).Handle;
        if (hwnd == IntPtr.Zero || !MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST, out var monitor))
            return SystemParameters.WorkArea;

        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, out info))
            return SystemParameters.WorkArea;

        return new Rect(
            info.rcWork.Left,
            info.rcWork.Top,
            info.rcWork.Right - info.rcWork.Left,
            info.rcWork.Bottom - info.rcWork.Top);
    }


    private const uint MONITOR_DEFAULTTONEAREST = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MonitorFromWindow(IntPtr hwnd, uint dwFlags, out IntPtr lphMonitor);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, out MONITORINFO lpmi);
}
