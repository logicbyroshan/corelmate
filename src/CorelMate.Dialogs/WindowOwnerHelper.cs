using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace CorelMate.Dialogs;

internal static class WindowOwnerHelper
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    public static void AttachAndCenter(Window window, long ownerHwndValue)
    {
        var ownerPtr = ownerHwndValue > 0 ? new IntPtr(ownerHwndValue) : IntPtr.Zero;
        var hasValidOwner = ownerPtr != IntPtr.Zero && IsWindow(ownerPtr);

        if (hasValidOwner)
        {
            var helper = new WindowInteropHelper(window);
            helper.Owner = ownerPtr;
        }

        window.Loaded += (_, _) =>
        {
            if (hasValidOwner && GetWindowRect(ownerPtr, out var rect))
            {
                var source = PresentationSource.FromVisual(window);
                var dpiScaleX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                var dpiScaleY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

                var ownerLeft = rect.Left / dpiScaleX;
                var ownerTop = rect.Top / dpiScaleY;
                var ownerWidth = (rect.Right - rect.Left) / dpiScaleX;
                var ownerHeight = (rect.Bottom - rect.Top) / dpiScaleY;

                var targetLeft = ownerLeft + (ownerWidth - window.ActualWidth) / 2.0;
                var targetTop = ownerTop + (ownerHeight - window.ActualHeight) / 2.0;

                // Keep dialog inside virtual screen bounds
                var workLeft = SystemParameters.VirtualScreenLeft;
                var workTop = SystemParameters.VirtualScreenTop;
                var workRight = workLeft + SystemParameters.VirtualScreenWidth;
                var workBottom = workTop + SystemParameters.VirtualScreenHeight;

                window.Left = Math.Max(workLeft + 16, Math.Min(targetLeft, workRight - window.ActualWidth - 16));
                window.Top = Math.Max(workTop + 16, Math.Min(targetTop, workBottom - window.ActualHeight - 16));
            }
            else
            {
                var workArea = SystemParameters.WorkArea;
                window.Left = workArea.Left + (workArea.Width - window.ActualWidth) / 2.0;
                window.Top = workArea.Top + (workArea.Height - window.ActualHeight) / 2.0;
            }

            window.Activate();
            var myHwnd = new WindowInteropHelper(window).Handle;
            if (myHwnd != IntPtr.Zero)
            {
                SetForegroundWindow(myHwnd);
            }
        };
    }
}
