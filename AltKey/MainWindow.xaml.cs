using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AltKey.Services;
using AltKey.ViewModels;
using AltKey.Views;

namespace AltKey;

public partial class MainWindow : Window
{
    private readonly WindowService  _windowService;
    private readonly ConfigService  _configService;
    private readonly TrayService    _trayService;
    private readonly MainViewModel  _viewModel;
    private readonly InputService   _inputService;
    private readonly AnchoredPanelService _anchoredPanels;

    private DispatcherTimer _fadeTimer = null!;
    private bool _isIdleOpacityApplied;

    public bool IsShuttingDown { get; set; }

    public bool ResetPending { get; set; }

    private bool _trayNotified;

    public MainWindow(
        WindowService  windowService,
        ConfigService  configService,
        TrayService    trayService,
        MainViewModel  viewModel,
        InputService   inputService,
        AnchoredPanelService anchoredPanels)
    {
        InitializeComponent();
        DataContext = viewModel;

        AddHandler(Keyboard.PreviewGotKeyboardFocusEvent,
            (KeyboardFocusChangedEventHandler)OnPreviewGotKeyboardFocus,
            handledEventsToo: true);

        _windowService = windowService;
        _configService = configService;
        _trayService   = trayService;
        _viewModel     = viewModel;
        _inputService  = inputService;
        _configService.ConfigChanged += OnConfigChanged;

        _anchoredPanels = anchoredPanels;
        _anchoredPanels.AttachHost(this);

        AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new System.Windows.Input.MouseButtonEventHandler((_, _) => ResetIdleFade()), handledEventsToo: true);
        AddHandler(UIElement.PreviewMouseRightButtonDownEvent, new System.Windows.Input.MouseButtonEventHandler((_, _) => ResetIdleFade()), handledEventsToo: true);

        SetupFadeTimer();

        _trayService.Initialize(this);

        Loaded += async (_, _) =>
        {
            await _viewModel.InitializeAsync();
            PlayOpenAnimation();
        };

