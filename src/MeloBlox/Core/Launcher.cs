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
        if (t.LinkCode != null) plu += "&linkCode=" + Uri.EscapeDataString(t.LinkCode);
        else if (t.JobId != null) plu += "&gameId=" + Uri.EscapeDataString(t.JobId);
        return $"roblox-player:1+launchmode:play+gameinfo:{ticket}+launchtime:{launchTimeMs}+placelauncherurl:{HttpUtility.UrlEncode(plu)}+browsertrackerid:{browserTrackerId}+robloxLocale:en_us+gameLocale:en_us";
    }

    /// <summary>Opens the Roblox app with its own saved login (no MeloBlox account). The launch time is required:
    /// without it Roblox's "NoReload" check hands off to an already-open Roblox home window and exits.</summary>
    public static string MyRobloxUri(long launchTimeMs) => $"roblox-player:1+launchmode:app+launchtime:{launchTimeMs}";

    public static void LaunchMyRoblox() => Launch(MyRobloxUri(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()))?.Dispose();

    /// <summary>Gap between MeloBlox launches: bursts of logins make Roblox show its "confirm you're human" check.</summary>
    public static readonly TimeSpan LaunchGap = TimeSpan.FromSeconds(20);

    public static TimeSpan WaitBeforeNext(DateTime lastLaunchUtc, DateTime nowUtc, TimeSpan gap)
    {
        if (lastLaunchUtc == DateTime.MinValue) return TimeSpan.Zero;
        var wait = lastLaunchUtc + gap - nowUtc;
        return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
    }

    /// <summary>How long an account waits after Roblox refused its sign-in before MeloBlox launches it again.</summary>
    public static readonly TimeSpan RefusedCooldown = TimeSpan.FromMinutes(15);

    public static TimeSpan CooldownLeft(DateTime refusedUtc, DateTime nowUtc) => refusedUtc + RefusedCooldown - nowUtc;

    public static long NewBrowserTrackerId() => Random.Shared.NextInt64(1_000_000_000, 1_000_000_000_000);

    // Start the registered Roblox player directly (what Windows' link handler runs); fall back to the shell if it isn't registered.
    /// <returns>The Roblox process it started, or null when Windows' link handler did it.</returns>
    public static Process? Launch(string uri)
    {
        using var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"roblox-player\shell\open\command");
        var versions = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
        var exe = FindPlayer(ExeFromCommand(key?.GetValue("") as string), versions);
        if (exe != null) return Process.Start(new ProcessStartInfo(exe) { ArgumentList = { uri }, UseShellExecute = false });
        if (key == null) throw new FileNotFoundException("Roblox is not installed");
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true })?.Dispose();
        return null;
    }

    /// <summary>The registered player if it exists; else the newest installed RobloxPlayerBeta.exe
    /// (Roblox updates can delete the version the link registration still points to).</summary>
    public static string? FindPlayer(string? registered, string versionsDir)
    {
        if (registered != null && File.Exists(registered)) return registered;
        if (!Directory.Exists(versionsDir)) return null;
        return new DirectoryInfo(versionsDir).GetDirectories()
            .Where(d => File.Exists(Path.Combine(d.FullName, "RobloxPlayerBeta.exe")))
            .OrderByDescending(d => d.LastWriteTimeUtc)
            .Select(d => Path.Combine(d.FullName, "RobloxPlayerBeta.exe"))
            .FirstOrDefault();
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
