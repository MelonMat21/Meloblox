using System.Net;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public class RobloxApiTests
{
    sealed class FakeHandler(params Func<HttpRequestMessage, HttpResponseMessage>[] replies) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(replies[Math.Min(Requests.Count, replies.Length) - 1](request));
        }
    }

    static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(body) };

    [Fact]
    public async Task GetAuthTicket_RetriesWithCsrfToken()
    {
        const string assertion = "{\"clientAssertion\":\"A\"}";
        var h = new FakeHandler(
            _ => Json(assertion),
            _ => { var r = new HttpResponseMessage(HttpStatusCode.Forbidden); r.Headers.Add("x-csrf-token", "T"); return r; },
            _ => { var r = new HttpResponseMessage(HttpStatusCode.OK); r.Headers.Add("rbx-authentication-ticket", "TICKET"); return r; });
        var ticket = await new RobloxApi(h).GetAuthTicketAsync("COOKIE");
        Assert.Equal("TICKET", ticket);
        Assert.Equal(3, h.Requests.Count);
        Assert.EndsWith("/v1/client-assertion/", h.Requests[0].RequestUri!.AbsolutePath);
        Assert.Contains(".ROBLOSECURITY=COOKIE", h.Requests[0].Headers.GetValues("Cookie").Single());
        Assert.Equal("T", h.Requests[2].Headers.GetValues("x-csrf-token").Single());
        Assert.Contains(".ROBLOSECURITY=COOKIE", h.Requests[2].Headers.GetValues("Cookie").Single());
        // the ticket request posts the client assertion as its JSON body, like roblox.com (and Roblox answers 415 without JSON)
        foreach (var r in h.Requests.Skip(1))
        {
            Assert.Equal("application/json", r.Content?.Headers.ContentType?.MediaType);
            Assert.Equal(assertion, await r.Content!.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task GetAuthTicket_NoClientAssertion_FallsBackToEmptyJson()
    {
        var h = new FakeHandler(
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            _ => { var r = new HttpResponseMessage(HttpStatusCode.OK); r.Headers.Add("rbx-authentication-ticket", "TICKET"); return r; });
        Assert.Equal("TICKET", await new RobloxApi(h).GetAuthTicketAsync("COOKIE"));
        Assert.Equal("{}", await h.Requests[1].Content!.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetAuthTicket_403WithChallenge_ThrowsChallengeRequired()
    {
        // Roblox asks for its "confirm you're human" check: 403 carrying rblx-challenge-* headers
        var h = new FakeHandler(_ =>
        {
            var r = new HttpResponseMessage(HttpStatusCode.Forbidden);
            r.Headers.Add("rblx-challenge-id", "abc");
            r.Headers.Add("rblx-challenge-type", "generic");
            return r;
        });
        var ex = await Assert.ThrowsAsync<ChallengeRequiredException>(() => new RobloxApi(h).GetAuthTicketAsync("SECRETCOOKIE"));
        Assert.DoesNotContain("SECRETCOOKIE", ex.Message);
    }

    [Fact]
    public async Task GetAuthTicket_403_ReportsRobloxReason()
    {
        HttpResponseMessage Refuse()
        {
            var r = new HttpResponseMessage(HttpStatusCode.Forbidden)
            { Content = new StringContent("{\"errors\":[{\"code\":0,\"message\":\"Token Validation Failed\"}]}") };
            r.Headers.Add("x-csrf-token", "T");
            return r;
        }
        var h = new FakeHandler(_ => Refuse());
        var ex = await Assert.ThrowsAsync<RobloxRefusedException>(() => new RobloxApi(h).GetAuthTicketAsync("SECRETCOOKIE"));
        Assert.Equal(403, ex.Status);
        Assert.Equal("Token Validation Failed", ex.Reason);
        Assert.Equal(4, h.Requests.Count); // client assertion + first try + two token retries
        Assert.DoesNotContain("SECRETCOOKIE", ex.Message);
    }

    [Fact]
    public async Task GetAuthTicket_401_ThrowsSessionExpired()
    {
        var h = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var ex = await Assert.ThrowsAsync<SessionExpiredException>(() => new RobloxApi(h).GetAuthTicketAsync("SECRETCOOKIE"));
        Assert.DoesNotContain("SECRETCOOKIE", ex.Message);
    }

    [Fact]
    public async Task GetServers_ParsesPage()
    {
        var h = new FakeHandler(_ => Json("""{"data":[{"id":"j1","playing":5,"maxPlayers":10,"ping":80}],"nextPageCursor":"c2"}"""));
        var page = await new RobloxApi(h).GetServersAsync(123, null);
        Assert.Equal(new ServerInfo("j1", 5, 10, 80), Assert.Single(page.Servers));
        Assert.Equal("c2", page.NextCursor);
    }

    [Fact]
    public async Task GetServers_429_ThrowsRateLimited()
    {
        var h = new FakeHandler(_ => new HttpResponseMessage((HttpStatusCode)429));
        await Assert.ThrowsAsync<RateLimitedException>(() => new RobloxApi(h).GetServersAsync(123, null));
    }

    [Fact]
    public async Task GetAuthenticatedUser_Parses()
    {
        var h = new FakeHandler(_ => Json("""{"id":7,"name":"bob","displayName":"Bob"}"""));
        Assert.Equal((7L, "bob", "Bob"), await new RobloxApi(h).GetAuthenticatedUserAsync("C"));
    }

    [Fact]
    public async Task ResolveShare_ParsesInviteData()
    {
        var h = new FakeHandler(
            _ => { var r = new HttpResponseMessage(HttpStatusCode.Forbidden); r.Headers.Add("x-csrf-token", "T"); return r; },
            _ => Json("""{"privateServerInviteData":{"placeId":123,"linkCode":"LC"}}"""));
        var t = await new RobloxApi(h).ResolveShareAsync("abc", "C");
        Assert.Equal(new LaunchTarget(123, LinkCode: "LC"), t);
        Assert.Contains("\"linkId\":\"abc\"", await h.Requests[1].Content!.ReadAsStringAsync());
    }

    [Fact]
    public async Task ResolveShare_MissingInviteData_NotSupported()
    {
        var h = new FakeHandler(_ => Json("{}"));
        await Assert.ThrowsAsync<NotSupportedException>(() => new RobloxApi(h).ResolveShareAsync("abc", "C"));
    }

    [Theory]
    [InlineData("ztest-one2", "ztest-one2", "/v2/client-version/WindowsPlayer/channel/ztest-one2")]
    [InlineData("LIVE", "", "/v2/client-version/WindowsPlayer")]
    public async Task GetPlayerVersion_AsksForTheAccountsOwnChannel(string answered, string channel, string path)
    {
        var h = new FakeHandler(_ => Json($$"""{"channelName":"{{answered}}"}"""), _ => Json("""{"clientVersionUpload":"version-88bf8e"}"""));
        Assert.Equal(new PlayerVersion(channel, "version-88bf8e"), await new RobloxApi(h).GetPlayerVersionAsync("COOKIE"));
        Assert.Contains(".ROBLOSECURITY=COOKIE", h.Requests[0].Headers.GetValues("Cookie").Single());
        Assert.Equal(path, h.Requests[1].RequestUri!.AbsolutePath);
        Assert.False(h.Requests[1].Headers.Contains("Cookie"));
    }

    [Theory]
    [InlineData("ok", "version-..\\\\..\\\\x")]
    [InlineData("ok", "")]
    public async Task GetPlayerVersion_RefusesOddAnswers(string channel, string version)
    {
        var h = new FakeHandler(_ => Json($$"""{"channelName":"{{channel}}"}"""), _ => Json($$"""{"clientVersionUpload":"{{version}}"}"""));
        Assert.Null(await new RobloxApi(h).GetPlayerVersionAsync("COOKIE"));
    }

    [Fact]
    public async Task GetPlayerVersion_NeverAsksForAnOddChannel()
    {
        var h = new FakeHandler(_ => Json("""{"channelName":"a/../b"}"""), _ => Json("""{"clientVersionUpload":"version-1a"}"""));
        Assert.Equal(new PlayerVersion("", "version-1a"), await new RobloxApi(h).GetPlayerVersionAsync("COOKIE"));
        Assert.Equal(2, h.Requests.Count);
        Assert.Equal("/v2/client-version/WindowsPlayer", h.Requests[1].RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task GetPlayerVersion_WhenTheAccountsChannelIsUnknown_IsTheNormalVersion_WithItsOwnChannel()
    {
        HttpResponseMessage Fail() => new(HttpStatusCode.InternalServerError);
        HttpResponseMessage Answer(HttpRequestMessage r, string broken) => r.RequestUri!.AbsolutePath.Contains(broken) ? Fail()
            : r.RequestUri.AbsolutePath.EndsWith("user-channel") ? Json("""{"channelName":"zsome"}""") : Json("""{"clientVersionUpload":"version-1a"}""");
        foreach (var broken in new[] { "user-channel", "/channel/zsome" })
        {
            var h = new FakeHandler(Enumerable.Repeat((Func<HttpRequestMessage, HttpResponseMessage>)(r => Answer(r, broken)), 4).ToArray());
            Assert.Equal(new PlayerVersion("", "version-1a"), await new RobloxApi(h).GetPlayerVersionAsync("COOKIE"));
        }
    }

    [Fact]
    public async Task GetPlayerVersion_WhenRobloxFails_IsNull() =>
        Assert.Null(await new RobloxApi(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError))).GetPlayerVersionAsync("COOKIE"));
}
