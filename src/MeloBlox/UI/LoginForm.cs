using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MeloBlox.UI;

/// <summary>Hosts roblox.com/login in WebView2 and returns the .ROBLOSECURITY cookie.</summary>
public sealed class LoginForm : Form
{
    readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    readonly string _dir = Path.Combine(Path.GetTempPath(), $"MeloBlox-login-{Guid.NewGuid():N}");
    string? _cookie;

    LoginForm()
    {
        Text = "Log in to Roblox";
        Size = new Size(520, 720);
        StartPosition = FormStartPosition.CenterParent;
        Controls.Add(_web);
        Load += async (_, _) =>
        {
            var env = await CoreWebView2Environment.CreateAsync(null, _dir);
            await _web.EnsureCoreWebView2Async(env);
            _web.CoreWebView2.NavigationCompleted += async (_, _) => await CheckAsync();
            _web.CoreWebView2.Navigate("https://www.roblox.com/login");
        };
    }

    async Task CheckAsync()
    {
        if (_cookie != null) return;
        var cookies = await _web.CoreWebView2.CookieManager.GetCookiesAsync("https://www.roblox.com");
        var c = cookies.FirstOrDefault(x => x.Name == ".ROBLOSECURITY");
        if (c == null || string.IsNullOrEmpty(c.Value)) return;
        _cookie = c.Value;
        DialogResult = DialogResult.OK;
        Close();
    }

    public static Task<string?> ShowLoginAsync(IWin32Window owner)
    {
        using var f = new LoginForm();
        f.ShowDialog(owner);
        f._web.Dispose();
        try { Directory.Delete(f._dir, true); } catch (IOException) { } // WebView2 may still hold files
        return Task.FromResult(f._cookie);
    }
}
