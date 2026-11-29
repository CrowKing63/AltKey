using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AltKey.Services;
using AltKey.ViewModels;

using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AltKey.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _vm;

    public SettingsWindow(SettingsViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;

        Loaded += (_, _) => FocusFirstControlInSelectedTab();

        Activated += (_, _) => _vm.UpdateLocalAiReady();

        FocusTracker.Register(this);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void OnApiBackendRadioChecked(object sender, RoutedEventArgs e)
        => _vm.IsLocalAi = false;

    private void OnLocalBackendRadioChecked(object sender, RoutedEventArgs e)
        => _vm.IsLocalAi = true;

    protected override void OnKeyDown(WpfKeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Close(); return; }
        base.OnKeyDown(e);
    }

    protected override void OnClosed(System.EventArgs e)
    {
        _vm.OnSettingsWindowClosed();
        base.OnClosed(e);
    }

    private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }

    private void SettingsTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, SettingsTabControl))
        {
            return;
        }

        if (e.Source is not System.Windows.Controls.TabControl)
        {
            return;
        }

        FocusFirstControlInSelectedTab();
    }

    private void FocusFirstControlInSelectedTab()
    {
        if (SettingsTabControl?.SelectedItem is not TabItem tab)
        {
            return;
        }

        FrameworkElement? primary = tab.Header?.ToString() switch
        {
            "외형" => AppearanceFirstFocusable,
            "동작" => BehaviorFirstFocusable,
            "보조기능" => A11yFirstFocusable,
            "고급" => AdvancedFirstFocusable,
            _ => null
        };

        if (primary is { IsVisible: true, Focusable: true } && primary.Focus())
        {
            return;
        }

        if (tab.Content is DependencyObject root && root is UIElement element)
        {
            var request = new TraversalRequest(FocusNavigationDirection.First);
            element.MoveFocus(request);
        }
    }
}
