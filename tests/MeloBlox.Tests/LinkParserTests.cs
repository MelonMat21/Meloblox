using MeloBlox.Core;

namespace MeloBlox.Tests;

public class LinkParserTests
{
    public static TheoryData<string, LaunchTarget?> Cases => new()
    {
        { "920587237", new(920587237) },
        { "  https://www.roblox.com/games/920587237/Adopt-Me  ", new(920587237) },
        { "http://web.roblox.com/de/games/920587237/x?foo=1", new(920587237) },
        { "https://www.roblox.com/games/920587237/x?privateServerLinkCode=ABC123", new(920587237, LinkCode: "ABC123") },
        { "https://www.roblox.com/games/start?placeId=920587237&gameInstanceId=0b1c-uuid", new(920587237, JobId: "0b1c-uuid") },
        { "roblox://placeId=920587237&gameInstanceId=0b1c-uuid", new(920587237, JobId: "0b1c-uuid") },
        { "https://www.roblox.com/share?code=abcdef&type=Server", new(0, ShareCode: "abcdef") },
        { "https://www.roblox.com/share?code=abcdef&type=ExperienceDetails", null },
        { "https://example.com/games/123", null },
        { "roblox.com/games/920587237/x", new(920587237) },
        { "www.roblox.com/games/start?placeId=920587237&gameInstanceId=0b1c-uuid", new(920587237, JobId: "0b1c-uuid") },
        { "example.com/games/1", null },
        { "hello", null },
        { "", null },
        { "-5", null },
    };

    [Theory, MemberData(nameof(Cases))]
    public void Parse(string input, LaunchTarget? expected) => Assert.Equal(expected, LinkParser.Parse(input));
}
