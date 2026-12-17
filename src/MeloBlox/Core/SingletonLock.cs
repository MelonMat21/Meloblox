namespace MeloBlox.Core;

/// <summary>Holds Roblox's single-instance mutex+event so multiple clients can run. Call TryAcquire from the UI thread only: a named Mutex is thread-affine.</summary>
public sealed class SingletonLock(string mutexName = "ROBLOX_singletonMutex", string eventName = "ROBLOX_singletonEvent") : IDisposable
{
    // the lock trick no longer gives a second window on current Roblox (user check, 2026-12-17); set true if that changes
    public static readonly bool MultiLaunchSupported = false;

    Mutex? _mutex;
    EventWaitHandle? _event;

    public bool Owned => _mutex != null;

    public bool TryAcquire()
    {
        if (Owned) return true;
        Mutex? m = null; EventWaitHandle? e = null; var mNew = false;
        try
        {
            m = new Mutex(true, mutexName, out mNew);
            e = new EventWaitHandle(false, EventResetMode.ManualReset, eventName, out var eNew);
            if (mNew && eNew) { _mutex = m; _event = e; return true; }
        }
        catch (Exception) { } // never throw: fall through and release
        try { if (mNew) m?.ReleaseMutex(); } catch (Exception) { }
        m?.Dispose();
        e?.Dispose();
        return false;
    }

    public void Dispose()
    {
        _event?.Dispose();
        if (_mutex != null) { _mutex.ReleaseMutex(); _mutex.Dispose(); }
        _mutex = null; _event = null;
    }
}
