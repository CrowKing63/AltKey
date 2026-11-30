using System.Windows;
using System.Windows.Input;
using AltKey.Services;
using AltKey.ViewModels;

using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace AltKey.Views;

public partial class UserDictionaryEditorWindow : ToolEditorWindow
{
    private readonly UserDictionaryEditorViewModel _vm;

    public UserDictionaryEditorWindow(UserDictionaryEditorViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        _vm.OnLoaded();
        FocusTracker.Register(this);
    }

    protected override void OnKeyDown(WpfKeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Close(); return; }
        base.OnKeyDown(e);
    }

    protected override void OnClosed(System.EventArgs e)
    {
        _vm.OnClosing();
        base.OnClosed(e);
    }
}