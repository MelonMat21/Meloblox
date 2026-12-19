using MeloBlox.Core;

namespace MeloBlox.Tests;

public class InstanceTrackerTests
{
    static HashSet<int> S(params int[] v) => new(v);

    [Fact] public void FindNewPid_OneNew_ReturnsIt() => Assert.Equal(3, InstanceTracker.FindNewPid(S(1, 2), S(1, 2, 3)));
    [Fact] public void FindNewPid_NoneNew_ReturnsNull() => Assert.Null(InstanceTracker.FindNewPid(S(1), S(1)));
    [Fact] public void FindNewPid_TwoNew_ReturnsNull() => Assert.Null(InstanceTracker.FindNewPid(S(1), S(1, 2, 3)));
    [Fact] public void FindNewPid_Exited_ReturnsNull() => Assert.Null(InstanceTracker.FindNewPid(S(1, 2), S(1)));

    [Fact] public void CpuPercent_OneSecondOnFourCores_Is25() =>
        Assert.Equal(25, InstanceTracker.CpuPercent(TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), 4), 6);
    [Fact] public void CpuPercent_ZeroWall_IsZero() =>
        Assert.Equal(0, InstanceTracker.CpuPercent(TimeSpan.Zero, TimeSpan.FromSeconds(1), TimeSpan.Zero, 4));
    [Fact] public void CpuPercent_NegativeDelta_ClampsToZero() =>
        Assert.Equal(0, InstanceTracker.CpuPercent(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), 4));
    // Low CPU: each window gets its own 2 cores, wrapping around
    [Fact] public void LowCpuMask_SpreadsWindowsOverCores()
    {
        Assert.Equal(0b0011, InstanceTracker.LowCpuMask(0, 8));
        Assert.Equal(0b1100, InstanceTracker.LowCpuMask(1, 8));
        Assert.Equal(0b0011, InstanceTracker.LowCpuMask(4, 8)); // 5th window wraps to the first pair
        Assert.Equal(0b0001, InstanceTracker.LowCpuMask(0, 1)); // single-core PC keeps its only core
        Assert.Equal(0b0100, InstanceTracker.LowCpuMask(1, 3)); // odd core count: last pair is one core
    }

    [Fact] public void CpuPercent_Over100_ClampsTo100() =>
        Assert.Equal(100, InstanceTracker.CpuPercent(TimeSpan.Zero, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1), 4));

    [Fact]
    public void SignInRefused_OnlyWhenThatWindowsLogSaysSo()
    {
        var dir = Directory.CreateTempSubdirectory("meloblox-logs-").FullName;
        try
        {
            var started = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            void Log(string name, int secondsAfter, string text)
            {
                var f = Path.Combine(dir, name);
                File.WriteAllText(f, text);
                File.SetCreationTimeUtc(f, started.AddSeconds(secondsAfter));
            }
            Log("1_Player_A_last.log", 7, "ok\nWebLogin authentication is failed and App is quitting\n");
            Log("3_Player_C_last.log", 120, "Could not resolve host: auth.roblox.com\nWebLogin non-HTTP error\nWebLogin authentication is failed and App is quitting\n");
            Assert.False(InstanceTracker.SignInRefused(started.AddSeconds(115), dir)); // no connection isn't a refusal
            var offline = new WindowLog(started.AddSeconds(115), dir);
            offline.ReadNew();
            Assert.True(offline.NoConnection);
            Assert.False(offline.Refused);
            Log("2_Player_B_last.log", 60, "RenderView destroyed[1] appExiting:true\n"); // closed normally
            Assert.True(InstanceTracker.SignInRefused(started, dir));
            Assert.False(InstanceTracker.SignInRefused(started.AddSeconds(53), dir));
            Assert.False(InstanceTracker.SignInRefused(started, Path.Combine(dir, "missing")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void WindowLog_ReportsEachNewJoinOnce_AndWaitsForWholeLines()
    {
        var dir = Directory.CreateTempSubdirectory("meloblox-logs-").FullName;
        try
        {
            var started = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var log = new WindowLog(started, dir);
            Assert.Null(log.ReadNew()); // no log yet
            var f = Path.Combine(dir, "1_Player_A_last.log");
            static string Join(long user) => $"t [FLog::GameJoinLoadTime] Report game_join_loadtime: placeid:127, join_time:1.3, sid:x, clienttime:1.5, userid:{user}, \n";
            File.WriteAllText(f, "start\n");
            File.SetCreationTimeUtc(f, started.AddSeconds(3));
            Assert.Null(log.ReadNew());
            File.AppendAllText(f, Join(11));
            Assert.Equal((11L, 127L), log.ReadNew());
            Assert.Null(log.ReadNew());
            var line = Join(22);
            File.AppendAllText(f, line[..^5]);
            Assert.Null(log.ReadNew());
            File.AppendAllText(f, line[^5..]);
            Assert.Equal((22L, 127L), log.ReadNew());
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void WindowLog_FollowsJoinsChecksAndDisconnects()
    {
        var dir = Directory.CreateTempSubdirectory("meloblox-logs-").FullName;
        try
        {
            var started = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var f = Path.Combine(dir, "1_Player_A_last.log");
            File.WriteAllText(f, "start\n");
            File.SetCreationTimeUtc(f, started.AddSeconds(3));
            var log = new WindowLog(started, dir);
            WindowState After(string line) { File.AppendAllText(f, line + "\n"); log.ReadNew(); return log.State; }
            static string Check(string what) => $"[FLog::NewWebView2Browser] Webview handles hybrid javascript event {{\"params\":{{\"feature\":\"challenge{what}\",\"data\":{{}}}}}}";
            const string join = "Report game_join_loadtime: placeid:127, join_time:1, userid:11, ";

            Assert.Equal(WindowState.Home, After("[FLog::SingleSurfaceApp] returnToLuaApp: (stage:InitializedLuaApp)."));
            Assert.Equal(WindowState.Joining, After("[FLog::SingleSurfaceApp] launchUGCGame: (stage:LuaApp)."));
            Assert.Equal(WindowState.Joining, After(Check("PageLoaded"))); // may pass by itself
            Assert.Equal(WindowState.Joining, After(Check("Completed")));
            Assert.Equal(WindowState.Verify, After(Check("Displayed")));
            Assert.Equal(WindowState.Joining, After(Check("Completed")));
            Assert.Equal(WindowState.InGame, After(join));
            Assert.Equal(WindowState.Verify, After(Check("Displayed"))); // while playing
            Assert.Equal(WindowState.VerifyFailed, After(Check("Invalidated")));
            Assert.Equal(WindowState.Verify, After(Check("Displayed")));
            Assert.Equal(WindowState.InGame, After(Check("Completed")));
            Assert.Equal(WindowState.Verify, After(Check("Displayed")));
            Assert.Equal(WindowState.Disconnected, After("[DFLog::NetworkClient] Client:Disconnect setting replicator disconnect reason to 278"));
            Assert.Equal("AFK", log.Reason);
            Assert.Equal(WindowState.Disconnected, After(Check("Invalidated"))); // the old check expiring
            Assert.Equal(WindowState.InGame, After(join));
            Assert.Equal(WindowState.Disconnected, After("[FLog::Network] Lost connection with reason : Disconnected from game, possibly due to game joined from another device"));
            Assert.Equal("error 276", log.Reason);
            Assert.False(log.ConnectFailed);
            Assert.Equal(WindowState.InGame, After(join)); // Roblox writes this before it has a connection
            Assert.Equal(WindowState.InGame, After("[DFLog::NetworkClient] Successfully connected to server after falling back from RbxTransport to RakNet. Original connection failure reason: NoResponse: 1 (No Response)"));
            Assert.Equal(WindowState.Disconnected, After("[DFLog::NetworkClient] Failed to connect to server after falling back from RbxTransport to RakNet. Disconnect code: 279. Original connection failure reason: NoResponse: 1 (No Response)"));
            Assert.Equal((true, "279"), (log.ConnectFailed, log.Reason));
            Assert.Equal(WindowState.InGame, After(join)); // Retry worked
            Assert.False(log.ConnectFailed);
            Assert.Equal(WindowState.Home, After("[FLog::SingleSurfaceApp] returnToLuaApp: (stage:UGCGame)."));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void FindHandoff_FindsTheOlderWindowThatTookTheSignIn()
    {
        var dir = Directory.CreateTempSubdirectory("meloblox-logs-").FullName;
        try
        {
            var launched = new DateTime(2026, 12, 18, 11, 3, 35, DateTimeKind.Utc);
            void Log(string name, int seconds, string text)
            {
                var f = Path.Combine(dir, name);
                File.WriteAllText(f, text);
                File.SetCreationTimeUtc(f, launched.AddSeconds(seconds));
            }
            static string SignIn(string time) => $"2026-12-18T{time}Z,18.3,4cfc,6,Warning [DFLog::WebLoginController] Received web login response, length: 1\n";
            const string oldJoin = "Report game_join_loadtime: placeid:5, join_time:1, userid:99, \n";
            Log("1_Player_A_last.log", -19, SignIn("11:03:17.100")); // an earlier launch's own window
            Log("3_Player_C_last.log", 3, "WebPlay NoReload with Tray only!\n"); // the new process that handed off
            Assert.Empty(InstanceTracker.FindHandoffs(launched, dir));

            Log("2_Player_B_last.log", -15, "é tray\n" + oldJoin + SignIn("11:03:38.345"));
            var hit = Assert.Single(InstanceTracker.FindHandoffs(launched, dir));
            Assert.Equal("2_Player_B_last.log", Path.GetFileName(hit.Path));

            var log = new WindowLog(hit.Path, hit.Pos);
            Assert.Null(log.ReadNew()); // what the window did before the hand-off doesn't count
            File.AppendAllText(hit.Path, "Report game_join_loadtime: placeid:127, join_time:1, userid:11, \n");
            Assert.Equal((11L, 127L), log.ReadNew());
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData(WindowState.Verify, 5, true)]
    [InlineData(WindowState.Verify, 9999, true)] // also a check in the middle of a game
    [InlineData(WindowState.Starting, 10, true)]
    [InlineData(WindowState.Joining, 10, true)]
    [InlineData(WindowState.Joining, 91, false)] // stuck: don't block the others
    [InlineData(WindowState.InGame, 10, false)]
    [InlineData(WindowState.Home, 10, false)]
    [InlineData(WindowState.VerifyFailed, 10, false)]
    [InlineData(WindowState.Disconnected, 10, false)]
    public void HoldsQueue_WhileOpeningOrVerifying(WindowState state, int seconds, bool holds) =>
        Assert.Equal(holds, InstanceTracker.HoldsQueue(state, TimeSpan.FromSeconds(seconds)));

    [Fact]
    public async Task WindowLog_WithAProcess_IgnoresAnotherCopysLog()
    {
        var dir = Directory.CreateTempSubdirectory("meloblox-logs-").FullName;
        try
        {
            var started = DateTime.UtcNow;
            var other = Path.Combine(dir, "1_Player_A_last.log"); // e.g. a tray copy that started at the same moment
            File.WriteAllText(other, "Report game_join_loadtime: placeid:5, join_time:1, userid:99, \n");
            var log = new WindowLog(started, dir, 42, f => f.EndsWith("2_Player_B_last.log") ? [42] : [7]);
            async Task<(long, long)?> Read()
            {
                for (var i = 0; i < 100; i++)
                {
                    if (log.ReadNew() is { } join) return join;
                    if (log.Found) return null;
                    await Task.Delay(50);
                }
                return null;
            }
            for (var i = 0; i < 20; i++) { Assert.Null(log.ReadNew()); await Task.Delay(50); }
            Assert.False(log.Found);
            using var mine = new FileStream(Path.Combine(dir, "2_Player_B_last.log"), FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
            mine.Write("WebLogin authentication is failed\nReport game_join_loadtime: placeid:127, join_time:1, userid:11, \n"u8);
            mine.Flush();
            Assert.Equal((11L, 127L), await Read());
            Assert.True(log.Refused);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void WindowLog_CurrentPlace_FollowsTeleports_AndSurvivesABadId()
    {
        var f = Path.GetTempFileName();
        try
        {
            var log = new WindowLog(f, 0);
            long After(string line) { File.AppendAllText(f, line + "\n"); log.ReadNew(); return log.CurrentPlace; }
            static string Join(string place) => $"Report game_join_loadtime: placeid:{place}, join_time:1, userid:11, ";
            Assert.Equal(5, After(Join("5")));
            Assert.Equal(6, After(Join("6"))); // teleported
            Assert.Equal(6, After(Join("99999999999999999999999999"))); // too long for an id
            Assert.Equal(0, After("[FLog::SingleSurfaceApp] returnToLuaApp: (stage:UGCGame)."));
            Assert.Equal(0, After("[FLog::SingleSurfaceApp] launchUGCGame: (stage:LuaApp).")); // not there yet
            Assert.Equal(7, After(Join("7")));
        }
        finally { File.Delete(f); }
    }

    [Fact]
    public async Task WindowLog_WhenWindowsWontSayWhoUsesALog_GoesByTime()
    {
        var dir = Directory.CreateTempSubdirectory("meloblox-logs-").FullName;
        try
        {
            var started = DateTime.UtcNow;
            var mine = Path.Combine(dir, "1_Player_A_last.log");
            File.WriteAllText(mine, "Report game_join_loadtime: placeid:127, join_time:1, userid:11, \n");
            var late = Path.Combine(dir, "2_Player_B_last.log"); // another window's, 30 seconds later
            File.WriteAllText(late, "\n");
            File.SetCreationTimeUtc(late, started.AddSeconds(30));
            async Task<bool> Finds(WindowLog log)
            {
                for (var i = 0; i < 40 && !log.Found; i++) { log.ReadNew(); await Task.Delay(25); }
                return log.Found;
            }
            var blind = new WindowLog(started, dir, 42, _ => null);
            Assert.True(await Finds(blind));
            Assert.Equal(WindowState.InGame, blind.State);
            File.Delete(mine);
            Assert.False(await Finds(new WindowLog(started, dir, 42, _ => null))); // never the other window's
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void FileUsers_ListsWhoHasAFileOpen()
    {
        var path = Path.GetTempFileName();
        try
        {
            Assert.Empty(FileUsers.Pids(path)!);
            using (File.Open(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite)) Assert.Contains(Environment.ProcessId, FileUsers.Pids(path)!);
            Assert.Empty(FileUsers.Pids(path + ".missing")!);
        }
        finally { File.Delete(path); }
    }
}
