using System.Drawing;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public sealed class StoreTests : IDisposable
{
    private const string Cookie = "_|WARNING:-x";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "meloblox-tests-" + Guid.NewGuid().ToString("N"));
    private string DataPath => Path.Combine(_dir, "sub", "data.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }

    [Fact]
    public void Protect_Unprotect_RoundTrips()
    {
        var p = Store.Protect(Cookie);
        Assert.DoesNotContain(Cookie, p);
        Assert.Equal(Cookie, Store.Unprotect(p));
    }

    [Fact]
    public void Save_Load_RoundTrips()
    {
        var data = new AppData
        {
            Accounts = { new Account(1, "user", "User", Store.Protect(Cookie)) },
            Favorites = { new Favorite(2, "Fav") },
        };
        var store = new Store(DataPath);
        store.Save(data);
        var loaded = store.Load();
        Assert.Equal(data.Accounts, loaded.Accounts);
        Assert.Equal(data.Favorites, loaded.Favorites);
    }

    [Fact]
    public void SettingsAndOpenWindows_AreKept()
    {
        var path = Path.Combine(Directory.CreateTempSubdirectory("meloblox-store-").FullName, "data.json");
        try
        {
            var window = new TrackedInstance(1, 42, "Game", new DateTime(2026, 1, 1, 12, 0, 0, 123, DateTimeKind.Utc), new LaunchTarget(5, LinkCode: "x"));
            new Store(path).Save(new AppData { LowCpu = true, AntiAfk = true, AfkSpot = new PointF(0.25f, 0.5f), AfkSpotPlace = 7, Windows = { window }, ProtectedDiscord = "p", ProtectedBot = "b", DiscordMessage = ulong.MaxValue });
            var back = new Store(path).Load();
            Assert.True(back.LowCpu && back.AntiAfk);
            Assert.Equal(("p", ulong.MaxValue), (back.ProtectedDiscord, back.DiscordMessage));
            Assert.Equal("b", back.ProtectedBot);
            Assert.Equal(new PointF(0.25f, 0.5f), back.AfkSpot);
            Assert.Equal(window, Assert.Single(back.Windows));
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    [Fact]
    public void BrowserTrackerId_IsKept_AndOldFilesLoadWithout()
    {
        var store = new Store(DataPath);
        store.Save(new AppData { Accounts = { new Account(1, "user", "User", "x", BrowserTrackerId: 123456789012) } });
        Assert.Equal(123456789012, store.Load().Accounts.Single().BrowserTrackerId);
        File.WriteAllText(DataPath, """{"Accounts":[{"UserId":1,"Username":"u","DisplayName":"U","ProtectedCookie":"x"}],"Favorites":[]}""");
        Assert.Equal(0, store.Load().Accounts.Single().BrowserTrackerId);
    }

    [Fact]
    public void Load_DropsNullsAndAnOffWindowSpot()
    {
        var store = new Store(DataPath);
        store.Save(new AppData());
        File.WriteAllText(DataPath, """{"Accounts":[null,{"UserId":1,"Username":"u"},{"UserId":1,"Username":"again"}],"Favorites":null,"Windows":[null],"AfkSpot":{"X":3,"Y":0.5},"AfkSpotPlace":7}""");
        var d = store.Load();
        Assert.Equal(new Account(1, "u", "u", ""), Assert.Single(d.Accounts));
        Assert.ThrowsAny<System.Security.Cryptography.CryptographicException>(() => Store.Unprotect("")); // MeloBlox shows this as "Sign in again"
        Assert.Empty(d.Favorites);
        Assert.Empty(d.Windows);
        Assert.Null(d.AfkSpot);
    }

    [Fact]
    public void Load_MissingFile_ReturnsEmpty()
    {
        var loaded = new Store(DataPath).Load();
        Assert.Empty(loaded.Accounts);
        Assert.Empty(loaded.Favorites);
    }

    [Fact]
    public void Load_CorruptFile_ThrowsAndLeavesFileUntouched()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DataPath)!);
        File.WriteAllText(DataPath, "{not json");
        var before = File.ReadAllBytes(DataPath);
        Assert.Throws<StoreCorruptException>(() => new Store(DataPath).Load());
        Assert.Equal(before, File.ReadAllBytes(DataPath));
    }

    [Fact]
    public void Save_FileOnDisk_HasNoPlainCookie()
    {
        var data = new AppData { Accounts = { new Account(1, "user", "User", Store.Protect(Cookie)) } };
        new Store(DataPath).Save(data);
        Assert.DoesNotContain(Cookie, File.ReadAllText(DataPath));
    }
}
