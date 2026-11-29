using System.Windows.Controls;
using System.Windows.Input;

namespace AltKey.Services;

internal static class ScratchPadImePolicy
{
    public static void ConfigureTextBox(System.Windows.Controls.TextBox textBox, InputMode mode)
    {
        if (!InputMethod.GetIsInputMethodEnabled(textBox))
            InputMethod.SetIsInputMethodEnabled(textBox, true);

        var preferredState = mode == InputMode.VirtualKey
            ? InputMethodState.On
            : InputMethodState.DoNotCare;
        if (InputMethod.GetPreferredImeState(textBox) != preferredState)
            InputMethod.SetPreferredImeState(textBox, preferredState);

        var preferredConversion = mode == InputMode.VirtualKey
            ? ImeConversionModeValues.Native
            : ImeConversionModeValues.DoNotCare;
        if (InputMethod.GetPreferredImeConversionMode(textBox) != preferredConversion)
            InputMethod.SetPreferredImeConversionMode(textBox, preferredConversion);
    }
}
