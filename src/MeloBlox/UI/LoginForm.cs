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

    LoginForm()
    {
        Text = "Log in to Roblox";
        Size = new Size(520, 720);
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
                MessageBox.Show(this, "Could not start the login browser. Make sure the Microsoft Edge WebView2 Runtime is installed.",
                    "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error);
                DialogResult = DialogResult.Cancel;
                Close();
            }
        };
    }

    async Task CheckAsync()
    {
        try
        {
            if (_cookie != null || IsDisposed || _web.IsDisposed || _web.CoreWebView2 == null) return;
            var cookies = await _web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com");
            var c = cookies.FirstOrDefault(x => x.Name == ".ROBLOSECURITY");
            if (c == null || string.IsNullOrEmpty(c.Value) || IsDisposed) return;
            _cookie = c.Value;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception) { } // closed mid-check or transient WebView2 error; next navigation retries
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

    public static async Task<string?> ShowLoginAsync(IWin32Window owner)
    {
        var f = new LoginForm();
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
