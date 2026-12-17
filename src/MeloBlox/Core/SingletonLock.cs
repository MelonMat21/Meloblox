namespace MeloBlox.Core;

/// <summary>Holds Roblox's single-instance names so multiple clients can run. Call TryAcquire from the UI thread only: a named Mutex is thread-affine.</summary>
public sealed class SingletonLock(string mutexName = "ROBLOX_singletonMutex", string eventName = "ROBLOX_singletonEvent") : IDisposable
{
    // Both names are held as owned mutexes: current Roblox opens ROBLOX_singletonEvent as a mutex,
    // so the old version (which made it an event) kept Roblox's own check failing and only one window stayed.
    public static readonly bool MultiLaunchSupported = true;

    readonly List<Mutex> _held = new();

    public bool Owned => _held.Count > 0;

    public bool TryAcquire()
    {
        if (Owned) return true;
        var got = new List<Mutex>();
        var ok = true;
        foreach (var name in new[] { mutexName, eventName })
        {
            try
            {
                var m = new Mutex(true, name, out var created);
                if (created) got.Add(m);
                else { m.Dispose(); ok = false; break; } // Roblox (or another copy) already has it
            }
            catch (Exception) { ok = false; break; } // never throw
        }
        if (ok) { _held.AddRange(got); return true; }
        foreach (var m in got) { try { m.ReleaseMutex(); } catch (Exception) { } m.Dispose(); }
        return false;
    }

    public void Dispose()
    {
        foreach (var m in _held) { try { m.ReleaseMutex(); } catch (Exception) { } m.Dispose(); }
        _held.Clear();
    }
}
