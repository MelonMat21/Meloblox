using MeloBlox.Core;
using MeloBlox.UI;

namespace MeloBlox;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--my-roblox")) // desktop shortcut: open your own Roblox next to MeloBlox's windows
        {
            try { Launcher.Launch(Launcher.MyRobloxUri); }
            catch (Exception) { MessageBox.Show("Couldn't start Roblox. Is it installed?", "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            return;
        }
        using var single = new Mutex(true, "MeloBlox_SingleInstance", out var first);
        if (!first) { MessageBox.Show("MeloBlox is already open.", "MeloBlox"); return; }
        ApplicationConfiguration.Initialize();
        LoginForm.SweepStale();
        using var singleton = new SingletonLock();
        if (SingletonLock.MultiLaunchSupported) singleton.TryAcquire(); // UI thread: the mutex is thread-affine
        var store = new Store(Store.DefaultPath);
        AppData data;
        var readOnly = false;
        try { data = store.Load(); }
        catch (StoreCorruptException)
        {
            MessageBox.Show($"Could not read {Store.DefaultPath}. It is corrupt; MeloBlox will open read-only and will not save.",
                "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            data = new AppData();
            readOnly = true;
        }
        Application.Run(new MainForm(store, data, readOnly, singleton));
    }
}
