using AltKey.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using WpfTextBox = System.Windows.Controls.TextBox;

namespace AltKey.ViewModels;

public partial class ScratchPadViewModel : ObservableObject
{
    private readonly ScratchPadService _service;

    [ObservableProperty]
    private string text = "";

    public ScratchPadViewModel(ScratchPadService service)
    {
        _service = service;
        Text = service.Load();
    }

    partial void OnTextChanged(string value) => _service.ScheduleSave(value);

    public void SaveNow() => _service.SaveNow();


    public void SelectAll(WpfTextBox? textBox) => textBox?.SelectAll();

    public void Clear(WpfTextBox? textBox)
    {
        if (textBox is null) return;
        textBox.Clear();
        textBox.Focus();
    }

    public void Cut(WpfTextBox? textBox) => textBox?.Cut();

    public void Copy(WpfTextBox? textBox) => textBox?.Copy();

    public void Paste(WpfTextBox? textBox)
    {
        if (textBox is null) return;
        string? text = ClipboardHelper.GetTextWithRetry();
        if (text is null) return;

        textBox.SelectedText = text;

        int caretPos = textBox.SelectionStart + textBox.SelectionLength;
        textBox.Select(caretPos, 0);
    }
}
