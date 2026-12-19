using MeloBlox.Core;
using MeloBlox.UI;

namespace MeloBlox;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // --my-roblox (desktop Roblox Player icon): open your own Roblox next to MeloBlox's windows
        var myRoblox = args.Contains("--my-roblox");
        using var single = new Mutex(true, "MeloBlox_SingleInstance", out var first);
        if (!first)
        {
            if (!myRoblox) { MessageBox.Show("MeloBlox is already open.", "MeloBlox"); return; }
            // MeloBlox is open and holds Roblox's lock: just start your Roblox
            try { Launcher.LaunchMyRobloxAsync(new RobloxApi()).GetAwaiter().GetResult(); }
            catch (UpdateWouldCloseWindowsException) { MessageBox.Show("Roblox has an update, and installing it closes every open Roblox window. Close them all first (also in the tray by the clock).", "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch (Exception) { MessageBox.Show("Couldn't start Roblox. Is it installed?", "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            return;
        }
        ApplicationConfiguration.Initialize();
        LoginForm.SweepStale();
        using var singleton = new SingletonLock();
        // taken before any Roblox starts (also when opened from the icon), or only one Roblox window can run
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
        var form = new MainForm(store, data, readOnly, singleton);
        if (myRoblox) form.Shown += async (_, _) => await form.OpenMyRobloxAsync();
        Application.Run(form);
    }
}
