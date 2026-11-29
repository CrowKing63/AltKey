using System.Runtime.InteropServices;
using System.Windows;
using WpfClipboard = System.Windows.Clipboard;

namespace AltKey.Services;

public static class ClipboardHelper
{
    private const int CLIPBRD_E_CANT_OPEN  = unchecked((int)0x800401D0);
    private const int CLIPBRD_E_NOT_OPEN   = unchecked((int)0x800401D1);
    private const int CLIPBRD_E_CANT_EMPTY = unchecked((int)0x800401D2);
    private const int CLIPBRD_E_BAD_DATA   = unchecked((int)0x800401D3);

    private const int DefaultMaxRetries = 3;
    private const int InitialDelayMs = 10;

    private static bool IsClipboardError(COMException ex)
    {
        return ex.ErrorCode == CLIPBRD_E_CANT_OPEN
            || ex.ErrorCode == CLIPBRD_E_NOT_OPEN
            || ex.ErrorCode == CLIPBRD_E_CANT_EMPTY
            || ex.ErrorCode == CLIPBRD_E_BAD_DATA;
    }

    public static string? GetTextWithRetry(int maxRetries = DefaultMaxRetries)
    {
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                if (!WpfClipboard.ContainsText()) return null;
                return WpfClipboard.GetText();
            }
            catch (COMException ex) when (IsClipboardError(ex))
            {
                if (attempt < maxRetries - 1)
                    Thread.Sleep(InitialDelayMs << attempt);
            }
        }
        return null;
    }

    public static void SetTextWithRetry(string text, int maxRetries = DefaultMaxRetries)
    {
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                WpfClipboard.SetText(text);
                return;
            }
            catch (COMException ex) when (IsClipboardError(ex))
            {
                if (attempt < maxRetries - 1)
                    Thread.Sleep(InitialDelayMs << attempt);
            }
        }
    }

    public static bool ContainsTextWithRetry(int maxRetries = DefaultMaxRetries)
    {
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                return WpfClipboard.ContainsText();
            }
            catch (COMException ex) when (IsClipboardError(ex))
            {
                if (attempt < maxRetries - 1)
                    Thread.Sleep(InitialDelayMs << attempt);
            }
        }
        return false;
    }

    public static uint GetSequenceNumberWithRetry(int maxRetries = DefaultMaxRetries)
    {
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                return GetClipboardSequenceNumber();
            }
            catch (COMException ex) when (IsClipboardError(ex))
            {
                if (attempt < maxRetries - 1)
                    Thread.Sleep(InitialDelayMs << attempt);
            }
            catch
            {
                return uint.MaxValue;
            }
        }
        return uint.MaxValue;
    }

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();
}
