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

    private void OnOffSegmentChecked(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.RadioButton { Tag: string tag }) return;
        var separator = tag.IndexOf(':');
        if (separator <= 0 || separator == tag.Length - 1) return;
        var propertyName = tag[..separator];
        var isOn = tag[(separator + 1)..] == "on";
        if (_vm.GetType().GetProperty(propertyName) is { PropertyType: var propertyType, CanWrite: true } property
            && propertyType == typeof(bool))
        {
            property.SetValue(_vm, isOn);
        }
    }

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

        FrameworkElement? primary = tab switch
        {
            _ when ReferenceEquals(tab, AppearanceTab) => AppearanceFirstFocusable,
            _ when ReferenceEquals(tab, InputTab) => InputFirstFocusable,
            _ when ReferenceEquals(tab, BehaviorTab) => BehaviorFirstFocusable,
            _ when ReferenceEquals(tab, A11yTab) => A11yFirstFocusable,
            _ when ReferenceEquals(tab, AiTab) => AiFirstFocusable,
            _ when ReferenceEquals(tab, AdvancedTab) => AdvancedFirstFocusable,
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
