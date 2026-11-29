using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation.Peers;
using AltKey.Models;
using AltKey.Services;
using AltKey.ViewModels;
using WpfButtonBase = System.Windows.Controls.Primitives.ButtonBase;
using WpfMouseEventArgs = System.Windows.Input.MouseEventArgs;
using WpfPoint = System.Windows.Point;
using WpfRect = System.Windows.Shapes.Rectangle;

namespace AltKey.Views;

public partial class KeyboardView : System.Windows.Controls.UserControl
{
    private bool _isCollapsed = false;
    private KeyboardWindowPlacement.VerticalAnchor _verticalAnchor = KeyboardWindowPlacement.VerticalAnchor.Freeform;
    private double _verticalAnchorGap;

    public bool IsCollapsed => _isCollapsed;
    private bool _autoCompleteBarAdded = false;

    private ConfigService? _configService;
    private bool _isDragHandlePressed;
    private WpfPoint _dragHandlePressPoint;
    
    private const double CollapsedWindowHeight = 28.0;

    public KeyboardView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } window)
        {
            _configService = App.Services.GetRequiredService<ConfigService>();
            _configService.ConfigChanged += OnConfigChanged;

            ApplySuggestionBarHeight();
            ApplyScale();
            RefreshVerticalAnchor(window);

            window.SizeChanged += OnWindowSizeChanged;

            if (DataContext is MainViewModel mainVm)
            {
                mainVm.Keyboard.LiveRegionChanged += AnnounceLiveRegion;

                mainVm.Keyboard.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName is nameof(KeyboardViewModel.MaxRowUnits)
                                       or nameof(KeyboardViewModel.MaxRowCount)
                                       or nameof(KeyboardViewModel.RowCount)
                                       or nameof(KeyboardViewModel.TotalRowUnits))
                    {
                        Dispatcher.InvokeAsync(() => ApplyScale());
                    }
                };

                mainVm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainViewModel.IsAiProcessing))
                        Dispatcher.InvokeAsync(() =>
                        {
                            if (mainVm.IsAiProcessing)
                            {
                                StartAiBlink();
                                StartAiBlinkButton();
                            }
                            else
                            {
                                StopAiBlink();
                                StopAiBlinkButton();
                            }
                        });
                };
            }
        }
    }

    private Storyboard? _aiBlinkStoryboard;

    private void StartAiBlink()
    {
        if (_aiBlinkStoryboard is not null || AiBlinkLabel is null) return;
        StopTitleClickBlink();
        var anim = CreateOpacityBlinkAnimation(RepeatBehavior.Forever);
        Storyboard.SetTarget(anim, AiBlinkLabel);
        Storyboard.SetTargetProperty(anim, new PropertyPath(UIElement.OpacityProperty));
        _aiBlinkStoryboard = new Storyboard();
        _aiBlinkStoryboard.Children.Add(anim);
        _aiBlinkStoryboard.Begin();
    }

    private void StopAiBlink()
    {
        _aiBlinkStoryboard?.Stop();
        _aiBlinkStoryboard = null;
        if (AiBlinkLabel is not null) AiBlinkLabel.Opacity = 1.0;
    }

    private static DoubleAnimation CreateOpacityBlinkAnimation(RepeatBehavior repeat) =>
        new(1.0, 0.3, TimeSpan.FromSeconds(0.4))
        {
            AutoReverse = true,
            RepeatBehavior = repeat
        };

    private Storyboard? _titleClickBlinkStoryboard;

    private void TitleLabel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        App.Services?.GetService<SoundService>()?.Play();

        if (_aiBlinkStoryboard is not null || AiBlinkLabel is null) return;

        var anim = CreateOpacityBlinkAnimation(new RepeatBehavior(4));
        Storyboard.SetTarget(anim, AiBlinkLabel);
        Storyboard.SetTargetProperty(anim, new PropertyPath(UIElement.OpacityProperty));
        var sb = new Storyboard();
        sb.Children.Add(anim);
        sb.Completed += (_, _) => _titleClickBlinkStoryboard = null;
        _titleClickBlinkStoryboard = sb;
        sb.Begin();

        e.Handled = true;
    }

    private void StopTitleClickBlink()
    {
        if (_titleClickBlinkStoryboard is null) return;
        _titleClickBlinkStoryboard.Stop();
        _titleClickBlinkStoryboard = null;
        AiBlinkLabel.Opacity = 1.0;
    }

    private Storyboard? _aiButtonBlinkStoryboard;

    private void StartAiBlinkButton()
    {
        if (_aiButtonBlinkStoryboard is not null) return;
        var btn = FindAiButton();
        if (btn is null) return;
        var anim = new DoubleAnimation(1.0, 0.1, TimeSpan.FromSeconds(0.4))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(anim, btn);
        Storyboard.SetTargetProperty(anim, new PropertyPath(UIElement.OpacityProperty));
        _aiButtonBlinkStoryboard = new Storyboard();
        _aiButtonBlinkStoryboard.Children.Add(anim);
        _aiButtonBlinkStoryboard.Begin();
    }

    private void StopAiBlinkButton()
    {
        _aiButtonBlinkStoryboard?.Stop();
        _aiButtonBlinkStoryboard = null;
        if (FindAiButton() is { } btn) btn.Opacity = 1.0;
    }

    private System.Windows.Controls.Button? FindAiButton() => FindAiButtonInTree(this);

    private static System.Windows.Controls.Button? FindAiButtonInTree(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is System.Windows.Controls.Button btn && (btn.DataContext as HeaderButtonVm)?.IsAiButton == true)
                return btn;
            var found = FindAiButtonInTree(child);
            if (found is not null) return found;
        }
        return null;
    }

    private void ApplySuggestionBarHeight()
    {
        if (DataContext is not MainViewModel vm) return;

        var wantBar = _configService?.Current.AutoCompleteEnabled == true;
        _autoCompleteBarAdded = wantBar;
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName is null
            or nameof(AppConfig.AutoCompleteEnabled)
            or nameof(AppConfig.KeyFontScalePercent)
            or "Window.Scale")
        {
            Dispatcher.InvokeAsync(() =>
            {
                ApplySuggestionBarHeight();
                ApplyScale();
            });
        }
    }

    private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        => UpdateKeyUnit(e.NewSize.Width);

    private void KeyboardBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.CloseAnchoredPanels();
    }

    private void KeyboardBorder_SizeChanged(object sender, SizeChangedEventArgs e)
        => UpdateKeyUnit(Window.GetWindow(this)?.Width ?? ActualWidth);


    private const double MinKeyUnit = 28.0;
    private const double MaxKeyUnit = 80.0;

    private const double KbHorizontalPad = 12.0;
    private const double KbVerticalPad   = 8.0;

    private const double KeyMargin       = 4.0;

    private const double BaseKeyUnit  = 50.0;

    private const double HeaderHeight = 28.0;
    private const double SuggestionChipHeightRatio = 0.62;
    private const double EdgeDockMargin = 8.0;

    private const int    MinScale     = 60;
    private const int    MaxScale     = 200;

    private const double AbsMinWindowWidth  = 400.0;
    private const double AbsMinWindowHeight = 180.0;

    private void UpdateKeyUnit(double windowWidth)
    {
        if (DataContext is not MainViewModel vm) return;

        double units  = Math.Max(1, vm.Keyboard.MaxRowUnits);
        double wKeys  = Math.Max(1, vm.Keyboard.MaxRowCount);
        double rows   = Math.Max(1, vm.Keyboard.RowCount);
        double rowUnits = Math.Max(1, vm.Keyboard.TotalRowUnits);

        double availW = windowWidth - KbHorizontalPad;
        double availH = KeyboardBorder.ActualHeight - KbVerticalPad;

        if (availH < 1) return;

        double kW = (availW - wKeys * KeyMargin) / units;
        double kH = (availH - rows * KeyMargin) / rowUnits;

        vm.Keyboard.KeyUnit = Math.Max(MinKeyUnit, Math.Min(MaxKeyUnit, Math.Min(kW, kH)));
    }

    private (double Width, double Height) ComputeBaseSize()
    {
        if (DataContext is not MainViewModel vm)
            return (900.0, 320.0);

        double units  = Math.Max(1, vm.Keyboard.MaxRowUnits);
        double wKeys  = Math.Max(1, vm.Keyboard.MaxRowCount);
        double rows   = Math.Max(1, vm.Keyboard.RowCount);
        double rowUnits = Math.Max(1, vm.Keyboard.TotalRowUnits);

        double baseW = units * BaseKeyUnit
                     + wKeys * KeyMargin
                     + KbHorizontalPad;

        double keyboardH = rowUnits * BaseKeyUnit
                         + rows * KeyMargin
                         + KbVerticalPad;

        double barH = _autoCompleteBarAdded ? ComputeSuggestionBarHeight(BaseKeyUnit) : 0;

        double baseH = HeaderHeight + barH + keyboardH;

        return (
            Math.Max(baseW, AbsMinWindowWidth),
            Math.Max(baseH, AbsMinWindowHeight)
        );
    }

    public void ApplyScale()
    {
        if (Window.GetWindow(this) is not { } window) return;

        var scale = _configService?.Current.Window.Scale ?? 100;
        scale = Math.Clamp(scale, MinScale, MaxScale);

        var (baseW, baseH) = ComputeBaseSize();
        double targetWidth = baseW * scale / 100.0;
        double targetHeight = _isCollapsed
            ? CollapsedWindowHeight
            : baseH * scale / 100.0;

        window.Width = targetWidth;
        ApplyWindowHeight(window, targetHeight);
    }

    public double GetPersistedTopForExpandedLaunch()
    {
        if (Window.GetWindow(this) is not { } window)
            return 0;

        double currentHeight = GetCurrentWindowHeight(window);
        double expandedHeight = GetExpandedWindowHeight();
        return KeyboardWindowPlacement.ComputePersistedTopForExpandedLaunch(
            window.Top,
            currentHeight,
            expandedHeight,
            SystemParameters.WorkArea,
            _verticalAnchor,
            _isCollapsed,
            GetAnchorGapOverride());
    }

    private double ComputeSuggestionBarHeight(double keyUnit)
    {
        double scaledFontSize = 13.0 * (_configService?.Current.KeyFontScalePercent ?? 100) / 100.0;
        double fontAwareChipHeight = scaledFontSize + 10.0;
        double chipHeight = Math.Max(fontAwareChipHeight, keyUnit * SuggestionChipHeightRatio);
        return chipHeight + 6.0;
    }

    private double GetExpandedWindowHeight()
    {
        var scale = _configService?.Current.Window.Scale ?? 100;
        scale = Math.Clamp(scale, MinScale, MaxScale);
        var (_, baseH) = ComputeBaseSize();
        return baseH * scale / 100.0;
    }

    private void HeaderBlankArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if (IsHeaderInteractiveElement(e.OriginalSource as DependencyObject)) return;

        ToggleCollapsedState();
        e.Handled = true;
    }

    private void DragHandle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not UIElement dragHandle) return;

        if (e.ClickCount == 2)
        {
            CenterWindowHorizontally();
            dragHandle.ReleaseMouseCapture();
            _isDragHandlePressed = false;
            e.Handled = true;
            return;
        }

        _isDragHandlePressed = true;
        _dragHandlePressPoint = e.GetPosition(this);
        dragHandle.CaptureMouse();
        e.Handled = true;
    }

    private void CenterWindowHorizontally()
    {
        if (Window.GetWindow(this) is not { } window) return;
        var workArea = System.Windows.SystemParameters.WorkArea;
        window.Left = workArea.Left + (workArea.Width - window.ActualWidth) / 2;
    }

    private void DragHandle_MouseMove(object sender, WpfMouseEventArgs e)
    {
        if (!_isDragHandlePressed || e.LeftButton != MouseButtonState.Pressed) return;
        if (sender is not UIElement dragHandle) return;
        if (Window.GetWindow(this) is not { } window) return;

        var currentPoint = e.GetPosition(this);
        var movedX = Math.Abs(currentPoint.X - _dragHandlePressPoint.X);
        var movedY = Math.Abs(currentPoint.Y - _dragHandlePressPoint.Y);

        if (movedX < SystemParameters.MinimumHorizontalDragDistance
            && movedY < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _isDragHandlePressed = false;
        dragHandle.ReleaseMouseCapture();
        window.DragMove();
        RefreshVerticalAnchor(window);
    }

    private void DragHandle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is UIElement dragHandle && dragHandle.IsMouseCaptured)
        {
            dragHandle.ReleaseMouseCapture();
        }

        _isDragHandlePressed = false;
    }

    private void DragHandle_LostMouseCapture(object sender, WpfMouseEventArgs e)
    {
        _isDragHandlePressed = false;
    }

    private void HeaderBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsHeaderInteractiveElement(e.OriginalSource as DependencyObject)) return;
        App.Services?.GetService<SoundService>()?.Play();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Window.GetWindow(this)?.Close();
    }

    private void CollapseButton_Click(object sender, RoutedEventArgs e)
        => ToggleCollapsedState();

    private void ToggleCollapsedState()
    {
        var window = Window.GetWindow(this);
        if (window is null) return;

        if (!_isCollapsed)
        {
            ApplyWindowHeight(window, CollapsedWindowHeight, animate: true);
            if (FindName("CollapseIcon") is TextBlock collapseIcon)
                collapseIcon.Text = "▼";
            _isCollapsed = true;
        }
        else
        {
            _isCollapsed = false;
            ApplyScale();
            if (FindName("CollapseIcon") is TextBlock collapseIcon)
                collapseIcon.Text = "▲";
        }
    }

    private static bool IsHeaderInteractiveElement(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is WpfButtonBase)
            {
                return true;
            }

            source = source is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private static void CaptureAndClearHeightAnimation(Window window)
    {
        var current = window.ActualHeight > 0 ? window.ActualHeight : window.Height;
        window.BeginAnimation(Window.HeightProperty, null);
        window.Height = current;
    }

    private static void CaptureAndClearTopAnimation(Window window)
    {
        var current = window.Top;
        window.BeginAnimation(Window.TopProperty, null);
        window.Top = current;
    }

    private void RefreshVerticalAnchor(Window window)
    {
        double currentHeight = GetCurrentWindowHeight(window);
        var workArea = SystemParameters.WorkArea;
        _verticalAnchor = KeyboardWindowPlacement.DetectVerticalAnchor(
            window.Top,
            currentHeight,
            workArea);

        _verticalAnchorGap = _verticalAnchor switch
        {
            KeyboardWindowPlacement.VerticalAnchor.Bottom => Math.Max(0, workArea.Bottom - (window.Top + currentHeight)),
            KeyboardWindowPlacement.VerticalAnchor.Top => Math.Max(0, window.Top - workArea.Top),
            _ => 0
        };
    }

    private static double GetCurrentWindowHeight(Window window)
    {
        return window.ActualHeight > 0
            ? window.ActualHeight
            : window.Height;
    }

    private void ApplyWindowHeight(Window window, double targetHeight, bool animate = false)
    {
        double currentHeight = GetCurrentWindowHeight(window);
        double targetTop = KeyboardWindowPlacement.ComputeAnchoredTop(
            window.Top,
            currentHeight,
            targetHeight,
            SystemParameters.WorkArea,
            _verticalAnchor,
            GetAnchorGapOverride());

        if (animate)
        {
            AnimateWindowHeight(window, targetTop, targetHeight);
            return;
        }

        CaptureAndClearHeightAnimation(window);
        window.Top = targetTop;
        window.Height = targetHeight;
    }

    private double? GetAnchorGapOverride()
    {
        return _verticalAnchor switch
        {
            KeyboardWindowPlacement.VerticalAnchor.Top or KeyboardWindowPlacement.VerticalAnchor.Bottom => _verticalAnchorGap,
            _ => null
        };
    }

    private void AnimateWindowHeight(Window window, double targetTop, double targetHeight)
    {
        bool reduceMotion = !SystemParameters.ClientAreaAnimation
            || (_configService?.Current.ReducedMotionEnabled == true);

        if (reduceMotion)
        {
            CaptureAndClearTopAnimation(window);
            CaptureAndClearHeightAnimation(window);
            window.Top = targetTop;
            window.Height = targetHeight;
            return;
        }

        CaptureAndClearTopAnimation(window);
        CaptureAndClearHeightAnimation(window);

        var topFrom = window.Top;
        var from = window.Height;
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(150);

        var topAnim = new DoubleAnimation(topFrom, targetTop, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop
        };

        var heightAnim = new DoubleAnimation(from, targetHeight, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop
        };

        heightAnim.Completed += (_, _) =>
        {
            window.BeginAnimation(Window.TopProperty, null);
            window.BeginAnimation(Window.HeightProperty, null);
            window.Top = targetTop;
            window.Height = targetHeight;
        };

        window.BeginAnimation(Window.TopProperty, topAnim);
        window.BeginAnimation(Window.HeightProperty, heightAnim);
    }

    private void EdgeLeftBtn_Click(object sender, RoutedEventArgs e)  => MoveToScreenEdge("Left");
    private void EdgeRightBtn_Click(object sender, RoutedEventArgs e) => MoveToScreenEdge("Right");
    private void EdgeUpBtn_Click(object sender, RoutedEventArgs e)    => MoveToScreenEdge("Up");
    private void EdgeDownBtn_Click(object sender, RoutedEventArgs e)  => MoveToScreenEdge("Down");

    private void MoveToScreenEdge(string direction)
    {
        var window = Window.GetWindow(this);
        if (window is null) return;

        var screen = System.Windows.SystemParameters.WorkArea;
        switch (direction)
        {
            case "Left":  window.Left = screen.Left + EdgeDockMargin; break;
            case "Right": window.Left = screen.Right - window.Width - EdgeDockMargin; break;
            case "Up":
                _verticalAnchor = KeyboardWindowPlacement.VerticalAnchor.Top;
                _verticalAnchorGap = EdgeDockMargin;
                window.Top = screen.Top + EdgeDockMargin;
                break;
            case "Down":
                _verticalAnchor = KeyboardWindowPlacement.VerticalAnchor.Bottom;
                _verticalAnchorGap = EdgeDockMargin;
                window.Top = screen.Bottom - window.Height - EdgeDockMargin;
                break;
        }
    }

    private void DragHandle_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (DragPill is not WpfRect pill) return;
        bool reduceMotion = !SystemParameters.ClientAreaAnimation
            || (_configService?.Current.ReducedMotionEnabled == true);
        if (reduceMotion)
        {
            pill.BeginAnimation(UIElement.OpacityProperty, null);
            pill.Opacity = 0.55;
            return;
        }
        pill.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0.55, TimeSpan.FromMilliseconds(120)));
    }

    private void DragHandle_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (DragPill is not WpfRect pill) return;
        bool reduceMotion = !SystemParameters.ClientAreaAnimation
            || (_configService?.Current.ReducedMotionEnabled == true);
        if (reduceMotion)
        {
            pill.BeginAnimation(UIElement.OpacityProperty, null);
            pill.Opacity = 0.25;
            return;
        }
        pill.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0.25, TimeSpan.FromMilliseconds(150)));
    }

    private void AnnounceLiveRegion()
    {
        Dispatcher.InvokeAsync(() =>
        {
            var peer = FrameworkElementAutomationPeer.FromElement(ModeAnnouncer)
                       ?? new FrameworkElementAutomationPeer(ModeAnnouncer);
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        });
    }
}
