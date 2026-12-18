namespace MeloBlox.Core;

public record LaunchTarget(long PlaceId, string? JobId = null, string? LinkCode = null, string? ShareCode = null);

/// <summary>ProtectedCookie is base64 of DPAPI (CurrentUser) bytes. BrowserTrackerId stays the same for every launch
/// of this account, like a real browser's (0 = not made yet; older data files have none).</summary>
public record Account(long UserId, string Username, string DisplayName, string ProtectedCookie, bool NeedsRelogin = false, long BrowserTrackerId = 0);

public record Favorite(long PlaceId, string Name);

public class AppData
{
    public List<Account> Accounts { get; set; } = new();
    public List<Favorite> Favorites { get; set; } = new();
    public bool LowCpu { get; set; }
    public bool AntiAfk { get; set; }
    public PointF? AfkSpot { get; set; }
    /// <summary>The game the spot was picked in; in any other game it could be a buy button.</summary>
    public long AfkSpotPlace { get; set; }
    /// <summary>The Roblox windows MeloBlox has open, so it finds them again after a restart.</summary>
    public List<TrackedInstance> Windows { get; set; } = new();
}

public record ServerInfo(string JobId, int Playing, int MaxPlayers, int? Ping);

public record ServerPage(List<ServerInfo> Servers, string? NextCursor);
