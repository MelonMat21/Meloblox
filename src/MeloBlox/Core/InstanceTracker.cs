using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace MeloBlox.Core;

public record TrackedInstance(long UserId, int Pid, string GameName, DateTime StartedUtc);

public enum WindowState { Starting, Home, Joining, InGame, Verify, VerifyFailed, Disconnected }

/// <summary>Follows one Roblox window's log: what the window is doing, and which account joined which game.</summary>
public sealed class WindowLog(DateTime startedUtc, string logsDir)
{
    static readonly Regex Join = new(@"game_join_loadtime: placeid:(\d+),.*userid:(\d+)", RegexOptions.Compiled);
    static readonly Regex Kicked = new(@"setting replicator disconnect reason to (\d+)", RegexOptions.Compiled);
    string? path;
    long pos;
    WindowState beforeCheck;

    public WindowState State { get; private set; }
    /// <summary>Why it disconnected, in a few words.</summary>
    public string Reason { get; private set; } = "";

    /// <summary>Reads what was written since the last call; returns the newest join in it, or null.</summary>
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
            (long, long)? join = null;
            foreach (var line in Encoding.UTF8.GetString(bytes).Split('\n')) join = Apply(line) ?? join;
            return join;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    (long, long)? Apply(string line)
    {
        if (Join.Match(line) is { Success: true } j)
        {
            State = WindowState.InGame;
            return (long.Parse(j.Groups[2].Value), long.Parse(j.Groups[1].Value));
        }
        if (Kicked.Match(line) is { Success: true } k) Disconnect(k.Groups[1].Value == "278" ? "AFK" : $"error {k.Groups[1].Value}");
        else if (line.Contains("Lost connection with reason")) Disconnect(line.Contains("another device") ? "error 276" : "connection lost");
        // a check that Roblox solves by itself is never "displayed", so only this one needs you
        else if (line.Contains("\"feature\":\"challengeDisplayed\""))
        {
            if (State is not (WindowState.Verify or WindowState.VerifyFailed)) beforeCheck = State;
            State = WindowState.Verify;
        }
        else if (line.Contains("\"feature\":\"challengeCompleted\"")) { if (State is WindowState.Verify or WindowState.VerifyFailed) State = beforeCheck; }
        else if (line.Contains("\"feature\":\"challengeInvalidated\"")) { if (State == WindowState.Verify) State = WindowState.VerifyFailed; }
        else if (line.Contains("] returnToLuaApp: ")) State = WindowState.Home;
        else if (line.Contains("] launchUGCGame: ")) State = WindowState.Joining;
        return null;
    }

    void Disconnect(string reason) { State = WindowState.Disconnected; Reason = reason; }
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
