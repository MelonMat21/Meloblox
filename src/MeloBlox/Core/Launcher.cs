using System.Diagnostics;
using System.Web;

namespace MeloBlox.Core;

public static class Launcher
{
    /// <summary>No game: opens the Roblox app home screen signed in, so the user picks a game there.</summary>
    public static readonly LaunchTarget Home = new(0);

    public static string BuildUri(string ticket, LaunchTarget t, long launchTimeMs, long browserTrackerId)
    {
        if (t == Home)
            return $"roblox-player:1+launchmode:app+gameinfo:{ticket}+launchtime:{launchTimeMs}+browsertrackerid:{browserTrackerId}+robloxLocale:en_us+gameLocale:en_us";
        var request = t.LinkCode != null ? "RequestPrivateGame" : t.JobId != null ? "RequestGameJob" : "RequestGame";
        var plu = $"https://www.roblox.com/Game/PlaceLauncher.ashx?request={request}&browserTrackerId={browserTrackerId}&placeId={t.PlaceId}&isPlayTogetherGame=false";
        if (t.LinkCode != null) plu += "&linkCode=" + t.LinkCode;
        else if (t.JobId != null) plu += "&gameId=" + t.JobId;
        return $"roblox-player:1+launchmode:play+gameinfo:{ticket}+launchtime:{launchTimeMs}+placelauncherurl:{HttpUtility.UrlEncode(plu)}+browsertrackerid:{browserTrackerId}+robloxLocale:en_us+gameLocale:en_us";
    }

    public static long NewBrowserTrackerId() => Random.Shared.NextInt64(1_000_000_000, 1_000_000_000_000);

    // Start the registered Roblox player directly (what Windows' link handler runs); fall back to the shell if it isn't registered.
    public static void Launch(string uri)
    {
        using var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"roblox-player\shell\open\command");
        var exe = ExeFromCommand(key?.GetValue("") as string);
        if (exe != null && File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { ArgumentList = { uri }, UseShellExecute = false });
        else Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
    }

    /// <summary>The program path from a registry open-command like <c>"C:\...\RobloxPlayerBeta.exe" %1</c>.</summary>
    public static string? ExeFromCommand(string? command)
    {
        var c = command?.Trim();
        if (string.IsNullOrEmpty(c)) return null;
        if (c[0] == '"') { var end = c.IndexOf('"', 1); return end > 1 ? c[1..end] : null; }
        var sp = c.IndexOf(' ');
        return sp < 0 ? c : c[..sp];
    }
}
