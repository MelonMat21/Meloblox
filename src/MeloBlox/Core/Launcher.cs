using System.Diagnostics;
using System.Web;

namespace MeloBlox.Core;

/// <summary>This account needs a Roblox version that isn't installed, and Roblox's installer closes every open Roblox window.</summary>
public class UpdateWouldCloseWindowsException() : Exception("Roblox needs an update first");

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

    /// <summary>Your own login's channel isn't known, so this starts the version that matches the saved one: the registered version may belong to another account.</summary>
    public static async Task LaunchMyRobloxAsync(RobloxApi api)
    {
        string saved;
        using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ChannelKey)) saved = key?.GetValue(ChannelValue) as string ?? "";
        var player = await api.GetChannelVersionAsync(saved);
        Launch(MyRobloxUri(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()), player)?.Dispose();
    }

    // Roblox's own setting: the channel a starting player checks for updates. One per PC, overwritten by every account that signs in.
    const string ChannelKey = @"Software\ROBLOX Corporation\Environments\RobloxPlayer\Channel", ChannelValue = "www.roblox.com";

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
    public static Process? Launch(string uri, PlayerVersion? player = null)
    {
        using var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(@"roblox-player\shell\open\command");
        var versions = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
        var exe = ChoosePlayer(ExeFromCommand(key?.GetValue("") as string), versions, player, InstanceTracker.RobloxPids().Count > 0);
        if (player != null)
        {
            using var channel = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(ChannelKey);
            channel.SetValue(ChannelValue, player.Channel);
        }
        if (exe != null) return Process.Start(new ProcessStartInfo(exe) { ArgumentList = { uri }, UseShellExecute = false });
        if (key == null) throw new FileNotFoundException("Roblox is not installed");
        Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true })?.Dispose();
        return null;
    }

    /// <summary>The account's own version. With another one, or another account's channel, Roblox runs its installer, which closes every open
    /// Roblox window: so if it isn't installed, or Roblox didn't say which it is, only go on (and let Roblox install it) when nothing is open.</summary>
    public static string? ChoosePlayer(string? registered, string versionsDir, PlayerVersion? player, bool robloxOpen)
    {
        var any = FindPlayer(registered, versionsDir);
        if (any == null) return null;
        if (player == null) return robloxOpen ? throw new HttpRequestException("Roblox didn't say which version to start") : any;
        var own = Path.Combine(versionsDir, player.Version, "RobloxPlayerBeta.exe");
        if (File.Exists(own)) return own;
        return robloxOpen ? throw new UpdateWouldCloseWindowsException() : any;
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
