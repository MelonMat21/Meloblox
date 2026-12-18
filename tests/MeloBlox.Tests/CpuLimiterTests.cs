using System.Diagnostics;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public class CpuLimiterTests
{
    [Fact]
    public void Restore_PutsBackTheSettingsFromBefore()
    {
        using var p = Process.Start(new ProcessStartInfo("ping", "-n 60 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;
        try
        {
            var cores = p.ProcessorAffinity;
            p.PriorityClass = ProcessPriorityClass.AboveNormal; // your own choice, not Windows' default
            var cpu = new CpuLimiter();
            cpu.Limit(p, 1);
            cpu.Limit(p, 1); // every second: must not save the limited settings as the old ones
            p.Refresh();
            Assert.Equal((1, ProcessPriorityClass.BelowNormal), ((int)p.ProcessorAffinity, p.PriorityClass));
            cpu.RestoreAll();
            p.Refresh();
            Assert.Equal((cores, ProcessPriorityClass.AboveNormal), (p.ProcessorAffinity, p.PriorityClass));
            Assert.False(cpu.Limits(p.Id));

            cpu.PickUp(p); // not slowed down: nothing to undo
            Assert.False(cpu.Limits(p.Id));
            p.PriorityClass = ProcessPriorityClass.BelowNormal; // left behind by a crash
            p.Refresh();
            cpu.PickUp(p);
            cpu.Restore(p.Id);
            p.Refresh();
            Assert.Equal(ProcessPriorityClass.Normal, p.PriorityClass);
        }
        finally { p.Kill(); }
    }
}
