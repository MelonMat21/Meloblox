using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public sealed class DiscordBotTests : IDisposable
{
    const string Token = "abc.def.ghi";
    readonly HttpListener listener = new();
    readonly string gateway;
    readonly FakeRest rest = new();

    public DiscordBotTests()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0); probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port; probe.Stop();
        listener.Prefixes.Add($"http://localhost:{port}/"); listener.Start();
        gateway = $"ws://localhost:{port}/";
    }

    public void Dispose() => listener.Close();

    sealed class FakeRest : HttpMessageHandler
    {
        public readonly BlockingCollection<(string Method, string Path, string? Auth, JsonElement Body)> Got = new();
        public HttpStatusCode AppStatus = HttpStatusCode.OK;
        public TaskCompletionSource? HoldFirstEdit;
        public string App = """{"id":"55","owner":{"id":"1000"},"team":null}""";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var path = r.RequestUri!.AbsolutePath["/api/v10".Length..];
            if (path == "/applications/@me") return new(AppStatus) { Content = new StringContent(App) };
            using var doc = JsonDocument.Parse(await r.Content!.ReadAsStringAsync(ct));
            Got.Add((r.Method.Method, path, r.Headers.TryGetValues("Authorization", out var a) ? a.Single() : null, doc.RootElement.Clone()), ct);
            if (r.Method == HttpMethod.Patch && Interlocked.Exchange(ref HoldFirstEdit, null) is { } hold) await hold.Task;
            return new(HttpStatusCode.OK) { Content = new StringContent("{}") };
        }
        public async Task<(string Method, string Path, string? Auth, JsonElement Body)> NextAsync() =>
            await Task.Run(() => Got.TryTake(out var g, 10_000) ? g : throw new TimeoutException("the bot sent nothing"));
    }

    async Task<WebSocket> AcceptAsync() => (await (await listener.GetContextAsync().WaitAsync(TimeSpan.FromSeconds(15))).AcceptWebSocketAsync(null)).WebSocket;
    static Task SendAsync(WebSocket ws, string json) => ws.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, default);
    static async Task<JsonElement> ReadAsync(WebSocket ws)
    {
        var b = new byte[8192];
        var r = await ws.ReceiveAsync(b, default).WaitAsync(TimeSpan.FromSeconds(10));
        using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(b, 0, r.Count));
        return doc.RootElement.Clone();
    }
    static string Command(string user, string name, string? account = null, int type = 2) => JsonSerializer.Serialize(new
    {
        op = 0, s = 7, t = "INTERACTION_CREATE",
        d = new { id = "9", token = "tt", type, member = new { user = new { id = user } }, data = new { name, options = account == null ? [] : new[] { new { name = "account", value = account } } } },
    });

    [Fact]
    public async Task ObeysOnlyItsOwner_AnswersPrivately_AndAddsTheOutcome()
    {
        var ran = new ConcurrentQueue<string>();
        Action<string>? outcome = null;
        using var bot = new DiscordBot(Token, (c, a, later) => { ran.Enqueue($"{c} {a}"); later("now"); outcome = later; return "working"; },
            () => [("Alt One", "11"), ("Other", "22")], rest, gateway);
        Assert.True(await bot.PrepareAsync());
        var commands = await rest.NextAsync();
        Assert.Equal(("PUT", "/applications/55/commands", "Bot " + Token), (commands.Method, commands.Path, commands.Auth));
        Assert.Equal(["status", "rejoin", "end"], commands.Body.EnumerateArray().Select(c => c.GetProperty("name").GetString()!));
        Assert.Contains("client_id=55", bot.InviteLink);

        _ = bot.RunAsync();
        using var ws = await AcceptAsync();
        await SendAsync(ws, """{"op":10,"d":{"heartbeat_interval":45000}}""");
        var identify = await ReadAsync(ws);
        Assert.Equal(2, identify.GetProperty("op").GetInt32());
        Assert.Equal(Token, identify.GetProperty("d").GetProperty("token").GetString());

        await SendAsync(ws, Command("6666", "rejoin", "11")); // somebody else in the server
        var no = await rest.NextAsync();
        Assert.Contains("owner", no.Body.GetProperty("data").GetProperty("content").GetString());
        Assert.Empty(ran);
        await SendAsync(ws, Command("6666", "rejoin", "", type: 4)); // and they don't get to see the account names
        Assert.Equal(0, (await rest.NextAsync()).Body.GetProperty("data").GetProperty("choices").GetArrayLength());

        await SendAsync(ws, Command("1000", "rejoin", "alt", type: 4));
        var choice = Assert.Single((await rest.NextAsync()).Body.GetProperty("data").GetProperty("choices").EnumerateArray());
        Assert.Equal("11", choice.GetProperty("value").GetString());

        await SendAsync(ws, Command("1000", "rejoin", "11"));
        var yes = await rest.NextAsync();
        Assert.Equal(("/interactions/9/tt/callback", (string?)null), (yes.Path, yes.Auth));
        Assert.Equal("working\nnow", yes.Body.GetProperty("data").GetProperty("content").GetString());
        Assert.Equal(64, yes.Body.GetProperty("data").GetProperty("flags").GetInt32()); // only you see it
        Assert.Equal("rejoin 11", Assert.Single(ran));
        var slow = rest.HoldFirstEdit = new();
        outcome!("started");
        var edit = await rest.NextAsync();
        Assert.Equal(("PATCH", "/webhooks/55/tt/messages/@original"), (edit.Method, edit.Path));
        Assert.Equal("working\nnow\nstarted", edit.Body.GetProperty("content").GetString());

        outcome("second"); // while the first edit is still on its way: it must wait, or the older text could land last
        await Task.Delay(100);
        Assert.Empty(rest.Got);
        slow.SetResult();
        Assert.EndsWith("started\nsecond", (await rest.NextAsync()).Body.GetProperty("content").GetString());

        await SendAsync(ws, """{"op":1,"d":null}"""); // Discord asks for a heartbeat
        var beat = await ReadAsync(ws);
        Assert.Equal((1, 7), (beat.GetProperty("op").GetInt32(), beat.GetProperty("d").GetInt32()));
    }

    [Fact]
    public async Task Reconnects_ButStopsWhenDiscordRefusesTheToken()
    {
        using var bot = new DiscordBot(Token, (_, _, _) => "", () => [], rest, gateway);
        var running = bot.RunAsync();
        using (var first = await AcceptAsync()) await SendAsync(first, """{"op":7,"d":null}"""); // "connect again"
        using var second = await AcceptAsync();
        await second.CloseOutputAsync((WebSocketCloseStatus)4004, "Authentication failed", default);
        await running.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(bot.Refused);
    }

    [Fact]
    public async Task ADeadConnectionIsDropped()
    {
        using var bot = new DiscordBot(Token, (_, _, _) => "", () => [], rest, gateway);
        _ = bot.RunAsync();
        using var ws = await AcceptAsync();
        await SendAsync(ws, """{"op":10,"d":{"heartbeat_interval":100}}"""); // and then never confirm a heartbeat
        using var again = await AcceptAsync();
    }

    [Fact]
    public async Task AWrongToken_IsRefused_AndATeamBotObeysTheTeamsOwner()
    {
        rest.AppStatus = HttpStatusCode.Unauthorized;
        using (var bad = new DiscordBot(Token, (_, _, _) => "", () => [], rest, gateway)) { Assert.False(await bad.PrepareAsync()); Assert.True(bad.Refused); }
        rest.AppStatus = HttpStatusCode.OK;
        rest.App = """{"id":"55","owner":{"id":"1"},"team":{"owner_user_id":"1000"}}""";
        using var bot = new DiscordBot(Token, (_, _, _) => "ok", () => [], rest, gateway);
        _ = bot.RunAsync();
        using var ws = await AcceptAsync();
        await rest.NextAsync(); // the commands
        await SendAsync(ws, Command("1000", "status"));
        Assert.Equal("ok", (await rest.NextAsync()).Body.GetProperty("data").GetProperty("content").GetString());
    }

    [Theory]
    [InlineData(" abc.d-e_f.ghi ", "abc.d-e_f.ghi")]
    [InlineData("https://discord.com/api/webhooks/1/x", null)]
    [InlineData("abc", null)]
    [InlineData(null, null)]
    public void ParseToken_TakesOnlyTokens(string? text, string? token) => Assert.Equal(token, DiscordBot.ParseToken(text));
}
