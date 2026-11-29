using System.Windows;

namespace AltKey.Views;

public partial class CloseToTrayConfirmWindow : Window
{
    public CloseToTrayConfirmWindow()
    {
        InitializeComponent();

        Loaded += (_, _) => CancelButtonElement.Focus();
    }

    public bool DontAskAgain => DontAskAgainCheckBox.IsChecked == true;

    private void HideToTrayButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
