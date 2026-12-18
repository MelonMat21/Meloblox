using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace MeloBlox.Core;

public record TrackedInstance(long UserId, int Pid, string GameName, DateTime StartedUtc);

/// <summary>Follows one Roblox window's log and reports the account and game of its latest join.</summary>
public sealed class JoinLog(DateTime startedUtc, string logsDir)
{
    static readonly Regex Join = new(@"game_join_loadtime: placeid:(\d+),.*userid:(\d+)", RegexOptions.Compiled);
    string? path;
    long pos;

    /// <summary>The newest join written since the last call, or null.</summary>
    public (long UserId, long PlaceId)? ReadNew()
    {
        try
        {
            path ??= InstanceTracker.LogsFor(startedUtc, logsDir).OrderBy(f => f.CreationTimeUtc).FirstOrDefault()?.FullName;
            if (path == null) return null;
            using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            s.Position = pos;
            using var copy = new MemoryStream();
            s.CopyTo(copy);
            var bytes = copy.GetBuffer().AsSpan(0, (int)copy.Length);
            bytes = bytes[..(bytes.LastIndexOf((byte)'\n') + 1)]; // a half-written line is read next time
            pos += bytes.Length;
            return Join.Matches(Encoding.UTF8.GetString(bytes)).LastOrDefault() is { } m
                ? (long.Parse(m.Groups[2].Value), long.Parse(m.Groups[1].Value)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }
}

public static class InstanceTracker
{
    public const string ProcessName = "RobloxPlayerBeta";

    public static int? FindNewPid(IReadOnlySet<int> before, IReadOnlySet<int> after)
    {
        int? found = null;
        foreach (var p in after)
        {
            if (before.Contains(p)) continue;
            if (found != null) return null;
            found = p;
        }
        return found;
    }

    public static double CpuPercent(TimeSpan cpuBefore, TimeSpan cpuNow, TimeSpan wall, int cores)
    {
        if (wall <= TimeSpan.Zero) return 0;
        return Math.Clamp((cpuNow - cpuBefore) / (wall * cores) * 100, 0, 100);
    }

    /// <summary>Affinity mask giving window <paramref name="index"/> its own 2 cores (wrapping), so N windows can't all max every core.</summary>
    public static long LowCpuMask(int index, int cores)
    {
        cores = Math.Clamp(cores, 1, 64);
        var pairs = (cores + 1) / 2;
        var first = index % pairs * 2;
        long mask = 1L << first;
        if (first + 1 < cores) mask |= 1L << (first + 1);
        return mask;
    }

    public static string LogsDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "logs");

    // the log appears a few seconds after the process; launches are 20s apart, so 15s can't reach the next window's log
    internal static IEnumerable<FileInfo> LogsFor(DateTime startedUtc, string logsDir) =>
        new DirectoryInfo(logsDir).EnumerateFiles("*_Player_*.log")
            .Where(f => f.CreationTimeUtc >= startedUtc.AddSeconds(-2) && f.CreationTimeUtc <= startedUtc.AddSeconds(15));

    /// <summary>True when Roblox's own log for the window started at <paramref name="startedUtc"/> says its sign-in was refused.
    /// A window can also close early because the user closed it, so closing early alone proves nothing.</summary>
    public static bool SignInRefused(DateTime startedUtc, string logsDir)
    {
        try
        {
            return LogsFor(startedUtc, logsDir).Any(f =>
                {
                    using var r = new StreamReader(new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
                    while (r.ReadLine() is { } line) if (line.Contains("WebLogin authentication is failed")) return true;
                    return false;
                });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } // no readable log: don't blame the account
    }

    public static IReadOnlySet<int> RobloxPids()
    {
        var procs = Process.GetProcessesByName(ProcessName);
        try { return procs.Select(p => p.Id).ToHashSet(); }
        finally { foreach (var p in procs) p.Dispose(); }
    }

    public static async Task<int?> WaitForNewPidAsync(IReadOnlySet<int> before, TimeSpan timeout)
    {
        var end = DateTime.UtcNow + timeout;
        while (true)
        {
            var pid = FindNewPid(before, RobloxPids());
            if (pid != null) return pid;
            if (DateTime.UtcNow >= end) return null;
            await Task.Delay(500);
        }
    }
}
