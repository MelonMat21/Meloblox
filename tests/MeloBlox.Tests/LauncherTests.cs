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
}
