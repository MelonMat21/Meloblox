using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MeloBlox.Core;

/// <summary>The user's own Discord bot: /status, /rejoin and /end. It calls out to Discord, so no port is opened on the PC, and it only obeys
/// the Discord account that owns the bot. The token is a secret and never appears in errors or the window.</summary>
/// <param name="run">Runs a command (name, account or null, a way to add a line to the answer later) and returns the first answer.</param>
/// <param name="accounts">The accounts to offer while typing: name and id.</param>
public sealed class DiscordBot(string token, Func<string, string?, Action<string>, string> run, Func<IEnumerable<(string Name, string Id)>> accounts,
    HttpMessageHandler? handler = null, string gateway = "wss://gateway.discord.gg/?v=10&encoding=json") : IDisposable
{
    const string Api = "https://discord.com/api/v10";
    const int OnlyYouSeeIt = 64;
    readonly HttpClient http = new(handler ?? new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
    readonly CancellationTokenSource stop = new();
    readonly SemaphoreSlim sending = new(1, 1); // a socket takes one send at a time
    string? appId, ownerId;

    /// <summary>Discord doesn't accept the token (reset or wrong).</summary>
    public bool Refused { get; private set; }
    public string InviteLink => $"https://discord.com/oauth2/authorize?client_id={appId}&scope=bot+applications.commands&permissions=0";

    public static string? ParseToken(string? text) =>
        text?.Trim() is { } t && Regex.IsMatch(t, @"^[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+$") ? t : null;

    /// <summary>Checks the token, learns who owns the bot and registers the commands. False if that didn't work (see Refused).</summary>
    public async Task<bool> PrepareAsync()
    {
        try
        {
            using var me = await RequestAsync(HttpMethod.Get, "/applications/@me", null);
            if (me.StatusCode == HttpStatusCode.Unauthorized) Refused = true;
            if (!me.IsSuccessStatusCode) return false;
            using var doc = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
            var app = doc.RootElement;
            // a bot made under a Discord team has the team's owner
            var owner = app.TryGetProperty("team", out var team) && team.ValueKind == JsonValueKind.Object ? team.GetProperty("owner_user_id") : app.GetProperty("owner").GetProperty("id");
            var id = app.GetProperty("id").GetString();
            object Account(string description, bool required) => new { type = 3, name = "account", description, required, autocomplete = true };
            using var put = await RequestAsync(HttpMethod.Put, $"/applications/{id}/commands", new object[]
            {
                new { name = "status", description = "Show every account's status and running time" },
                new { name = "rejoin", description = "Restart an account in its last game", options = new[] { Account("Leave empty for every account that was disconnected or closed", false) } },
                new { name = "end", description = "Close an account's Roblox window, or take it out of the queue", options = new[] { Account("The account to end", true) } },
            });
            if (!put.IsSuccessStatusCode) return false;
            (appId, ownerId) = (id, owner.GetString());
            return true;
        }
        catch (Exception) { return false; } // no internet, or an odd answer
    }

    /// <summary>Stays connected until disposed or refused.</summary>
    public async Task RunAsync()
    {
        var pause = TimeSpan.FromSeconds(5);
        while (!stop.IsCancellationRequested && !Refused)
        {
            var began = DateTime.UtcNow;
            try { if (ownerId != null || await PrepareAsync()) await SessionAsync(); }
            catch (Exception) { } // connection lost: below we try again
            if (Refused) return;
            pause = DateTime.UtcNow - began > TimeSpan.FromMinutes(1) ? TimeSpan.FromSeconds(5) : pause * 2; // Discord limits sign-ins per day
            if (pause > TimeSpan.FromMinutes(2)) pause = TimeSpan.FromMinutes(2);
            try { await Task.Delay(pause, stop.Token); } catch (Exception) { return; }
        }
    }

    async Task SessionAsync()
    {
        using var ws = new ClientWebSocket();
        using var session = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        long? seq = null;
        var answered = true; // Discord replied to our last heartbeat
        Task SendAsync(object message) => SendToAsync(ws, message, session.Token);
        async Task BeatAsync(int interval)
        {
            var wait = (int)(interval * Random.Shared.NextDouble()); // Discord asks for a random first one
            try
            {
                while (true)
                {
                    await Task.Delay(wait, session.Token);
                    if (!answered) { ws.Abort(); return; } // dead connection that looks alive
                    answered = false;
                    await SendAsync(new { op = 1, d = seq });
                    wait = interval;
                }
            }
            catch (Exception) { } // the session ended
        }
        try
        {
            await ws.ConnectAsync(new Uri(gateway), session.Token).WaitAsync(TimeSpan.FromSeconds(20));
            while (await ReceiveAsync(ws, session.Token) is { } text)
            {
                using var doc = JsonDocument.Parse(text);
                var m = doc.RootElement;
                if (m.TryGetProperty("s", out var s) && s.ValueKind == JsonValueKind.Number) seq = s.GetInt64();
                switch (m.GetProperty("op").GetInt32())
                {
                    case 10: // hello
                        _ = BeatAsync(m.GetProperty("d").GetProperty("heartbeat_interval").GetInt32());
                        await SendAsync(new { op = 2, d = new { token, intents = 0, properties = new { os = "windows", browser = "bot", device = "bot" } } });
                        break;
                    case 1: await SendAsync(new { op = 1, d = seq }); break;
                    case 11: answered = true; break;
                    case 7 or 9: return; // Discord wants a new connection
                    case 0 when m.GetProperty("t").GetString() == "INTERACTION_CREATE": _ = AnswerAsync(m.GetProperty("d").Clone()); break;
                }
            }
            Refused = (int?)ws.CloseStatus is 4004 or (>= 4010 and <= 4014);
        }
        finally { session.Cancel(); }
    }

    async Task SendToAsync(ClientWebSocket ws, object message, CancellationToken ct)
    {
        await sending.WaitAsync(ct);
        try { await ws.SendAsync(JsonSerializer.SerializeToUtf8Bytes(message), WebSocketMessageType.Text, true, ct); }
        finally { sending.Release(); }
    }

    static async Task<string?> ReceiveAsync(ClientWebSocket ws, CancellationToken ct)
    {
        var buffer = new byte[16 * 1024];
        using var all = new MemoryStream();
        while (true)
        {
            var part = await ws.ReceiveAsync(buffer, ct);
            if (part.MessageType == WebSocketMessageType.Close) return null;
            all.Write(buffer, 0, part.Count);
            if (part.EndOfMessage) return Encoding.UTF8.GetString(all.ToArray());
        }
    }

    async Task AnswerAsync(JsonElement i)
    {
        try
        {
            var callback = $"/interactions/{i.GetProperty("id").GetString()}/{i.GetProperty("token").GetString()}/callback";
            var user = (i.TryGetProperty("member", out var member) ? member : i).GetProperty("user").GetProperty("id").GetString(); // in a server, or in a DM
            var data = i.GetProperty("data");
            var account = data.TryGetProperty("options", out var o) && o.GetArrayLength() > 0 ? o[0].GetProperty("value").GetString() : null;
            var mine = user == ownerId;
            if (i.GetProperty("type").GetInt32() == 4) // still typing the account
            {
                var choices = !mine ? [] : accounts().Where(a => a.Name.Contains(account ?? "", StringComparison.OrdinalIgnoreCase)).Take(25).Select(a => new { name = a.Name, value = a.Id }).ToArray();
                (await RequestAsync(HttpMethod.Post, callback, new { type = 8, data = new { choices } })).Dispose();
                return;
            }
            if (i.GetProperty("type").GetInt32() != 2) return;
            var sent = false;
            var answer = "Only this bot's owner can use it.";
            var later = new List<string>();
            object Message() => new { content = DiscordWebhook.Cut(string.Join("\n", later.Prepend(answer)), 2000), flags = OnlyYouSeeIt, allowed_mentions = new { parse = Array.Empty<string>() } };
            var edits = Task.CompletedTask;
            async Task EditAsync(Task before)
            {
                await before; // one at a time, or an older text could land last
                try { (await RequestAsync(HttpMethod.Patch, $"/webhooks/{appId}/{i.GetProperty("token").GetString()}/messages/@original", Message())).Dispose(); }
                catch (Exception) { } // Discord allows this for 15 minutes; /status still tells
            }
            if (mine) answer = run(data.GetProperty("name").GetString()!, account, line => { later.Add(line); if (sent) edits = EditAsync(edits); });
            var shown = later.Count;
            (await RequestAsync(HttpMethod.Post, callback, new { type = 4, data = Message() })).Dispose();
            sent = true;
            if (later.Count > shown) edits = EditAsync(edits);
        }
        catch (Exception) { } // Discord shows "did not respond"
    }

    Task<HttpResponseMessage> RequestAsync(HttpMethod method, string path, object? body)
    {
        var request = new HttpRequestMessage(method, Api + path);
        request.Headers.TryAddWithoutValidation("User-Agent", "DiscordBot (local, 1.0)");
        if (path.StartsWith("/applications/")) request.Headers.TryAddWithoutValidation("Authorization", "Bot " + token); // answers carry their own short-lived token
        if (body != null) request.Content = JsonContent.Create(body);
        return http.SendAsync(request);
    }

    public void Dispose() { stop.Cancel(); http.Dispose(); }
}
