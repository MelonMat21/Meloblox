using MeloBlox.Core;
using System.Drawing;

namespace MeloBlox.Tests;

public class AntiAfkTests
{
    [Fact] public void UserBusy_RecentInput_IsBusy() => Assert.True(AntiAfk.UserBusy(lastInputTick: 10_000, nowTick: 12_000, thresholdMs: 5_000));
    [Fact] public void UserBusy_OldInput_IsIdle() => Assert.False(AntiAfk.UserBusy(10_000, 20_000, 5_000));
    [Fact] public void InputStruct_MatchesWindowsSize() => Assert.Equal(IntPtr.Size == 8 ? 40 : 28, AntiAfk.InputSize);
    // GetTickCount wraps every ~49.7 days: last input just before the wrap, now just after
    [Fact] public void UserBusy_TickWraparound_IsBusy() => Assert.True(AntiAfk.UserBusy(uint.MaxValue - 1_000, 1_000, 5_000));

    // a spot picked in one window lands in the same relative place in a window of another size and position
    [Fact]
    public void Spot_RoundTripsAcrossWindowSizes()
    {
        var spot = AntiAfk.SpotIn(new Rectangle(100, 100, 800, 600), new Point(500, 250));
        Assert.Equal(new PointF(0.5f, 0.25f), spot);
        Assert.Equal(new Point(250, 100), AntiAfk.SpotToScreen(new Rectangle(50, 50, 400, 200), spot!.Value));
    }

    [Fact] public void Spot_OutsideWindow_IsNull() => Assert.Null(AntiAfk.SpotIn(new Rectangle(100, 100, 800, 600), new Point(50, 50)));

    [Fact]
    public void QuietNeeded_DropsOnceTheRoundIsLate()
    {
        Assert.Equal(5_000u, AntiAfk.QuietNeededMs(TimeSpan.FromMinutes(10)));
        Assert.Equal(1_000u, AntiAfk.QuietNeededMs(TimeSpan.FromMinutes(18))); // Roblox kicks at 20
    }
}
