using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MeloBlox.Core;

// Fixed messages on purpose: never include the cookie or response body.
public class SessionExpiredException() : Exception("Roblox session expired");
public class RateLimitedException() : Exception("Roblox rate limit hit");
/// <summary>Roblox wants the account to pass its "confirm you're human" check first; MeloBlox never solves it.</summary>
public class ChallengeRequiredException() : Exception("Roblox security check required");
/// <summary>Roblox said no; Reason is only Roblox's own short error text (never request data).</summary>
public class RobloxRefusedException(int status, string? reason) : Exception($"Roblox refused ({status})")
{
    public int Status { get; } = status;
    public string? Reason { get; } = reason;
}

public class RobloxApi(HttpMessageHandler? handler = null)
{
    // UseCookies=false: never let a shared cookie jar leak Set-Cookie between accounts; cookies go only in explicit headers.
    // AllowAutoRedirect=false: keep the manual Cookie header from following redirects.
    // 20s timeout: a stalled request must not hold the launch queue for the default 100s
    readonly HttpClient _http = new(handler ?? new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };

    static HttpRequestMessage Req(HttpMethod m, string url, string? cookie, string? csrf = null)
    {
        var r = new HttpRequestMessage(m, url);
        if (cookie != null) r.Headers.TryAddWithoutValidation("Cookie", ".ROBLOSECURITY=" + cookie);
        if (csrf != null) r.Headers.TryAddWithoutValidation("x-csrf-token", csrf);
        return r;
    }

    static void Check(HttpResponseMessage resp)
    {
        if (resp.StatusCode == HttpStatusCode.Unauthorized) throw new SessionExpiredException();
        if (resp.StatusCode == (HttpStatusCode)429) throw new RateLimitedException();
        if (resp.StatusCode == HttpStatusCode.Forbidden && resp.Headers.Contains("rblx-challenge-id")) throw new ChallengeRequiredException();
        resp.EnsureSuccessStatusCode();
    }

    // Roblox POSTs answer 403 + x-csrf-token first; retry once with it.
    async Task<HttpResponseMessage> PostAsync(Func<string?, HttpRequestMessage> make)
    {
        var resp = await _http.SendAsync(make(null));
        // the token can rotate between tries, so allow two refreshes
        for (var i = 0; i < 2 && resp.StatusCode == HttpStatusCode.Forbidden && resp.Headers.TryGetValues("x-csrf-token", out var v); i++)
        {
            var token = v.First();
            resp.Dispose();
            resp = await _http.SendAsync(make(token));
        }
        if (resp.StatusCode == HttpStatusCode.Forbidden && !resp.Headers.Contains("rblx-challenge-id"))
        {
            var reason = await ReasonAsync(resp);
            resp.Dispose();
            throw new RobloxRefusedException(403, reason);
        }
        Check(resp);
        return resp;
    }

    // Roblox errors look like {"errors":[{"code":0,"message":"..."}]}; keep only that short message
    static async Task<string?> ReasonAsync(HttpResponseMessage resp)
    {
        try
        {
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var msg = doc.RootElement.GetProperty("errors")[0].GetProperty("message").GetString();
            return string.IsNullOrWhiteSpace(msg) ? null : msg.Length > 80 ? msg[..80] : msg;
        }
        catch (Exception) { return null; }
    }

    public async Task<(long Id, string Name, string DisplayName)> GetAuthenticatedUserAsync(string cookie)
    {
        using var resp = await _http.SendAsync(Req(HttpMethod.Get, "https://users.roblox.com/v1/users/authenticated", cookie));
        Check(resp);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var r = doc.RootElement;
        return (r.GetProperty("id").GetInt64(), r.GetProperty("name").GetString()!, r.GetProperty("displayName").GetString()!);
    }

    // roblox.com fetches a client assertion and posts it as the ticket request's body. A ticket requested with an
    // empty body is still issued, but the Roblox player can then be refused when it signs in with it (403).
    async Task<string> ClientAssertionAsync(string cookie)
    {
        try
        {
            using var resp = await _http.SendAsync(Req(HttpMethod.Get, "https://auth.roblox.com/v1/client-assertion/", cookie));
            if (!resp.IsSuccessStatusCode) return "{}";
            var body = await resp.Content.ReadAsStringAsync();
            using var _ = JsonDocument.Parse(body); // only pass it on if it's JSON
            return body;
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or TaskCanceledException) { return "{}"; } // the ticket request reports real failures
    }

