using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MeloBlox.UI;

/// <summary>Hosts roblox.com/login in WebView2 and returns the .ROBLOSECURITY cookie.</summary>
public sealed class LoginForm : Form
{
    readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    readonly string _dir = Path.Combine(Path.GetTempPath(), $"MeloBlox-login-{Guid.NewGuid():N}");
    CoreWebView2Environment? _env;
    string? _cookie;
    readonly Func<string, Task<bool>> _accept;
    bool _checking;

    LoginForm(Func<string, Task<bool>> accept)
    {
        _accept = accept;
        Text = "Log in to Roblox";
        Size = Ui.Fit(this, 520, 720);
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(_web);
        Load += async (_, _) =>
        {
            try
            {
                _env = await CoreWebView2Environment.CreateAsync(null, _dir);
                await _web.EnsureCoreWebView2Async(_env);
                _web.CoreWebView2.NavigationCompleted += async (_, _) => await CheckAsync();
                _web.CoreWebView2.Navigate("https://www.roblox.com/login");
            }
            catch (Exception) when (IsDisposed) { } // closed before init finished
            catch (Exception)
            {
                // older or stripped-down Windows can lack WebView2; offer Microsoft's own installer page
                if (MessageBox.Show(this, "The login window needs Microsoft's free WebView2 Runtime, which this PC doesn't have.\n\nOpen Microsoft's download page now? Install it, then click Add account again.",
                    "MeloBlox", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true }); } catch (Exception) { }
                DialogResult = DialogResult.Cancel;
                Close();
            }
        };
    }

    async Task CheckAsync()
    {
        try
        {
            if (_cookie != null || _checking || IsDisposed || _web.IsDisposed || _web.CoreWebView2 == null) return;
            _checking = true;
            var cookies = await _web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com");
            var c = cookies.FirstOrDefault(x => x.Name == ".ROBLOSECURITY");
            if (c == null || string.IsNullOrEmpty(c.Value) || IsDisposed) return;
            if (!await _accept(c.Value) || IsDisposed) return; // not signed in yet: wait for the next page
            _cookie = c.Value;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception) { } // closed mid-check or transient error; next navigation retries
        finally { _checking = false; }
    }

    /// <summary>Delete leftover login profiles from crashed or locked runs.</summary>
    public static void SweepStale()
    {
        try
        {
            foreach (var d in Directory.GetDirectories(Path.GetTempPath(), "MeloBlox-login-*"))
                try { Directory.Delete(d, true); } catch (Exception) { }
        }
        catch (Exception) { }
    }

    /// <param name="accept">Checks a found cookie with Roblox; the window stays open until it returns true.</param>
    public static async Task<string?> ShowLoginAsync(IWin32Window owner, Func<string, Task<bool>> accept)
    {
        var f = new LoginForm(accept);
        f.ShowDialog(owner);
        var env = f._env;
        var exited = new TaskCompletionSource();
        if (env != null) env.BrowserProcessExited += (_, _) => exited.TrySetResult();
        else exited.TrySetResult();
        f._web.Dispose();
        f.Dispose();
        await Task.WhenAny(exited.Task, Task.Delay(5000)); // release file locks before deleting
        try { Directory.Delete(f._dir, true); } catch (Exception) { } // leftovers are swept at next startup
        return f._cookie;
    }
}
