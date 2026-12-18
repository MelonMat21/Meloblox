using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MeloBlox.Core;

public class StoreCorruptException(string path, Exception inner)
    : Exception($"Data file is unreadable: {path}", inner);

public class Store(string path)
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MeloBlox", "data.json");

    public AppData Load()
    {
        if (!File.Exists(path)) return new AppData();
        try
        {
            return Checked(JsonSerializer.Deserialize<AppData>(File.ReadAllText(path), Json)
                ?? throw new JsonException("null document"));
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new StoreCorruptException(path, e);
        }
    }

    // A file that was edited or half-restored can parse and still hold nulls or an off-window spot
    static AppData Checked(AppData d)
    {
        d.Accounts = (d.Accounts ?? []).Where(a => a != null).DistinctBy(a => a.UserId).Select(a => a with
        {
            Username = a.Username ?? "", DisplayName = a.DisplayName ?? a.Username ?? "", ProtectedCookie = a.ProtectedCookie ?? "", // no cookie: "Sign in again"
        }).ToList();
        d.Favorites = (d.Favorites ?? []).Where(f => f is { PlaceId: > 0, Name: not null }).ToList();
        d.Windows = (d.Windows ?? []).Where(w => w is { GameName: not null }).DistinctBy(w => w.UserId).ToList();
        if (d.AfkSpot is not { X: >= 0 and <= 1, Y: >= 0 and <= 1 } || d.AfkSpotPlace <= 0) (d.AfkSpot, d.AfkSpotPlace) = (null, 0);
        return d;
    }

    public void Save(AppData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var tmp = path + ".tmp";
        using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
        {
            using (var w = new StreamWriter(fs, leaveOpen: true)) w.Write(JsonSerializer.Serialize(data, Json));
            fs.Flush(flushToDisk: true);
        }
        File.Move(tmp, path, overwrite: true);
    }

    public static string Protect(string cookie) => Convert.ToBase64String(
        ProtectedData.Protect(Encoding.UTF8.GetBytes(cookie), null, DataProtectionScope.CurrentUser));

    public static string Unprotect(string protectedCookie) => Encoding.UTF8.GetString(
        ProtectedData.Unprotect(Convert.FromBase64String(protectedCookie), null, DataProtectionScope.CurrentUser));
}
