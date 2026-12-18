using System.Runtime.InteropServices;

namespace MeloBlox.Core;

/// <summary>Hides Roblox windows from the screen and taskbar; the game keeps running. Each hidden window carries a mark,
/// so MeloBlox finds it again even after a crash.</summary>
public static class WindowHider
{
    const string Mark = "MeloBlox.Hidden";
    const int SW_HIDE = 0, SW_SHOWNA = 8, SW_RESTORE = 9;

    public static bool Hide(IntPtr window)
    {
        if (window == IntPtr.Zero || !SetProp(window, Mark, 1)) return false; // no mark, no hiding: it could get lost
        ShowWindow(window, SW_HIDE);
        return true;
    }

    /// <summary>Shows the window without taking focus.</summary>
    public static void Show(IntPtr window)
    {
        RemoveProp(window, Mark);
        ShowWindow(window, SW_SHOWNA);
    }

    public static void BringToFront(IntPtr window)
    {
        if (IsIconic(window)) ShowWindow(window, SW_RESTORE);
        SetForegroundWindow(window);
    }

    public static bool IsHidden(IntPtr window) => IsWindow(window) && !IsWindowVisible(window);

    /// <summary>Shows every window MeloBlox hid, also ones left over from a crash.</summary>
    public static void ShowAll() => EnumWindows((w, _) =>
    {
        if (GetProp(w, Mark) != 0) Show(w);
        return true;
    }, 0);

    delegate bool EnumProc(IntPtr window, IntPtr param);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback, IntPtr param);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr hWnd, string name, IntPtr value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr hWnd, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr hWnd, string name);
}
