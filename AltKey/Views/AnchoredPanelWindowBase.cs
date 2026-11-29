using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace AltKey.Views;

public class AnchoredPanelWindowBase : Window
{

    private bool _isDragHandlePressed;
    private System.Windows.Point _dragHandlePressPoint;

    public bool IsDragging { get; set; }

    public void DragHandle_MouseLeftButtonDown(object? sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            CenterWindowHorizontally();
            _isDragHandlePressed = false;
            e.Handled = true;
            return;
        }

        _isDragHandlePressed = true;
        _dragHandlePressPoint = e.GetPosition(this);
    }

    public void DragHandle_MouseMove(object? sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDragHandlePressed) return;

        if (Mouse.LeftButton != MouseButtonState.Pressed)
        {
            _isDragHandlePressed = false;
            return;
        }

        System.Windows.Point currentPos = e.GetPosition(this);
        if (!IsDragging && Math.Abs(currentPos.X - _dragHandlePressPoint.X) > 5)
        {
            IsDragging = true;
            DragMove();
        }
    }

    public void DragHandle_MouseLeftButtonUp(object? sender, MouseButtonEventArgs e)
    {
        _isDragHandlePressed = false;
        IsDragging = false;
    }

    public void DragHandle_LostMouseCapture(object? sender, EventArgs e)
    {
        _isDragHandlePressed = false;
        IsDragging = false;
    }

    protected void CenterWindowHorizontally()
    {
        var workArea = SystemParameters.WorkArea;
        double w = !double.IsNaN(ActualWidth) ? ActualWidth : (Width > 0 ? Width : 1);
        Left = workArea.Left + (workArea.Width - w) / 2;
    }


    public static IntPtr GetForegroundWindow() => GetForegroundWindowP();

    public static bool EnsureForeground(IntPtr target)
    {
        if (target == IntPtr.Zero || !IsWindowP(target)) return false;

        bool setOk = SetForegroundWindowP(target);
        if (!setOk)
            ForceForegroundViaThreadAttach(target);

        var deadline = Environment.TickCount64 + 400;
        while (GetForegroundWindowP() != target && Environment.TickCount64 < deadline)
            Thread.Sleep(10);

        return GetForegroundWindowP() == target;
    }

    public static bool IsOwnProcessWindow(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return false;
        GetWindowThreadProcessId(hwnd, out var pid);
        return pid == (uint)Environment.ProcessId;
    }

    public static bool IsWindowValid(IntPtr hwnd) => hwnd != IntPtr.Zero && IsWindowP(hwnd);

    private static void ForceForegroundViaThreadAttach(IntPtr target)
    {
        GetWindowThreadProcessId(target, out var targetThread);
        var ourThread = GetCurrentThreadId();
        if (targetThread == 0 || targetThread == ourThread) return;

        AttachThreadInputP(ourThread, targetThread, true);
        SetForegroundWindowP(target);
        AttachThreadInputP(ourThread, targetThread, false);
    }

    [DllImport("user32.dll", EntryPoint = "GetForegroundWindow")]
    private static extern IntPtr GetForegroundWindowP();

    [DllImport("user32.dll", EntryPoint = "SetForegroundWindow")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindowP(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", EntryPoint = "IsWindow")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowP(IntPtr hWnd);

    [DllImport("kernel32.dll", EntryPoint = "GetCurrentThreadId")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll", EntryPoint = "AttachThreadInput")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachThreadInputP(uint from, uint to, [MarshalAs(UnmanagedType.Bool)] bool attach);
}