    public async Task<string> GetAuthTicketAsync(string cookie)
    {
        var assertion = await ClientAssertionAsync(cookie);
        using var resp = await PostAsync(csrf =>
        {
            var r = Req(HttpMethod.Post, "https://auth.roblox.com/v1/authentication-ticket", cookie, csrf);
            r.Headers.TryAddWithoutValidation("Referer", "https://www.roblox.com/");
            r.Headers.TryAddWithoutValidation("Origin", "https://www.roblox.com");
            r.Content = new StringContent(assertion, System.Text.Encoding.UTF8, "application/json"); // without a JSON body Roblox answers 415
            return r;
        });
        return resp.Headers.TryGetValues("rbx-authentication-ticket", out var t)
            ? t.First()
            : throw new InvalidOperationException("No authentication ticket returned");
    }

    /// <summary>The Roblox version this account belongs to. If Roblox doesn't say, the normal one: any version works as long as its own channel
    /// is set with it; a leftover channel makes Roblox's installer close every window. Null only when that can't be had either.</summary>
    public async Task<PlayerVersion?> GetPlayerVersionAsync(string cookie)
    {
        var channel = "";
        try
        {
            using var resp = await _http.SendAsync(Req(HttpMethod.Get, "https://clientsettings.roblox.com/v2/user-channel?binaryType=WindowsPlayer", cookie));
            if (resp.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                channel = doc.RootElement.GetProperty("channelName").GetString() ?? "";
            }
        }
        catch (Exception) { } // the normal one, then; the ticket request reports real failures
        return await GetChannelVersionAsync(channel) ?? await GetChannelVersionAsync("");
    }

    public async Task<PlayerVersion?> GetChannelVersionAsync(string channel)
    {
        if (channel.ToLowerInvariant() is "live" or "production") channel = "";
        if (!channel.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) return null; // it goes into an address
        try
        {
            using var resp = await _http.SendAsync(Req(HttpMethod.Get, "https://clientsettingscdn.roblox.com/v2/client-version/WindowsPlayer" + (channel == "" ? "" : "/channel/" + channel), null));
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            var version = doc.RootElement.GetProperty("clientVersionUpload").GetString() ?? "";
            return version.StartsWith("version-") && version[8..].All(char.IsAsciiLetterOrDigit) ? new PlayerVersion(channel, version) : null; // it goes into a path
        }
        catch (Exception) { return null; }
    }

    public async Task<ServerPage> GetServersAsync(long placeId, string? cursor)
    {
        var url = $"https://games.roblox.com/v1/games/{placeId}/servers/Public?limit=100";
        if (!string.IsNullOrEmpty(cursor)) url += "&cursor=" + Uri.EscapeDataString(cursor);
        using var resp = await _http.SendAsync(Req(HttpMethod.Get, url, null));
        Check(resp);
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var servers = doc.RootElement.GetProperty("data").EnumerateArray().Select(s => new ServerInfo(
            s.GetProperty("id").GetString()!,
            s.GetProperty("playing").GetInt32(),
            s.GetProperty("maxPlayers").GetInt32(),
            s.TryGetProperty("ping", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : null)).ToList();
        var next = doc.RootElement.TryGetProperty("nextPageCursor", out var c) ? c.GetString() : null;
        return new ServerPage(servers, next);
    }

    // Response shape is per the brief; not yet verified against a live link.
    public async Task<LaunchTarget> ResolveShareAsync(string shareCode, string cookie)
    {
        using var resp = await PostAsync(csrf =>
        {
            var r = Req(HttpMethod.Post, "https://apis.roblox.com/sharelinks/v1/resolve-link", cookie, csrf);
            r.Content = JsonContent.Create(new { linkId = shareCode, linkType = "Server" });
            return r;
        });
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        if (!doc.RootElement.TryGetProperty("privateServerInviteData", out var d)
            || !d.TryGetProperty("placeId", out var pid) || !d.TryGetProperty("linkCode", out var lc))
            throw new NotSupportedException("Share links not supported");
        return new LaunchTarget(pid.GetInt64(), LinkCode: lc.GetString());
    }
}
