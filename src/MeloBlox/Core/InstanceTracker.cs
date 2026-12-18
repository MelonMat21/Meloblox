using System.Diagnostics;

namespace MeloBlox.Core;

public record TrackedInstance(long UserId, int Pid, string GameName, DateTime StartedUtc);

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

    /// <summary>True when Roblox's own log for the window started at <paramref name="startedUtc"/> says its sign-in was refused.
    /// A window can also close early because the user closed it, so closing early alone proves nothing.</summary>
    public static bool SignInRefused(DateTime startedUtc, string logsDir)
    {
        try
        {
            // the log appears a few seconds after the process; launches are 20s apart, so 15s can't reach the next window's log
            return new DirectoryInfo(logsDir).EnumerateFiles("*_Player_*.log")
                .Where(f => f.CreationTimeUtc >= startedUtc.AddSeconds(-2) && f.CreationTimeUtc <= startedUtc.AddSeconds(15))
                .Any(f =>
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
