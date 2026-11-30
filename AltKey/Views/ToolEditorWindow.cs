using System.Windows;
using System.Windows.Input;

namespace AltKey.Views;

public class ToolEditorWindow : Window
{
    public ToolEditorWindow()
    {
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
    }
}
