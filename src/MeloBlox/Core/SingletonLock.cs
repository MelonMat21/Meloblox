namespace MeloBlox.Core;

/// <summary>Holds Roblox's single-instance mutex+event so multiple clients can run. Call TryAcquire from the UI thread only: a named Mutex is thread-affine.</summary>
public sealed class SingletonLock(string mutexName = "ROBLOX_singletonMutex", string eventName = "ROBLOX_singletonEvent") : IDisposable
{
    public const bool MultiLaunchSupported = true;

    Mutex? _mutex;
    EventWaitHandle? _event;

    public bool Owned => _mutex != null;

    public bool TryAcquire()
    {
        if (Owned) return true;
        var m = new Mutex(true, mutexName, out var mNew);
        var e = new EventWaitHandle(false, EventResetMode.ManualReset, eventName, out var eNew);
        if (mNew && eNew) { _mutex = m; _event = e; return true; }
        if (mNew) m.ReleaseMutex();
        m.Dispose();
        e.Dispose();
        return false;
    }

    public void Dispose()
    {
        _event?.Dispose();
        if (_mutex != null) { _mutex.ReleaseMutex(); _mutex.Dispose(); }
        _mutex = null; _event = null;
    }
}
