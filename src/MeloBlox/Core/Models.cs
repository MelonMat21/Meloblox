namespace MeloBlox.Core;

public record LaunchTarget(long PlaceId, string? JobId = null, string? LinkCode = null, string? ShareCode = null);

/// <summary>ProtectedCookie is base64 of DPAPI (CurrentUser) bytes.</summary>
public record Account(long UserId, string Username, string DisplayName, string ProtectedCookie, bool NeedsRelogin = false);

public record Favorite(long PlaceId, string Name);

public class AppData
{
    public List<Account> Accounts { get; set; } = new();
    public List<Favorite> Favorites { get; set; } = new();
}

public record ServerInfo(string JobId, int Playing, int MaxPlayers, int? Ping);

public record ServerPage(List<ServerInfo> Servers, string? NextCursor);
