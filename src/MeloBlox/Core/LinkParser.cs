using System.Text.RegularExpressions;
using System.Web;

namespace MeloBlox.Core;

public static class LinkParser
{
    public static LaunchTarget? Parse(string input)
    {
        input = input?.Trim() ?? "";
        if (long.TryParse(input, out var bare)) return bare > 0 ? new LaunchTarget(bare) : null;

        if (!input.Contains(":") && !input.Contains("//") && input.Length > 0) input = "https://" + input; // scheme-less link
        string query, path = "";
        var isRoblox = input.StartsWith("roblox:", StringComparison.OrdinalIgnoreCase);
        if (isRoblox)
            // roblox://placeId=1&gameInstanceId=x is not a valid URI (host is not a host), so parse the raw text.
            query = input[(input.IndexOf(':') + 1)..].TrimStart('/').Replace("?", "&");
        else if (Uri.TryCreate(input, UriKind.Absolute, out var uri)
                 && (uri.Scheme == "http" || uri.Scheme == "https")
                 && (uri.Host == "roblox.com" || uri.Host.EndsWith(".roblox.com")))
            (query, path) = (uri.Query, uri.AbsolutePath);
        else return null;

        var q = HttpUtility.ParseQueryString(query.TrimStart('?'));

        if (path.StartsWith("/share", StringComparison.OrdinalIgnoreCase))
        {
            var code = q["code"];
            return !string.IsNullOrEmpty(code) && string.Equals(q["type"], "Server", StringComparison.OrdinalIgnoreCase)
                ? new LaunchTarget(0, ShareCode: code) : null;
        }

        long place = 0;
        var m = Regex.Match(path, @"/games/(\d+)");
        if (m.Success) long.TryParse(m.Groups[1].Value, out place);
        else long.TryParse(q["placeId"], out place);
        if (place <= 0) return null;

        return new LaunchTarget(place, NullIfEmpty(q["gameInstanceId"]), NullIfEmpty(q["privateServerLinkCode"]));
    }

    static string? NullIfEmpty(string? s) => string.IsNullOrEmpty(s) ? null : s;
}
