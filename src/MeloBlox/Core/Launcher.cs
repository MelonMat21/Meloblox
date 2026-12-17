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

    public static void Launch(string uri) => Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
}
