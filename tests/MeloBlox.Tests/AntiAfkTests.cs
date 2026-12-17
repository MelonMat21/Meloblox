using MeloBlox.Core;

namespace MeloBlox.Tests;

public class AntiAfkTests
{
    [Fact] public void UserBusy_RecentInput_IsBusy() => Assert.True(AntiAfk.UserBusy(lastInputTick: 10_000, nowTick: 12_000, thresholdMs: 5_000));
    [Fact] public void UserBusy_OldInput_IsIdle() => Assert.False(AntiAfk.UserBusy(10_000, 20_000, 5_000));
    [Fact] public void InputStruct_MatchesWindowsSize() => Assert.Equal(IntPtr.Size == 8 ? 40 : 28, AntiAfk.InputSize);
    // GetTickCount wraps every ~49.7 days: last input just before the wrap, now just after
    [Fact] public void UserBusy_TickWraparound_IsBusy() => Assert.True(AntiAfk.UserBusy(uint.MaxValue - 1_000, 1_000, 5_000));
}
