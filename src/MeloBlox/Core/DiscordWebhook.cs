using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MeloBlox.Core;

/// <summary>Sends alerts and keeps one status message up to date through a Discord webhook. It can only send: Discord can't control MeloBlox with it.
/// The link is a secret (anyone with it can post), so it never appears in errors or the window.</summary>
public sealed class DiscordWebhook(string link, ulong statusMessage = 0, HttpMessageHandler? handler = null) : IDisposable
{
    const int SuppressNotifications = 4096, MaxLength = 2000;
    readonly HttpClient http = new(handler ?? new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
    readonly List<string> alerts = new(); // kept until Discord has them: a dropout that disconnects an account also stops its alert
    string? lastStatus;
    DateTime lastStatusUtc, waitUntilUtc;
    bool busy;

    /// <summary>The message that gets edited; 0 = none yet.</summary>
    public ulong StatusMessage { get; private set; } = statusMessage;
    /// <summary>Discord no longer knows this webhook (deleted, or a wrong link).</summary>
    public bool Gone { get; private set; }

    /// <summary>The link in its standard form, or null if it isn't a Discord webhook link.</summary>
    public static string? Parse(string? text)
    {
        var m = Regex.Match(text?.Trim() ?? "", @"^https://(?:(?:ptb|canary)\.)?discord(?:app)?\.com/api/(?:v\d+/)?webhooks/([0-9]+)/([A-Za-z0-9_-]+)/?$");
        return m.Success ? $"https://discord.com/api/webhooks/{m.Groups[1].Value}/{m.Groups[2].Value}" : null;
    }

    /// <summary>A name shown as it is, not as Discord formatting.</summary>
    public static string Plain(string name) => $"`{name.Replace('`', '\'')}`";

    public void Alert(string text, DateTime utc) => alerts.Add($"{text} (<t:{Unix(utc)}:t>)");

    /// <summary>Sends waiting alerts, then the status if it changed or is a minute old. Call it as often as you like. False if something couldn't be sent yet.</summary>
    public async Task<bool> SendAsync(string status, DateTime utc)
    {
        if (busy || Gone || utc < waitUntilUtc) return false;
        var age = utc - lastStatusUtc;
        var due = age >= TimeSpan.FromMinutes(1) || status != lastStatus && age >= TimeSpan.FromSeconds(5); // Discord limits how often
        if (alerts.Count == 0 && !due) return true;
        busy = true;
        try
        {
            if (alerts.Count > 0)
            {
                var n = 1; // as many as fit in one message; the rest go with the next call
                for (var length = alerts[0].Length; n < alerts.Count && (length += 1 + alerts[n].Length) <= MaxLength;) n++;
                using var sent = await RequestAsync(HttpMethod.Post, link, string.Join("\n", alerts.Take(n)), 0);
                if (!Accepted(sent, utc)) return false;
                alerts.RemoveRange(0, n); // more may have come in meanwhile
            }
            if (!due) return true;
            var updated = $"\nUpdated <t:{Unix(utc)}:R>. If that's more than a few minutes ago, MeloBlox or your PC has stopped.";
            var text = Cut(status, MaxLength - updated.Length) + updated;
            if (StatusMessage != 0)
            {
                using var edited = await RequestAsync(HttpMethod.Patch, $"{link}/messages/{StatusMessage}", text, SuppressNotifications);
                if (edited.StatusCode != HttpStatusCode.NotFound && !Accepted(edited, utc)) return false;
                if (edited.StatusCode == HttpStatusCode.NotFound) StatusMessage = 0; // you deleted it: post a new one
            }
            if (StatusMessage == 0)
            {
                using var posted = await RequestAsync(HttpMethod.Post, link + "?wait=true", text, SuppressNotifications); // wait: answers with the message's id
                if (!Accepted(posted, utc)) return false;
                using var doc = JsonDocument.Parse(await posted.Content.ReadAsStringAsync());
                StatusMessage = ulong.Parse(doc.RootElement.GetProperty("id").GetString()!);
            }
            (lastStatus, lastStatusUtc) = (status, utc);
            return true;
        }
        catch (Exception) { waitUntilUtc = utc.AddSeconds(15); return false; } // no internet, or an odd answer: try again later
        finally { busy = false; }
    }

    async Task<HttpResponseMessage> RequestAsync(HttpMethod method, string url, string text, int flags)
    {
        // no allowed mentions: a name can never ping anyone
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(new { content = Cut(text, MaxLength), flags, allowed_mentions = new { parse = Array.Empty<string>() } }) };
        return await http.SendAsync(request);
    }

    bool Accepted(HttpResponseMessage r, DateTime utc)
    {
        if (r.IsSuccessStatusCode) return true;
        Gone = r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized;
        var wait = r.Headers.RetryAfter?.Delta ?? TimeSpan.Zero;
        waitUntilUtc = utc + (wait > TimeSpan.FromSeconds(15) ? wait : TimeSpan.FromSeconds(15));
        return false;
    }

    internal static string Cut(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
    static long Unix(DateTime utc) => new DateTimeOffset(utc).ToUnixTimeSeconds();
    public void Dispose() => http.Dispose();
}
