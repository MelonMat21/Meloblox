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
