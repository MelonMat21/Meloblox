using System.Web;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public class LauncherTests
{
    const string Prefix = "roblox-player:1+launchmode:play+gameinfo:TICKET+launchtime:1700000000000+placelauncherurl:";

    static string Plu(string uri)
    {
        Assert.StartsWith(Prefix, uri);
        var rest = uri[Prefix.Length..];
        return HttpUtility.UrlDecode(rest[..rest.IndexOf("+browsertrackerid:")]);
    }

    [Fact]
    public void FindPlayer_RegisteredMissing_UsesNewestInstalledVersion()
    {
        var root = Directory.CreateTempSubdirectory("melo-versions-").FullName;
        try
        {
            string Make(string name, DateTime when, bool player)
            {
                var d = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
                if (player) File.WriteAllText(Path.Combine(d, "RobloxPlayerBeta.exe"), "");
                Directory.SetLastWriteTime(d, when);
                return Path.Combine(d, "RobloxPlayerBeta.exe");
            }
            Make("version-old", new DateTime(2026, 7, 1), true);
            var newest = Make("version-new", new DateTime(2026, 12, 1), true);
            Make("version-empty", new DateTime(2026, 12, 15), false); // studio-only folder: no player
            Assert.Equal(newest, Launcher.FindPlayer(Path.Combine(root, "version-deleted", "RobloxPlayerBeta.exe"), root));
            var old = Path.Combine(root, "version-old", "RobloxPlayerBeta.exe");
            Assert.Equal(old, Launcher.FindPlayer(old, root)); // a registered player that exists wins
            Assert.Null(Launcher.FindPlayer(null, Path.Combine(root, "nope")));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void ChoosePlayer_UsesTheAccountsVersion_AndNeverUpdatesOverOpenWindows()
    {
        var root = Directory.CreateTempSubdirectory("melo-versions-").FullName;
        try
        {
            string Make(string name)
            {
                var exe = Path.Combine(Directory.CreateDirectory(Path.Combine(root, name)).FullName, "RobloxPlayerBeta.exe");
                File.WriteAllText(exe, "");
                return exe;
            }
            var a = Make("version-a"); var b = Make("version-b"); // a is the registered one
            Assert.Equal(b, Launcher.ChoosePlayer(a, root, new PlayerVersion("x", "version-b"), robloxOpen: true));
            Assert.Equal(a, Launcher.ChoosePlayer(a, root, null, robloxOpen: false));
            Assert.Throws<HttpRequestException>(() => Launcher.ChoosePlayer(a, root, null, robloxOpen: true)); // a guess could close every window
            var missing = new PlayerVersion("x", "version-c");
            Assert.Equal(a, Launcher.ChoosePlayer(a, root, missing, robloxOpen: false)); // nothing to close: let Roblox install it
            Assert.Throws<UpdateWouldCloseWindowsException>(() => Launcher.ChoosePlayer(a, root, missing, robloxOpen: true));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void WaitBeforeNext_SpacesLaunches()
    {
        var t0 = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
        var gap = TimeSpan.FromSeconds(20);
        Assert.Equal(TimeSpan.Zero, Launcher.WaitBeforeNext(DateTime.MinValue, t0, gap)); // first launch: no wait
        Assert.Equal(TimeSpan.FromSeconds(15), Launcher.WaitBeforeNext(t0, t0.AddSeconds(5), gap));
        Assert.Equal(TimeSpan.Zero, Launcher.WaitBeforeNext(t0, t0.AddSeconds(30), gap));
    }

    [Fact]
    public void MyRobloxUri_OpensAppWithoutAnyTicket()
    {
        var uri = Launcher.MyRobloxUri(1700000000000);
        Assert.Equal("roblox-player:1+launchmode:app+launchtime:1700000000000", uri); // launch time stops Roblox reusing an open window
        Assert.DoesNotContain("gameinfo", uri); // no MeloBlox account is passed
    }

    [Fact]
    public void ExeFromCommand_TakesQuotedPath()
    {
        Assert.Equal(@"C:\R\RobloxPlayerBeta.exe", Launcher.ExeFromCommand("\"C:\\R\\RobloxPlayerBeta.exe\" %1"));
        Assert.Equal(@"C:\R\RobloxPlayerBeta.exe", Launcher.ExeFromCommand(@"C:\R\RobloxPlayerBeta.exe %1"));
        Assert.Null(Launcher.ExeFromCommand(null));
        Assert.Null(Launcher.ExeFromCommand("  "));
    }

    [Fact]
    public void BuildUri_Home_OpensAppWithoutGame()
    {
        var uri = Launcher.BuildUri("TICKET", Launcher.Home, 1700000000000, 1234567890);
        Assert.Equal("roblox-player:1+launchmode:app+gameinfo:TICKET+launchtime:1700000000000+browsertrackerid:1234567890+robloxLocale:en_us+gameLocale:en_us", uri);
    }

    [Fact]
    public void BuildUri_PlainGame()
    {
        var uri = Launcher.BuildUri("TICKET", new LaunchTarget(920587237), 1700000000000, 1234567890);
        var plu = Plu(uri);
        Assert.Contains("request=RequestGame&", plu);
        Assert.Contains("placeId=920587237", plu);
        Assert.EndsWith("+browsertrackerid:1234567890+robloxLocale:en_us+gameLocale:en_us", uri);
        Assert.DoesNotContain(" ", uri);
    }

    [Fact]
    public void BuildUri_Job()
    {
        var plu = Plu(Launcher.BuildUri("TICKET", new LaunchTarget(1, JobId: "0b1c-uuid"), 1700000000000, 1));
        Assert.Contains("request=RequestGameJob", plu);
        Assert.Contains("gameId=0b1c-uuid", plu);
    }

    [Fact]
    public void BuildUri_Private()
    {
        var plu = Plu(Launcher.BuildUri("TICKET", new LaunchTarget(1, LinkCode: "ABC123"), 1700000000000, 1));
        Assert.Contains("request=RequestPrivateGame", plu);
        Assert.Contains("linkCode=ABC123", plu);
    }

    [Fact]
    public void SingletonLock_SecondAcquire_ReportsNotOwned()
    {
        var n = "MeloBloxTest_" + Guid.NewGuid();
        var a = new SingletonLock(n, n + "_e");
        Assert.True(a.TryAcquire());
        Assert.True(a.TryAcquire());
        var b = new SingletonLock(n, n + "_e");
        Assert.False(b.TryAcquire());
        Assert.False(b.Owned);
        a.Dispose();
        Assert.True(b.TryAcquire());
        b.Dispose();
    }

    [Fact]
    public void SingletonLock_HoldsBothNamesAsMutexes()
    {
        // current Roblox opens ROBLOX_singletonEvent as a mutex; an event of that name makes Roblox's own open fail
        var n = "MeloBloxTest_" + Guid.NewGuid();
        using var a = new SingletonLock(n, n + "_e");
        Assert.True(a.TryAcquire());
        Assert.True(Mutex.TryOpenExisting(n, out var m1)); m1!.Dispose();
        Assert.True(Mutex.TryOpenExisting(n + "_e", out var m2)); m2!.Dispose();
    }

    [Fact]
    public void CooldownLeft_CountsDownFromRefusal()
    {
        var refused = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(TimeSpan.FromMinutes(10), Launcher.CooldownLeft(refused, refused.AddMinutes(5)));
        Assert.True(Launcher.CooldownLeft(refused, refused.AddMinutes(16)) <= TimeSpan.Zero);
    }
}
