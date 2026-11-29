using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace PdfEditor.Controls;

/// <summary>
/// Keeps a window inside the usable area (work area) of its screen. The main window opens at 1280×900 centred
/// on the screen with the mouse; on a smaller screen, such as a 1440×900 laptop whose taskbar leaves 852 px, that put
/// the title bar (and its close button) above the top of the screen.
/// </summary>
public static class WindowPlacement
{
    /// <summary>
    /// The window rectangle shrunk to fit <paramref name="workArea"/> if needed and moved so it lies entirely inside it.
    /// A window that already fits is left where it is.
    /// </summary>
    public static Rect Fit(Rect window, Rect workArea)
    {
        double width = Math.Min(window.Width, workArea.Width);
        double height = Math.Min(window.Height, workArea.Height);
        double left = Math.Clamp(window.Left, workArea.Left, workArea.Right - width);
        double top = Math.Clamp(window.Top, workArea.Top, workArea.Bottom - height);
        return new Rect(left, top, width, height);
    }

    /// <summary>Fits a normal (not maximized) window into the work area of the screen it is on.</summary>
    public static void KeepOnScreen(Window window)
    {
        if (window.WindowState != WindowState.Normal) return;
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero || WorkArea(window, hwnd) is not { } work) return;
        var current = new Rect(window.Left, window.Top, window.Width, window.Height);
        if (double.IsNaN(current.Left) || double.IsNaN(current.Top)) return;
        var fitted = Fit(current, work);
        if (fitted == current) return;
        window.Width = fitted.Width;
        window.Height = fitted.Height;
        window.Left = fitted.Left;
        window.Top = fitted.Top;
    }

    /// <summary>The work area (screen minus taskbar) of the window's monitor, in WPF units.</summary>
    private static Rect? WorkArea(Window window, IntPtr hwnd)
    {
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return null;
        var toDip = PresentationSource.FromVisual(window)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        return new Rect(toDip.Transform(new Point(info.Work.Left, info.Work.Top)), toDip.Transform(new Point(info.Work.Right, info.Work.Bottom)));
    }

    private const int MonitorDefaultToNearest = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor; public NativeRect Work; public int Flags; }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
