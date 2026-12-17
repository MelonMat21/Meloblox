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
            return JsonSerializer.Deserialize<AppData>(File.ReadAllText(path), Json)
                ?? throw new JsonException("null document");
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new StoreCorruptException(path, e);
        }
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
