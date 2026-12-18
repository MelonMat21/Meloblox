using System.Runtime.InteropServices;

namespace MeloBlox.Core;

/// <summary>Keeps Roblox's 20-minute idle kick away by briefly focusing a window and tapping Space (or clicking a spot you chose).
/// Uses normal Windows input only; never reads or changes Roblox's memory.</summary>
public static class AntiAfk
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(10); // Roblox kicks after 20 idle minutes

    /// <summary>True when the person used mouse/keyboard within <paramref name="thresholdMs"/> (tick counts wrap).</summary>
    public static bool UserBusy(uint lastInputTick, uint nowTick, uint thresholdMs) => unchecked(nowTick - lastInputTick) < thresholdMs;

    /// <summary>How long the PC must be untouched before a round. A round that is 7 minutes late takes any 1-second pause:
    /// waiting for 5 while you play another window would let the rest be kicked at 20 minutes.</summary>
    public static uint QuietNeededMs(TimeSpan sinceLastRound) => sinceLastRound > Interval + TimeSpan.FromMinutes(7) ? 1_000u : 5_000u;

    public static bool UserBusyNow(uint thresholdMs = 5_000)
    {
        if (GetAsyncKeyState(VK_LBUTTON) < 0) return true; // a long press-and-hold sends no new input, but you're there
        var info = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        return GetLastInputInfo(ref info) && UserBusy(info.dwTime, (uint)Environment.TickCount, thresholdMs);
    }

    /// <summary>Process id of the window you're using right now (0 if none).</summary>
    public static int ForegroundPid()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        return (int)pid;
    }

    /// <summary>Where <paramref name="screen"/> sits inside <paramref name="client"/>, as 0..1 fractions (so it fits any window size); null if outside.</summary>
    public static PointF? SpotIn(Rectangle client, Point screen) =>
        client.Width > 0 && client.Height > 0 && client.Contains(screen)
            ? new PointF((screen.X - client.X) / (float)client.Width, (screen.Y - client.Y) / (float)client.Height) : null;

    /// <summary>The screen point for a spot from <see cref="SpotIn"/> in a window whose client area is <paramref name="client"/>.</summary>
    public static Point SpotToScreen(Rectangle client, PointF spot) =>
        new(client.X + (int)(spot.X * client.Width), client.Y + (int)(spot.Y * client.Height));

    /// <summary>A window's inside area (without title bar), in screen coordinates.</summary>
    public static Rectangle ClientOnScreen(IntPtr window)
    {
        GetClientRect(window, out var r);
        var p = new POINT();
        ClientToScreen(window, ref p);
        return new Rectangle(p.X, p.Y, r.Right, r.Bottom);
    }

    /// <summary>The top-level window under the mouse, its process id, and the mouse position.</summary>
    public static (IntPtr Window, int Pid, Point Cursor) UnderCursor()
    {
        GetCursorPos(out var c);
        var w = GetAncestor(WindowFromPoint(c), GA_ROOT);
        GetWindowThreadProcessId(w, out var pid);
        return (w, (int)pid, new Point(c.X, c.Y));
    }

    /// <summary>Focuses <paramref name="window"/>, taps Space (or clicks <paramref name="spot"/>), then puts the previous window, mouse and minimized or hidden state back.</summary>
    public static async Task NudgeAsync(IntPtr window, PointF? spot = null)
    {
        if (window == IntPtr.Zero) return;
        var previous = GetForegroundWindow();
        var wasHidden = WindowHider.IsHidden(window);
        if (wasHidden) WindowHider.Show(window); // Roblox only takes input in a visible window
        var wasMinimized = IsIconic(window);
        if (wasMinimized) ShowWindow(window, SW_RESTORE);
        TapKey(VK_MENU); // Windows only lets a background app take focus right after a keypress
        SetForegroundWindow(window);
        await Task.Delay(150);
        if (GetForegroundWindow() == window) // never type or click into some other app
        {
            if (spot is not { } s) TapKey(VK_SPACE);
            else if (ClientOnScreen(window) is { Width: > 0, Height: > 0 } area) ClickAt(SpotToScreen(area, s)); // no size: the window is going away
        }
        await Task.Delay(100);
        if (wasMinimized) ShowWindow(window, SW_MINIMIZE);
        if (wasHidden) WindowHider.Hide(window);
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

    static void ClickAt(Point p)
    {
        GetCursorPos(out var back);
        SetCursorPos(p.X, p.Y);
        var inputs = new[]
        {
            new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTDOWN } },
            new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dwFlags = MOUSEEVENTF_LEFTUP } },
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        Thread.Sleep(50);
        SetCursorPos(back.X, back.Y); // put your mouse back where it was
    }

    const int SW_RESTORE = 9, SW_MINIMIZE = 6;
    const uint GA_ROOT = 2, INPUT_MOUSE = 0, MOUSEEVENTF_LEFTDOWN = 0x2, MOUSEEVENTF_LEFTUP = 0x4;
    const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 2;
    const ushort VK_SPACE = 0x20, VK_MENU = 0x12, VK_LBUTTON = 0x01;

    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    // union sized for MOUSEINPUT, the largest member, so cbSize matches what Windows expects
    [StructLayout(LayoutKind.Explicit)] struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEYBDINPUT ki; [FieldOffset(8)] public MOUSEINPUT mi; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
}
