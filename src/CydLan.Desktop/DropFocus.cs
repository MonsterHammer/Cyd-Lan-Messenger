using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace CydLan.Desktop;

/// <summary>
/// After a file is dragged in from Explorer, Windows keeps Explorer as the foreground window, so Enter
/// would open the file there. This makes the drop target window active and focuses its composer.
/// </summary>
internal static class DropFocus
{
    public static void Activate(Window window, IInputElement composer)
    {
        // Run after the drag loop ends so the drag source cannot take activation back.
        window.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero && GetForegroundWindow() != handle)
            {
                uint foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
                uint ownThread = GetCurrentThreadId();
                bool attached = foregroundThread != 0 && foregroundThread != ownThread && AttachThreadInput(ownThread, foregroundThread, true);
                try
                {
                    BringWindowToTop(handle);
                    SetForegroundWindow(handle);
                }
                finally { if (attached) AttachThreadInput(ownThread, foregroundThread, false); }
            }
            window.Activate();
            composer.Focus();
            System.Windows.Input.Keyboard.Focus(composer);
        });
    }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, IntPtr processId);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
}
