using System.Runtime.InteropServices;

namespace MeloBlox.Core;

/// <summary>Keeps Roblox's 20-minute idle kick away by briefly focusing a window and tapping Space.
/// Uses normal Windows input only; never reads or changes Roblox's memory.</summary>
public static class AntiAfk
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(10); // Roblox kicks after 20 idle minutes

    /// <summary>True when the person used mouse/keyboard within <paramref name="thresholdMs"/> (tick counts wrap).</summary>
    public static bool UserBusy(uint lastInputTick, uint nowTick, uint thresholdMs) => unchecked(nowTick - lastInputTick) < thresholdMs;

    public static bool UserBusyNow(uint thresholdMs = 5_000)
    {
        var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        return GetLastInputInfo(ref info) && UserBusy(info.dwTime, (uint)Environment.TickCount, thresholdMs);
    }

    /// <summary>Process id of the window you're using right now (0 if none).</summary>
    public static int ForegroundPid()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        return (int)pid;
    }

    /// <summary>Focuses <paramref name="window"/>, taps Space, then puts the previous window and minimized state back.</summary>
    public static void Nudge(IntPtr window)
    {
        if (window == IntPtr.Zero) return;
        var previous = GetForegroundWindow();
        var wasMinimized = IsIconic(window);
        if (wasMinimized) ShowWindow(window, SW_RESTORE);
        TapKey(VK_MENU); // Windows only lets a background app take focus right after a keypress
        SetForegroundWindow(window);
        Thread.Sleep(150);
        if (GetForegroundWindow() == window) TapKey(VK_SPACE); // never type into some other app
        Thread.Sleep(100);
        if (wasMinimized) ShowWindow(window, SW_MINIMIZE);
        if (previous != IntPtr.Zero && previous != window) SetForegroundWindow(previous);
    }

    /// <summary>Size Windows expects for one INPUT (40 bytes on 64-bit); a wrong size makes SendInput do nothing.</summary>
    public static int InputSize => Marshal.SizeOf<INPUT>();

    static void TapKey(ushort vk)
    {
        var inputs = new[]
        {
            new INPUT { type = INPUT_KEYBOARD, ki = new KEYBDINPUT { wVk = vk } },
            new INPUT { type = INPUT_KEYBOARD, ki = new KEYBDINPUT { wVk = vk, dwFlags = KEYEVENTF_KEYUP } },
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    const int SW_RESTORE = 9, SW_MINIMIZE = 6;
    const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 2;
    const ushort VK_SPACE = 0x20, VK_MENU = 0x12;

    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    // union sized for MOUSEINPUT, the largest member, so cbSize matches what Windows expects
    [StructLayout(LayoutKind.Explicit)] struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEYBDINPUT ki; [FieldOffset(8)] MOUSEPAD pad; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEPAD { int dx, dy; uint data, flags, time; IntPtr extra; }

    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}
