using System.Windows;
using System.Windows.Input;
using WpfRadioButton = System.Windows.Controls.RadioButton;

namespace AltKey.Controls;

public static class SegmentFocusRing
{
    private static bool _lastInputWasMouse;

    public static readonly DependencyProperty TrackWindowProperty =
        DependencyProperty.RegisterAttached("TrackWindow", typeof(bool), typeof(SegmentFocusRing),
            new PropertyMetadata(false, OnTrackWindowChanged));

    public static readonly DependencyProperty TrackCellProperty =
        DependencyProperty.RegisterAttached("TrackCell", typeof(bool), typeof(SegmentFocusRing),
            new PropertyMetadata(false, OnTrackCellChanged));

    public static readonly DependencyProperty ShowRingProperty =
        DependencyProperty.RegisterAttached("ShowRing", typeof(bool), typeof(SegmentFocusRing),
            new PropertyMetadata(false));

    public static bool GetTrackWindow(DependencyObject obj) => (bool)obj.GetValue(TrackWindowProperty);
    public static void SetTrackWindow(DependencyObject obj, bool value) => obj.SetValue(TrackWindowProperty, value);
    public static bool GetTrackCell(DependencyObject obj) => (bool)obj.GetValue(TrackCellProperty);
    public static void SetTrackCell(DependencyObject obj, bool value) => obj.SetValue(TrackCellProperty, value);
    public static bool GetShowRing(DependencyObject obj) => (bool)obj.GetValue(ShowRingProperty);
    public static void SetShowRing(DependencyObject obj, bool value) => obj.SetValue(ShowRingProperty, value);

    private static void OnTrackWindowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Window window || !(bool)e.NewValue)
            return;

        window.PreviewMouseDown += (_, _) => _lastInputWasMouse = true;
        window.PreviewKeyDown += (_, _) => _lastInputWasMouse = false;
    }

    private static void OnTrackCellChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not WpfRadioButton cell)
            return;

        if ((bool)e.OldValue)
        {
            cell.GotKeyboardFocus -= OnCellGotKeyboardFocus;
            cell.LostKeyboardFocus -= OnCellLostKeyboardFocus;
        }

        if (!(bool)e.NewValue)
            return;

        cell.GotKeyboardFocus += OnCellGotKeyboardFocus;
        cell.LostKeyboardFocus += OnCellLostKeyboardFocus;
    }

    private static void OnCellGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is WpfRadioButton cell)
            cell.SetValue(ShowRingProperty, !_lastInputWasMouse);
    }

    private static void OnCellLostKeyboardFocus(object sender, RoutedEventArgs e)
    {
        if (sender is WpfRadioButton cell)
            cell.SetValue(ShowRingProperty, false);
    }
}