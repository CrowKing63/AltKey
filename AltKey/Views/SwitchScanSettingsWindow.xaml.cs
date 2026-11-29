using System.Windows;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Views;

public partial class SwitchScanSettingsWindow : Window
{
    public SwitchScanSettingsWindow(SettingsViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        FocusTracker.Register(this);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
