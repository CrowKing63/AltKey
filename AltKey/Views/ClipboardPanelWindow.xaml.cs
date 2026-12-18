using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

using AltKey.Services;
using AltKey.ViewModels;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AltKey.Views;

public partial class ClipboardPanelWindow : AnchoredPanelWindowBase
{
    private readonly ClipboardViewModel _viewModel;

    private System.Windows.Threading.DispatcherTimer? _timeRefreshTimer;

    private IntPtr _previousForeground = IntPtr.Zero;
    private bool _capturedTargetIsScratchPad;
    private bool _capturedIsOwnUserTarget;
    private IntPtr _capturedFocusTarget = IntPtr.Zero;
    private IntPtr _capturedFocusWindow = IntPtr.Zero;
    private System.Windows.Controls.Primitives.TextBoxBase? _capturedFocusElement;

    public Func<IntPtr>? GetInputTargetToPreserveOnHide { get; set; }

    public event Action? OnCloseRequested;

    public event Action? OnSearchBoxFocused;

    public System.Windows.Controls.TextBox SearchBox => SearchInputBox;

    public ClipboardPanelWindow(ClipboardViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        _viewModel.RequestClose = () => OnCloseRequested?.Invoke();

        _timeRefreshTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timeRefreshTimer.Tick += (_, _) => _viewModel.RefreshTimes();

        IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
            {
                _viewModel.SearchQuery = "";
                _timeRefreshTimer.Start();
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () =>
                {
                    ChipStripScroll.ScrollToHorizontalOffset(0);
                    HistoryListScroll.ScrollToVerticalOffset(0);
                });
            }
            else
            {
                _timeRefreshTimer.Stop();
                var currentForeground = GetForegroundWindow();
                var preservedTarget = GetInputTargetToPreserveOnHide?.Invoke() ?? IntPtr.Zero;
                if (ShouldRestoreInputForegroundOnHide(currentForeground, preservedTarget))
                    RestoreInputForeground();
            }
        };
    }

    public void CapturePreviousForeground(IntPtr preferredOwnTarget = default)
    {
        var fg = GetForegroundWindow();
        bool capturedPreferredTarget = fg != IntPtr.Zero && fg == preferredOwnTarget;

        if (fg != IntPtr.Zero && IsOwnProcessWindow(fg) && !capturedPreferredTarget)
        {
            var ownerHandle = Owner is { } o ? new WindowInteropHelper(o).Handle : IntPtr.Zero;
            var selfHandle = new WindowInteropHelper(this).Handle;
            bool isChrome = fg == ownerHandle || fg == selfHandle;
            if (isChrome)
            {
                var ownUserWindow = ResolveLastOwnUserWindow();
                if (ownUserWindow is { } userWindow)
                {
                    fg = new WindowInteropHelper(userWindow).Handle;
                    _capturedIsOwnUserTarget = true;
                    _capturedFocusElement = FocusTracker.LastFocused;
                }
                else
                {
                    fg = App.Services?.GetService<ProfileService>()?.LastExternalForegroundHwnd ?? IntPtr.Zero;
                    _capturedIsOwnUserTarget = false;
                    _capturedFocusElement = null;
                }
            }
            else
            {
                _capturedIsOwnUserTarget = true;
                _capturedFocusElement = FocusTracker.LastFocused;
            }
        }
        else
        {
            _capturedIsOwnUserTarget = false;
            _capturedFocusElement = null;
        }

        _previousForeground = fg;
        _capturedTargetIsScratchPad = capturedPreferredTarget;
        _capturedFocusTarget = capturedPreferredTarget ? IntPtr.Zero : fg;
        _capturedFocusWindow = capturedPreferredTarget ? IntPtr.Zero : GetThreadFocusedWindow(fg);
    }

    private Window? ResolveLastOwnUserWindow()
    {
        var focused = FocusTracker.LastFocused;
        if (focused is null) return null;

        Window? owner = null;
        try { owner = Window.GetWindow(focused); }
        catch { return null; }
        if (owner is null || !owner.IsVisible) return null;

        var ownerHandle = Owner is { } o ? new WindowInteropHelper(o).Handle : IntPtr.Zero;
        var selfHandle = new WindowInteropHelper(this).Handle;
        var ownerWindowHandle = new WindowInteropHelper(owner).Handle;
        if (ownerWindowHandle == ownerHandle || ownerWindowHandle == selfHandle)
            return null;

        return owner;
    }

    internal bool RestoreInputForeground()
    {
        if (_previousForeground == IntPtr.Zero)
            return false;

        var fg = GetForegroundWindow();
        bool currentIsOwn = fg != IntPtr.Zero && IsOwnProcessWindow(fg);
        var latestExternal = App.Services?.GetService<ProfileService>()?.LastExternalForegroundHwnd ?? IntPtr.Zero;
        var target = SelectRestoreTarget(
            fg,
            _previousForeground,
            latestExternal,
            _capturedTargetIsScratchPad,
            currentIsOwn,
            IsWindowValid,
            _capturedIsOwnUserTarget);

        if (target == IntPtr.Zero)
            return false;

        bool restored = EnsureForeground(target);
        if (!restored)
            return false;

        var focusTarget = currentIsOwn
            ? SelectCapturedFocusTarget(
                target,
                _capturedFocusTarget,
                _capturedFocusWindow,
                _capturedTargetIsScratchPad,
                hwnd => IsWindowValid(hwnd) && IsChildWindow(target, hwnd))
            : IntPtr.Zero;
        bool focusRestored = focusTarget == IntPtr.Zero || RestoreChildFocus(target, focusTarget);

        if (_capturedIsOwnUserTarget && _capturedFocusElement is { } focusElement)
        {
            try
            {
                var focusWindow = Window.GetWindow(focusElement);
                if (focusWindow is not null && new WindowInteropHelper(focusWindow).Handle == target)
                    Keyboard.Focus(focusElement);
            }
            catch {  }
        }

        _previousForeground = target;
        return focusRestored;
    }

    internal static IntPtr SelectRestoreTarget(
        IntPtr currentForeground,
        IntPtr capturedForeground,
        IntPtr latestExternalForeground,
        bool capturedIsScratchPad,
        bool isCurrentForegroundOwn,
        Func<IntPtr, bool> isValidWindow,
        bool capturedIsOwnUserTarget = false)
    {
        if (!isCurrentForegroundOwn && isValidWindow(currentForeground))
            return currentForeground;
        if (capturedIsOwnUserTarget && isValidWindow(capturedForeground))
            return capturedForeground;
        if (capturedIsScratchPad && isValidWindow(capturedForeground))
            return capturedForeground;
        if (isValidWindow(latestExternalForeground))
            return latestExternalForeground;
        return isValidWindow(capturedForeground) ? capturedForeground : IntPtr.Zero;
    }

    internal static IntPtr SelectCapturedFocusTarget(
        IntPtr restoreTarget,
        IntPtr capturedTarget,
        IntPtr capturedFocus,
        bool capturedIsScratchPad,
        Func<IntPtr, bool> isValidChild)
    {
        if (capturedIsScratchPad || restoreTarget == IntPtr.Zero || restoreTarget != capturedTarget)
            return IntPtr.Zero;
        if (capturedFocus == IntPtr.Zero || capturedFocus == capturedTarget || !isValidChild(capturedFocus))
            return IntPtr.Zero;
        return capturedFocus;
    }

    internal static bool ShouldRestoreInputForegroundOnHide(IntPtr currentForeground, IntPtr scratchPadWindow) =>
        scratchPadWindow == IntPtr.Zero || currentForeground != scratchPadWindow;

    private static IntPtr GetThreadFocusedWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return IntPtr.Zero;
        uint threadId = GetWindowThreadProcessId(hwnd, out _);
        var info = new GuiThreadInfo { cbSize = (uint)Marshal.SizeOf<GuiThreadInfo>() };
        return threadId != 0 && GetGUIThreadInfo(threadId, ref info) ? info.hwndFocus : IntPtr.Zero;
    }

    private static bool RestoreChildFocus(IntPtr target, IntPtr focusWindow)
    {
        uint targetThread = GetWindowThreadProcessId(target, out _);
        uint currentThread = GetCurrentThreadId();
        if (targetThread == 0 || !IsChildWindow(target, focusWindow)) return false;

        bool attached = targetThread == currentThread || AttachThreadInput(currentThread, targetThread, true);
        if (!attached) return false;
        try
        {
            SetFocus(focusWindow);
            return GetThreadFocusedWindow(target) == focusWindow;
        }
        finally
        {
            if (targetThread != currentThread)
                AttachThreadInput(currentThread, targetThread, false);
        }
    }

    private static bool IsChildWindow(IntPtr parent, IntPtr child) =>
        child != IntPtr.Zero && IsChild(parent, child);

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public uint cbSize;
        public uint flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public int caretLeft;
        public int caretTop;
        public int caretRight;
        public int caretBottom;
    }

    [DllImport("user32.dll", EntryPoint = "GetGUIThreadInfo")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetGUIThreadInfo(uint threadId, ref GuiThreadInfo info);

    [DllImport("user32.dll", EntryPoint = "SetFocus")]
    private static extern IntPtr SetFocus(IntPtr hwnd);

    [DllImport("user32.dll", EntryPoint = "IsChild")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsChild(IntPtr parent, IntPtr child);

    [DllImport("user32.dll", EntryPoint = "AttachThreadInput")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachThreadInput(uint fromThread, uint toThread, [MarshalAs(UnmanagedType.Bool)] bool attach);

    [DllImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);


    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        App.Services?.GetService<WindowService>()?.SetTopmost(this, true);

        FocusTracker.Register(this);

        if (Owner is MainWindow host)
        {
            host.PreviewMouseDown += Host_PreviewMouseDown;
            Closed += (_, _) => host.PreviewMouseDown -= Host_PreviewMouseDown;
        }
    }

    private void Host_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInsideSuggestionBar(e.OriginalSource as DependencyObject))
            return;

        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
            new Action(() =>
            {
                if (!IsVisible || Owner is not MainWindow host || !host.IsVisible) return;

                var autoComplete = App.Services?.GetService<AutoCompleteService>();
                var profile = App.Services?.GetService<ProfileService>();
                if (autoComplete is null || profile is null ||
                    !autoComplete.IsClipboardSearchTarget(profile.ExternalForegroundSequence)) return;

                SearchBox.Focus();
            }));
    }

    private static bool IsInsideSuggestionBar(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is SuggestionBar)
                return true;

            source = source is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }


    private void Window_PreviewKeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;

        if (!string.IsNullOrEmpty(_viewModel.SearchQuery))
        {
            _viewModel.SearchQuery = "";
            e.Handled = true;
            return;
        }

        OnCloseRequested?.Invoke();
        e.Handled = true;
    }

    private void SearchInputBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        OnSearchBoxFocused?.Invoke();
    }

    private void ClearSearch_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SearchQuery = "";
        SearchInputBox.Focus();
    }


    private void ToggleSort_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ToggleSortOrderCommand.Execute(null);
        PlayButtonSound();
    }

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.ClearHistoryCommand.Execute(null);
        PlayButtonSound();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        OnCloseRequested?.Invoke();
        PlayButtonSound();
    }

    private static void PlayButtonSound() => App.Services?.GetService<SoundService>()?.Play();

}

public class SortOrderToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b && b ? "최신순" : "오래순";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
