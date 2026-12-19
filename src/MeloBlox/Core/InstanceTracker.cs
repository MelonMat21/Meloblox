using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace MeloBlox.Core;

public record TrackedInstance(long UserId, int Pid, string GameName, DateTime StartedUtc, LaunchTarget? Target = null);

public enum WindowState { Starting, Home, Joining, InGame, Verify, VerifyFailed, Disconnected }

/// <summary>Follows one Roblox window's log: what the window is doing, and which account joined which game.</summary>
public sealed class WindowLog(DateTime startedUtc, string logsDir, int pid = 0, Func<string, IReadOnlyList<int>?>? usersOf = null)
{
    static readonly Regex Join = new(@"game_join_loadtime: placeid:(\d+),.*userid:(\d+)", RegexOptions.Compiled);
    static readonly Regex Kicked = new(@"setting replicator disconnect reason to (\d+)", RegexOptions.Compiled);
    // the join line above comes before the connection is made, so a server that never answers looks like "in game" without this
    static readonly Regex NoServer = new(@"Failed to connect to server .*Disconnect code: (\d+)", RegexOptions.Compiled);
    string? path;
    Task<string?>? finding;
    long pos;
    WindowState beforeCheck;

    /// <summary>Follows a known log from <paramref name="from"/> on.</summary>
    public WindowLog(string logPath, long from) : this(default(DateTime), "") { path = logPath; pos = from; }

    public WindowState State { get; private set; }
    /// <summary>Why it disconnected, in a few words.</summary>
    public string Reason { get; private set; } = "";
    /// <summary>Disconnected because the game's server never let it in (Roblox's "Connection Failed", error 279), not kicked from a game.</summary>
    public bool ConnectFailed => State == WindowState.Disconnected && neverIn;
    bool neverIn;
    /// <summary>The game it's in right now, also after a teleport or a switch inside Roblox; 0 when it isn't in one.</summary>
    public long CurrentPlace => State == WindowState.InGame ? lastPlace : 0;
    long lastPlace;
    public bool Found => path != null;
    /// <summary>Roblox refused this window's sign-in.</summary>
    public bool Refused { get; private set; }
    /// <summary>The window couldn't reach Roblox to sign in (connection or DNS). Its log then also says the sign-in failed, but that's no refusal.</summary>
    public bool NoConnection { get; private set; }

    // Two Roblox copies can start seconds apart (My Roblox, a tray copy), so the time alone can pick the other one's log
    string? Find()
    {
        var unsure = new List<FileInfo>();
        foreach (var f in InstanceTracker.LogsFor(startedUtc, logsDir, 60).OrderBy(f => f.CreationTimeUtc))
        {
            var users = pid == 0 ? null : (usersOf ?? FileUsers.Pids)(f.FullName);
            if (users == null) unsure.Add(f);
            else if (users.Contains(pid)) return f.FullName;
        }
        // Windows won't say who uses it: the time is right unless two copies started together, and better than no status at all
        return unsure.FirstOrDefault(f => f.CreationTimeUtc <= startedUtc.AddSeconds(15))?.FullName;
    }

