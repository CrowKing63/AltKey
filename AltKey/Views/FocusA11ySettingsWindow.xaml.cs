using System.Windows;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Views;

public partial class FocusA11ySettingsWindow : Window
{
    public FocusA11ySettingsWindow(SettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        FocusTracker.Register(this);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
