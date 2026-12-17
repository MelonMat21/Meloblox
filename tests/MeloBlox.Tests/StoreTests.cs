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
    public void BrowserTrackerId_IsKept_AndOldFilesLoadWithout()
    {
        var store = new Store(DataPath);
        store.Save(new AppData { Accounts = { new Account(1, "user", "User", "x", BrowserTrackerId: 123456789012) } });
        Assert.Equal(123456789012, store.Load().Accounts.Single().BrowserTrackerId);
        File.WriteAllText(DataPath, """{"Accounts":[{"UserId":1,"Username":"u","DisplayName":"U","ProtectedCookie":"x"}],"Favorites":[]}""");
        Assert.Equal(0, store.Load().Accounts.Single().BrowserTrackerId);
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