    /// <summary>Reads what was written since the last call; returns the newest join in it, or null.</summary>
    public (long UserId, long PlaceId)? ReadNew()
    {
        try
        {
            if (path == null)
            {
                if (pid == 0) path = Find();
                else if (finding is not { IsCompleted: true }) finding ??= Task.Run(Find); // slow: the next call picks it up
                else { path = finding.IsCompletedSuccessfully ? finding.Result : null; finding = null; }
                if (path == null) return null;
            }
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
        if (Join.Match(line) is { Success: true } j && long.TryParse(j.Groups[2].Value, out var user) && long.TryParse(j.Groups[1].Value, out var place))
        {
            State = WindowState.InGame;
            lastPlace = place;
            return (user, place);
        }
        if (Kicked.Match(line) is { Success: true } k) Disconnect(k.Groups[1].Value == "278" ? "AFK" : $"error {k.Groups[1].Value}");
        else if (NoServer.Match(line) is { Success: true } n) Disconnect(n.Groups[1].Value, true);
        else if (line.Contains("Lost connection with reason")) Disconnect(line.Contains("another device") ? "error 276" : "connection lost");
        // a check that Roblox solves by itself is never "displayed", so only this one needs you
        else if (line.Contains("\"feature\":\"challengeDisplayed\""))
        {
            if (State is not (WindowState.Verify or WindowState.VerifyFailed)) beforeCheck = State;
            State = WindowState.Verify;
        }
        else if (line.Contains("\"feature\":\"challengeCompleted\"")) { if (State is WindowState.Verify or WindowState.VerifyFailed) State = beforeCheck; }
        else if (line.Contains("\"feature\":\"challengeInvalidated\"")) { if (State == WindowState.Verify) State = WindowState.VerifyFailed; }
        else if (line.Contains("WebLogin non-HTTP error")) NoConnection = true;
        else if (line.Contains("WebLogin authentication is failed")) Refused = !NoConnection;
        else if (line.Contains("] returnToLuaApp: ")) State = WindowState.Home;
        else if (line.Contains("] launchUGCGame: ")) State = WindowState.Joining;
        return null;
    }

    void Disconnect(string reason, bool noServer = false) { State = WindowState.Disconnected; Reason = reason; neverIn = noServer; }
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
    internal static IEnumerable<FileInfo> LogsFor(DateTime startedUtc, string logsDir, int seconds = 15) =>
        PlayerLogs(logsDir).Where(f => f.CreationTimeUtc >= startedUtc.AddSeconds(-2) && f.CreationTimeUtc <= startedUtc.AddSeconds(seconds));

    /// <summary>True while the next launch should wait for this window: a new window pops up in front and would interrupt a human check.
    /// A window that is still opening gets 90 seconds, so one that hangs can't block the queue.</summary>
    public static bool HoldsQueue(WindowState state, TimeSpan age) =>
        state == WindowState.Verify || state is WindowState.Starting or WindowState.Joining && age < TimeSpan.FromSeconds(90);

    static IEnumerable<FileInfo> PlayerLogs(string logsDir) =>
        new DirectoryInfo(logsDir).EnumerateFiles("*_Player_*.log").Where(f => !f.Name.Contains("CrashHandler"));

    /// <summary>When a Roblox copy sits in the tray, Roblox passes a launch to it and closes the new process; an update also replaces
    /// the process. This finds the logs with a sign-in since <paramref name="launchedUtc"/>, and where in them it starts.</summary>
    public static List<(string Path, long Pos)> FindHandoffs(DateTime launchedUtc, string logsDir)
    {
        var found = new List<(string, long)>();
        try
        {
            foreach (var f in PlayerLogs(logsDir).OrderByDescending(f => f.CreationTimeUtc))
            {
                using var s = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var start = s.Position = Math.Max(0, s.Length - 512 * 1024); // the sign-in is seconds old, so near the end
                using var r = new StreamReader(s, Encoding.Latin1); // one char per byte, so an index is a file position
                var text = r.ReadToEnd();
                var at = text.LastIndexOf("Received web login response", StringComparison.Ordinal);
                if (at < 0) continue;
                var line = text.LastIndexOf('\n', at) + 1;
                if (DateTime.TryParse(text[line..at].Split(',')[0], System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AdjustToUniversal, out var when) && when >= launchedUtc)
                    found.Add((f.FullName, start + line));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // try again on the next check
        return found;
    }

    /// <summary>True when Roblox's own log for the window started at <paramref name="startedUtc"/> says its sign-in was refused.
    /// A window can also close early because the user closed it, so closing early alone proves nothing.</summary>
    public static bool SignInRefused(DateTime startedUtc, string logsDir)
    {
        try
        {
            return LogsFor(startedUtc, logsDir).Any(f =>
                {
                    using var r = new StreamReader(new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
                    while (r.ReadLine() is { } line)
                        if (line.Contains("WebLogin non-HTTP error")) return false; // no connection: Roblox never answered
                        else if (line.Contains("WebLogin authentication is failed")) return true;
                    return false;
                });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } // no readable log: don't blame the account
    }

    /// <summary>The Roblox window that took a launch made at <paramref name="launchedUtc"/>, with its log; never one of <paramref name="known"/>. Slow: run it off the UI thread.</summary>
    public static (int Pid, DateTime StartedUtc, WindowLog Log)? FindHandoffWindow(DateTime launchedUtc, string logsDir, IReadOnlySet<int> known)
    {
        foreach (var log in FindHandoffs(launchedUtc, logsDir))
        foreach (var pid in (FileUsers.Pids(log.Path) ?? []).Where(p => !known.Contains(p)))
            try
            {
                using var p = Process.GetProcessById(pid);
                if (p.ProcessName == ProcessName) return (pid, p.StartTime.ToUniversalTime(), new WindowLog(log.Path, log.Pos));
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { } // exited
        return null;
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
