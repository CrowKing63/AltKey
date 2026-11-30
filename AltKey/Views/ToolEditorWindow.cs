using System.Windows;
using System.Windows.Input;

namespace AltKey.Views;

public class ToolEditorWindow : Window
{
    public ToolEditorWindow()
    {
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
    }
}
