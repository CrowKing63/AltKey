using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using AltKey.Services;
using AltKey.ViewModels;
using WpfPoint = System.Windows.Point;

namespace AltKey.Views;

public partial class ScratchPadWindow : AnchoredPanelWindowBase
{
    private readonly ScratchPadViewModel _viewModel;

    public event Action? OnCloseRequested;

    public event Action? OnInputBoxFocused;

    public ScratchPadWindow(ScratchPadViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        Closing += (_, _) => _viewModel.SaveNow();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        App.Services?.GetService<WindowService>()?.SetTopmost(this, true);

        FocusTracker.Register(this);

        if (Owner is MainWindow host)
        {
            host.PreviewMouseDown += Host_PreviewMouseDown;
            Closed += (_, _) => host.PreviewMouseDown -= Host_PreviewMouseDown;
        }
    }

    private void Host_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsInsideSuggestionBar(e.OriginalSource as DependencyObject))
            return;

        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
            new Action(() =>
            {
                if (!IsVisible || Owner is not MainWindow host || !host.IsVisible) return;

                var autoComplete = App.Services?.GetService<AutoCompleteService>();
                var profile = App.Services?.GetService<ProfileService>();
                if (autoComplete is null || profile is null ||
                    !autoComplete.IsScratchPadTarget(profile.ExternalForegroundSequence)) return;

                FocusTextBox();
            }));
    }

    public void FocusTextBox()
    {
        NoteTextBox.Focus();
    }

    public System.Windows.Controls.TextBox InputBox => NoteTextBox;

    private static bool IsInsideSuggestionBar(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is SuggestionBar)
                return true;

            source = source is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private void NoteTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        OnInputBoxFocused?.Invoke();
        App.Services?.GetService<AutoCompleteService>()?.ApplyScratchPadSubmode();
    }



    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        PlayButtonSound();
        OnCloseRequested?.Invoke();
    }

    private void SelectAllButton_Click(object sender, RoutedEventArgs e)
    {
        PlayButtonSound();
        _viewModel.SelectAll(NoteTextBox);
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        PlayButtonSound();
        _viewModel.Clear(NoteTextBox);
    }

    private void CutButton_Click(object sender, RoutedEventArgs e)
    {
        PlayButtonSound();
        _viewModel.Cut(NoteTextBox);
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        PlayButtonSound();
        _viewModel.Copy(NoteTextBox);
    }

    private void PasteButton_Click(object sender, RoutedEventArgs e)
    {
        PlayButtonSound();
        _viewModel.Paste(NoteTextBox);
    }

    private static void PlayButtonSound() => App.Services?.GetService<SoundService>()?.Play();

}
