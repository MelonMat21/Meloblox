using System.Net;
using System.Text.Json;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public class DiscordWebhookTests
{
    const string Link = "https://discord.com/api/webhooks/123/tok_en-1";
    static readonly DateTime T0 = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    sealed class FakeDiscord : HttpMessageHandler
    {
        public List<(string Method, string Url, string Content, int Flags)> Got { get; } = new();
        public Func<HttpRequestMessage, HttpResponseMessage>? Answer;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            using var doc = JsonDocument.Parse(await r.Content!.ReadAsStringAsync(ct));
            Assert.Equal(0, doc.RootElement.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength());
            Got.Add((r.Method.Method, r.RequestUri!.ToString(), doc.RootElement.GetProperty("content").GetString()!, doc.RootElement.GetProperty("flags").GetInt32()));
            return Answer?.Invoke(r) ?? new(HttpStatusCode.OK) { Content = new StringContent("""{"id":"77"}""") };
        }
    }

    [Theory]
    [InlineData(" https://discord.com/api/webhooks/123/tok_en-1 ", Link)]
    [InlineData("https://discordapp.com/api/v10/webhooks/123/tok_en-1/", Link)]
    [InlineData("https://canary.discord.com/api/webhooks/123/tok_en-1", Link)]
    [InlineData("http://discord.com/api/webhooks/123/tok", null)]
    [InlineData("https://discord.com.evil.net/api/webhooks/123/tok", null)]
    [InlineData("https://evil.net/https://discord.com/api/webhooks/123/tok", null)]
    [InlineData("https://discord.com/api/webhooks/123/tok/../../x", null)]
    [InlineData("https://discord.com/channels/1/2", null)]
    [InlineData(null, null)]
    public void Parse_TakesOnlyDiscordWebhookLinks(string? text, string? link) => Assert.Equal(link, DiscordWebhook.Parse(text));

    [Fact]
    public async Task Status_IsPostedSilentlyOnce_ThenEdited()
    {
        var web = new FakeDiscord();
        using var d = new DiscordWebhook(Link, 0, web);
        Assert.True(await d.SendAsync("a", T0));
        Assert.Equal(("POST", Link + "?wait=true", 4096), (web.Got[0].Method, web.Got[0].Url, web.Got[0].Flags));
        Assert.Equal(77ul, d.StatusMessage);
        await d.SendAsync("b", T0.AddSeconds(2));  // too soon after the last one
        await d.SendAsync("a", T0.AddSeconds(30)); // nothing new
        Assert.Single(web.Got);
        await d.SendAsync("b", T0.AddSeconds(31)); // changed
        await d.SendAsync("b", T0.AddSeconds(92)); // a minute old
        Assert.Equal(3, web.Got.Count);
        Assert.All(web.Got.Skip(1), g => Assert.Equal(("PATCH", Link + "/messages/77"), (g.Method, g.Url)));
    }

    [Fact]
    public async Task Alerts_SurviveADropout_AndGoOutOnce()
    {
        var web = new FakeDiscord { Answer = _ => throw new HttpRequestException("offline") };
        using var d = new DiscordWebhook(Link, 77, web);
        d.Alert("one", T0);
        Assert.False(await d.SendAsync("s", T0));
        d.Alert("two", T0);
        web.Answer = null; web.Got.Clear();
        Assert.False(await d.SendAsync("s", T0.AddSeconds(1))); // not hammering
        Assert.Empty(web.Got);
        Assert.True(await d.SendAsync("s", T0.AddSeconds(16)));
        Assert.Contains("one", web.Got[0].Content);
        Assert.Contains("two", web.Got[0].Content);
        Assert.Equal(0, web.Got[0].Flags); // this one may notify
        Assert.Equal("PATCH", web.Got[1].Method);
        await d.SendAsync("s", T0.AddSeconds(20));
        Assert.Equal(2, web.Got.Count);
    }

    [Fact]
    public async Task ManyAlerts_AreSplitOverMessages_SoNoneIsLost()
    {
        var web = new FakeDiscord();
        using var d = new DiscordWebhook(Link, 77, web);
        for (var i = 0; i < 60; i++) d.Alert($"alert-{i:00} " + new string('x', 90), T0);
        for (var i = 0; i < 10; i++) await d.SendAsync("s", T0.AddSeconds(i));
        var posts = web.Got.Where(g => g.Method == "POST").ToList();
        Assert.All(posts, p => Assert.True(p.Content.Length <= 2000 && !p.Content.EndsWith('…')));
        var all = string.Join("\n", posts.Select(p => p.Content));
        for (var i = 0; i < 60; i++) Assert.Equal(2, all.Split($"alert-{i:00} ").Length); // each exactly once
    }

    [Fact]
    public async Task DeletedStatusMessage_IsPostedAgain_ButADeletedWebhookStops()
    {
        var web = new FakeDiscord { Answer = r => r.Method == HttpMethod.Patch ? new(HttpStatusCode.NotFound) : new(HttpStatusCode.OK) { Content = new StringContent("""{"id":"88"}""") } };
        using var d = new DiscordWebhook(Link, 77, web);
        Assert.True(await d.SendAsync("s", T0));
        Assert.Equal(88ul, d.StatusMessage);
        Assert.False(d.Gone);
        web.Answer = _ => new(HttpStatusCode.NotFound);
        Assert.False(await d.SendAsync("s", T0.AddMinutes(2)));
        Assert.True(d.Gone);
        web.Got.Clear();
        await d.SendAsync("s", T0.AddMinutes(9));
        Assert.Empty(web.Got);
    }

    [Fact]
    public async Task RateLimit_WaitsAsLongAsDiscordSays()
    {
        var web = new FakeDiscord { Answer = _ => { var r = new HttpResponseMessage((HttpStatusCode)429); r.Headers.Add("Retry-After", "40"); return r; } };
        using var d = new DiscordWebhook(Link, 77, web);
        await d.SendAsync("s", T0);
        await d.SendAsync("s", T0.AddSeconds(39));
        Assert.Single(web.Got);
        Assert.False(d.Gone);
        web.Answer = null;
        Assert.True(await d.SendAsync("s", T0.AddSeconds(41)));
    }

    [Fact]
    public async Task LongStatus_FitsDiscordsLimit_AndKeepsTheUpdatedLine()
    {
        var web = new FakeDiscord();
        using var d = new DiscordWebhook(Link, 0, web);
        await d.SendAsync(new string('x', 5000), T0);
        Assert.True(web.Got[0].Content.Length <= 2000);
        Assert.Contains("Updated <t:", web.Got[0].Content);
    }
}
