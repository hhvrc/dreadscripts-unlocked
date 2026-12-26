#if UNITY_EDITOR_WIN
using System;
using System.Runtime.InteropServices;
using System.Threading;

// Windows-only test helper. Run in an isolated Unity editor.
public static class NativeMenuObserver
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Bounds { public int left, top, right, bottom; }
    delegate bool Visitor(IntPtr handle, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread, Visitor callback, IntPtr data);
    [DllImport("user32.dll")] static extern int GetClassName(IntPtr handle, System.Text.StringBuilder text, int size);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle, out Bounds bounds);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint message, IntPtr arg, IntPtr data);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    public static Bounds ActiveBounds()
    {
        if (!GetWindowRect(GetActiveWindow(), out var active)) throw new Exception("No active editor window");
        return active;
    }

    static volatile bool measured;
    static Bounds bounds;
    // Observe only this Unity GUI thread. Escape cancels its modal popup without global input.
    public static void Begin(bool acceptSingleItem = false)
    {
        uint thread = GetCurrentThreadId();
        measured = false;
        var observer = new Thread(() =>
        {
            for (int i = 0; i < 150 && !measured; i++)
            {
                Thread.Sleep(20);
                EnumThreadWindows(thread, (h, _) =>
                {
                    var name = new System.Text.StringBuilder(128);
                    GetClassName(h, name, name.Capacity);
                    if (name.ToString() != "#32768" || !IsWindowVisible(h)) return true;
                    measured = GetWindowRect(h, out bounds);
                    return false;
                }, IntPtr.Zero);
            }
            if (measured && acceptSingleItem)
            {
                Thread.Sleep(60);
                Key(0x28); // Down
                Key(0x0D); // Enter
            }
            else Key(27);

            void Key(int code)
            {
                PostThreadMessage(thread, 0x100, new IntPtr(code), IntPtr.Zero);
                PostThreadMessage(thread, 0x101, new IntPtr(code), IntPtr.Zero);
            }
        }) { IsBackground = true };
        observer.Start();
    }

    public static Bounds Read()
    {
        if (!measured) throw new Exception("No visible native menu on the test editor thread");
        return bounds;
    }
}
#endif
