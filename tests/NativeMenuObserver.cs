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
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, IntPtr process);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint message, IntPtr arg, IntPtr data);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    public static Bounds ActiveBounds()
    {
        if (!GetWindowRect(GetActiveWindow(), out var active)) throw new Exception("No active editor window");
        return active;
    }

    sealed class Observation
    {
        internal volatile bool measured;
        internal Bounds bounds;
    }
    static volatile Observation current;
    // Observe only this Unity GUI thread. Escape cancels its modal popup without global input.
    public static void Begin(bool acceptSingleItem = false)
    {
        uint thread = GetCurrentThreadId();
        var observation = new Observation();
        current = observation;
        var observer = new Thread(() =>
        {
            IntPtr menu = IntPtr.Zero;
            for (int i = 0; i < 150 && !observation.measured; i++)
            {
                Thread.Sleep(20);
                if (current != observation) return;
                EnumThreadWindows(thread, (h, _) =>
                {
                    var name = new System.Text.StringBuilder(128);
                    GetClassName(h, name, name.Capacity);
                    if (name.ToString() != "#32768" || !IsWindowVisible(h)) return true;
                    menu = h;
                    observation.measured = GetWindowRect(h, out observation.bounds);
                    return false;
                }, IntPtr.Zero);
            }
            // A focus change can dismiss the menu before the delayed input.
            // Never send a key to a normal editor window after the menu is gone.
            bool MenuVisible() => current == observation && menu != IntPtr.Zero && IsWindowVisible(menu) &&
                GetWindowThreadProcessId(menu, IntPtr.Zero) == thread;
            if (!MenuVisible()) return;
            if (observation.measured && acceptSingleItem)
            {
                Thread.Sleep(60);
                Key(0x28); // Down
                Key(0x0D); // Enter
            }
            else Key(27);

            void Key(int code)
            {
                if (!MenuVisible()) return;
                PostThreadMessage(thread, 0x100, new IntPtr(code), IntPtr.Zero);
                PostThreadMessage(thread, 0x101, new IntPtr(code), IntPtr.Zero);
            }
        }) { IsBackground = true };
        observer.Start();
    }

    public static Bounds Read()
    {
        var result = current;
        if (result == null || !result.measured) throw new Exception("No visible native menu on the test editor thread");
        return result.bounds;
    }
}
#endif
