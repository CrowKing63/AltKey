using System.Windows;
using System.Windows.Input;
using AltKey.Views;

namespace AltKey.Tools;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Loaded += (_, _) => LayoutEditorButton.Focus();

        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnOpenLayoutEditor(object sender, RoutedEventArgs e)
    {
        OpenLayoutEditorWindow(attachOwner: true);
    }

    private void OpenLayoutEditorWindow(bool attachOwner)
    {
        var window = ToolWindowRegistry.GetOrCreate("layout", null, attachOwner ? this : null);
        window.Show();
        window.Activate();
    }

    private void OnOpenUserDictionaryEditor(object sender, RoutedEventArgs e)
    {
        OpenUserDictionaryEditorWindow(attachOwner: true);
    }

    private void OpenUserDictionaryEditorWindow(bool attachOwner)
    {
        var window = ToolWindowRegistry.GetOrCreate("dictionary", null, attachOwner ? this : null);
        window.Show();
        window.Activate();
    }

    private void OnOpenProfileMappingEditor(object sender, RoutedEventArgs e)
    {
        OpenProfileMappingEditorWindow(attachOwner: true);
    }

    private void OpenProfileMappingEditorWindow(bool attachOwner)
    {
        var window = ToolWindowRegistry.GetOrCreate("profile", null, attachOwner ? this : null);
        window.Show();
        window.Activate();
    }

    private void OnOpenAiPromptEditor(object sender, RoutedEventArgs e)
    {
        OpenAiPromptEditorWindow(attachOwner: true);
    }

    private void OpenAiPromptEditorWindow(bool attachOwner)
    {
        var window = ToolWindowRegistry.GetOrCreate("ai-prompt", null, attachOwner ? this : null);
        window.Show();
        window.Activate();
    }

    private void OnOpenHeaderShortcutEditor(object sender, RoutedEventArgs e)
    {
        OpenHeaderShortcutEditorWindow(attachOwner: true, headerButtonId: null, createNew: true);
    }

    private void OpenHeaderShortcutEditorWindow(bool attachOwner, string? headerButtonId, bool createNew)
    {
        var extraArgs = BuildHeaderShortcutExtraArgs(headerButtonId, createNew);
        var window = ToolWindowRegistry.GetOrCreate("header-shortcut", extraArgs, attachOwner ? this : null);
        window.Show();
        window.Activate();
    }

    private static string? BuildHeaderShortcutExtraArgs(string? headerButtonId, bool createNew)
    {
        if (headerButtonId is null && !createNew)
        {
            return null;
        }

        var parts = new List<string>();
        if (headerButtonId is not null) parts.Add($"--header-button-id {headerButtonId}");
        if (createNew) parts.Add("--header-button-mode create");
        return string.Join(" ", parts);
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
        {
            return;
        }

        e.Handled = true;
        Close();
    }
}
