using System.Diagnostics;

namespace MeloBlox.Core;

/// <summary>Slows processes down for Low CPU and puts back exactly the settings they had before.</summary>
public sealed class CpuLimiter
{
    readonly Dictionary<int, (DateTime Started, IntPtr Affinity, ProcessPriorityClass Priority)> before = new();

    static IntPtr AllCores => (IntPtr)(Environment.ProcessorCount >= 64 ? -1L : (1L << Environment.ProcessorCount) - 1);

    public bool Limits(int pid) => before.ContainsKey(pid);

    public void Limit(Process p, long mask)
    {
        before.TryAdd(p.Id, (p.StartTime, p.ProcessorAffinity, p.PriorityClass));
        if (p.ProcessorAffinity != (IntPtr)mask) p.ProcessorAffinity = (IntPtr)mask;
        if (p.PriorityClass != ProcessPriorityClass.BelowNormal) p.PriorityClass = ProcessPriorityClass.BelowNormal;
    }

    /// <summary>For a window found after a restart: if a crash left it limited, its old settings are unknown, so it goes back to Windows' defaults.</summary>
    public void PickUp(Process p)
    {
        if (p.PriorityClass == ProcessPriorityClass.BelowNormal) before[p.Id] = (p.StartTime, AllCores, ProcessPriorityClass.Normal);
    }

    public void Restore(int pid)
    {
        if (!before.Remove(pid, out var old)) return;
        try
        {
            using var p = Process.GetProcessById(pid);
            if (p.StartTime != old.Started) return; // Windows reused the id
            p.ProcessorAffinity = old.Affinity;
            p.PriorityClass = old.Priority;
        }
        catch (Exception) { } // exited
    }

    public void RestoreAll() { foreach (var pid in before.Keys.ToList()) Restore(pid); }
}