        IsVisibleChanged += (_, _) =>
        {
            if (_fadeTimer is null) return;
            if (IsVisible)
            {
                _isIdleOpacityApplied = false;
                ApplyOpacityForCurrentState(animated: false);
                StartIdleTimerIfNeeded();
            }
            else
            {
                _fadeTimer.Stop();
            }
        };

        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Normal)
            {
                BeginAnimation(OpacityProperty, null);
                ApplyOpacityForCurrentState(animated: false);
            }
        };

    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hwnd = new WindowInteropHelper(this).Handle;

        _windowService.ApplyNoActivate(hwnd);

        _windowService.ApplyBackground(this);

        RestoreWindowPosition();

        _fadeTimer.Interval = TimeSpan.FromMilliseconds(_configService.Current.FadeDelayMs);
        ApplyOpacityForCurrentState(animated: false);

        MouseEnter += MainWindow_MouseEnter;
        MouseLeave += MainWindow_MouseLeave;
    }

    protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
            Close();
        base.OnKeyDown(e);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!IsShuttingDown)
        {
            if (_configService.Current.AskBeforeHideToTray)
            {
                var confirmWindow = new CloseToTrayConfirmWindow
                {
                    Owner = this
                };

                var shouldHideToTray = confirmWindow.ShowDialog() == true;
                if (!shouldHideToTray)
                {
                    e.Cancel = true;
                    return;
                }

                if (confirmWindow.DontAskAgain)
                {
                    _configService.Update(c => c.AskBeforeHideToTray = false, nameof(Models.AppConfig.AskBeforeHideToTray));
                }
            }

            e.Cancel = true;
            HideToTray();
            return;
        }

        _inputService.ReleaseAllHeldKeys("MainWindow.OnClosing");
        _inputService.ReleaseAllModifiers("MainWindow.OnClosing");

        if (!ResetPending)
        {
            double persistedTop = KeyboardViewControl?.GetPersistedTopForExpandedLaunch() ?? Top;
            _configService.Update(c =>
            {
                c.Window.Left   = Left;
                c.Window.Top    = persistedTop;
            });
        }

        base.OnClosing(e);
    }

    private void HideToTray()
    {
        ModifierSafety.PrepareForWindowHide(_inputService, "MainWindow.HideToTray");
        Hide();

        if (_trayNotified)
        {
            return;
        }

        _trayService.ShowBalloon("AltKey가 트레이에서 실행 중입니다.");
        _trayNotified = true;
    }

    private void RestoreWindowPosition()
    {
        var cfg = _configService.Current.Window;
        var scale = Math.Clamp(cfg.Scale, 60, 200) / 100.0;

        var expectedWidth  = 900 * scale;
        var expectedHeight = 320 * scale;

        var screen = System.Windows.SystemParameters.WorkArea;

        double left = cfg.Left;
        double top  = cfg.Top;

        bool offScreen = left < 0 || top < 0
            || left + expectedWidth  > screen.Right  + 200
            || top  + expectedHeight > screen.Bottom + 200
            || left < screen.Left - 200
            || top  < screen.Top  - 200;

        if (offScreen)
        {
            Left = screen.Left + (screen.Width  - expectedWidth)  / 2;
            Top  = screen.Top  + (screen.Height - expectedHeight) * 0.75;
        }
        else
        {
            Left = left;
            Top  = top;
        }
    }

    private void SetupFadeTimer()
    {
        _fadeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(_configService.Current.FadeDelayMs)
        };
        _fadeTimer.Tick += FadeTimer_Tick;
    }

    internal event Action<double, int>? OpacityStateApplied;

    internal void SyncPanelOpacity(System.Windows.Window panel)
    {
        var target = GetCurrentTargetOpacity();
        panel.BeginAnimation(
            System.Windows.Window.OpacityProperty,
            new DoubleAnimation
            {
                From = panel.Opacity,
                To = target,
                Duration = TimeSpan.FromMilliseconds(150)
            });
    }

    public void ResetIdleFade()
    {
        _isIdleOpacityApplied = false;
        _fadeTimer.Stop();
        ApplyOpacityForCurrentState();
    }

    public void ResumeIdleFade()
    {
        _isIdleOpacityApplied = false;

        if (WindowOpacityProfile.ShouldStartIdleTimer(_configService.Current))
        {
            _fadeTimer.Stop();
            _fadeTimer.Start();
        }
        else
        {
            _fadeTimer.Stop();
        }

        ApplyOpacityForCurrentState();
    }

    private void MainWindow_MouseEnter(object? sender, System.Windows.Input.MouseEventArgs e) => ResetIdleFade();

    private void MainWindow_MouseLeave(object? sender, System.Windows.Input.MouseEventArgs e) => ResumeIdleFade();

    private void StartIdleTimerIfNeeded()
    {
        if (!WindowOpacityProfile.ShouldStartIdleTimer(_configService.Current))
        {
            _fadeTimer.Stop();
            return;
        }

        _fadeTimer.Stop();
        _fadeTimer.Start();
    }

    private void FadeTimer_Tick(object? s, EventArgs e)
    {
        _fadeTimer.Stop();
        _isIdleOpacityApplied = true;
        ApplyOpacityForCurrentState(durationMs: 400);
    }

    private void ApplyOpacityForCurrentState(bool animated = true, int durationMs = 150)
    {
        var targetOpacity = GetCurrentTargetOpacity();

        if (!animated)
        {
            BeginAnimation(OpacityProperty, null);
            Opacity = targetOpacity;
            OpacityStateApplied?.Invoke(targetOpacity, 0);
            return;
        }

        BeginAnimation(
            OpacityProperty,
            new DoubleAnimation
            {
                From = Opacity,
                To = targetOpacity,
                Duration = TimeSpan.FromMilliseconds(durationMs)
            });
        OpacityStateApplied?.Invoke(targetOpacity, durationMs);
    }

    private double GetCurrentTargetOpacity()
    {
        var config = _configService.Current;
        return _isIdleOpacityApplied
            ? WindowOpacityProfile.GetIdleOpacity(config)
            : WindowOpacityProfile.GetBaseOpacity(config);
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName is not null
            and not nameof(Models.AppConfig.ActiveOpacityEnabled)
            and not nameof(Models.AppConfig.OpacityActive)
            and not nameof(Models.AppConfig.IdleOpacityEnabled)
            and not nameof(Models.AppConfig.OpacityIdle)
            and not nameof(Models.AppConfig.FadeDelayMs))
        {
            return;
        }

        _fadeTimer.Interval = TimeSpan.FromMilliseconds(_configService.Current.FadeDelayMs);

        if (!WindowOpacityProfile.ShouldStartIdleTimer(_configService.Current))
        {
            _fadeTimer.Stop();
            _isIdleOpacityApplied = false;
        }

        ApplyOpacityForCurrentState();
    }

    private void PlayOpenAnimation()
    {
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, GetCurrentTargetOpacity(), new Duration(TimeSpan.FromMilliseconds(280))));
        OpacityStateApplied?.Invoke(GetCurrentTargetOpacity(), 280);
    }

    private void OnPreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        IInputElement? restoreTarget = e.OldFocus switch
        {
            System.Windows.Controls.Primitives.TextBoxBase tb => tb,
            System.Windows.Controls.PasswordBox pb => pb,
            _ => null
        };
        if (restoreTarget is not UIElement oldEl || !oldEl.IsVisible) return;

        var prevWin = Window.GetWindow(oldEl);
        if (prevWin is null || ReferenceEquals(prevWin, this)) return;

        if (e.NewFocus is not DependencyObject newFocus) return;
        if (!IsWithinKeyboardViewSurface(newFocus)) return;

        e.Handled = true;
        Keyboard.Focus(restoreTarget);
    }

    private bool IsWithinKeyboardViewSurface(DependencyObject? d)
    {
        if (KeyboardViewControl is null || d is null) return false;
        for (; d is not null; d = VisualTreeHelper.GetParent(d))
        {
            if (ReferenceEquals(d, KeyboardViewControl)) return true;
        }
        return false;
    }
}
