using System.Diagnostics;
using MeloBlox.Core;

namespace MeloBlox.UI;

public sealed class MainForm : Form
{
    static readonly Color Bg = ColorTranslator.FromHtml("#1F1F1F");
    static readonly Color Tint = ColorTranslator.FromHtml("#1B2A3F");
    static readonly Color Sel = ColorTranslator.FromHtml("#2D3F5A");
    static readonly Color Head = ColorTranslator.FromHtml("#2A2A2A");

    internal AppData Data;
    internal Store Store;
    internal bool ReadOnly;
    internal RobloxApi Api = new();
    internal SingletonLock Lock;
    /// <summary>Running Roblox windows by UserId (memory only). Task 6 adds entries via Track.</summary>
    readonly Dictionary<long, TrackedInstance> tracked = new();
    readonly Dictionary<int, (TimeSpan Cpu, DateTime At)> cpuSamples = new();
    readonly Dictionary<long, (double Cpu, double MemMb)> stats = new();
    readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 1000 };
    readonly ListViewGroup gRun = new("Running (0)"), gNot = new("Not running (0)");

    readonly TextBox linkBox = new() { Width = 260, PlaceholderText = "Game link or place id" };
    readonly Button launchButton = new() { Text = "Launch", Enabled = false, AutoSize = true };
    readonly Button serversButton = new() { Text = "Servers…", Enabled = false, AutoSize = true };
    readonly Button saveFavoriteButton = new() { Text = "Save as favorite", Enabled = false, AutoSize = true };
    readonly Button addButton = new() { Text = "Add account", AutoSize = true };
    readonly Button removeButton = new() { Text = "Remove account", AutoSize = true };
    readonly ListView accountList = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, OwnerDraw = true,
        HideSelection = false, BorderStyle = BorderStyle.None, MultiSelect = false,
    };
    readonly ListView favoritesList = new()
    {
        Dock = DockStyle.Right, Width = 200, View = View.List, BorderStyle = BorderStyle.None,
    };
    readonly Label statusLabel = new() { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft };
    readonly ContextMenuStrip menu = new();
    readonly ToolStripMenuItem launchItem = new("Launch") { Enabled = false };
    readonly ToolStripMenuItem endItem = new("End Roblox") { Enabled = false };
    readonly ToolStripMenuItem removeItem = new("Remove account");

    internal MainForm(Store store, AppData data, bool readOnly, SingletonLock singleton)
    {
        Store = store; Data = data; ReadOnly = readOnly; Lock = singleton;
        Text = "MeloBlox";
        Size = new Size(1000, 560);
        BackColor = Bg; ForeColor = Color.White;

        foreach (var (t, w) in new[] { ("Name", 240), ("Status", 100), ("Game", 180), ("CPU", 70), ("Memory", 90), ("Running time", 100) })
            accountList.Columns.Add(t, w);
        accountList.BackColor = Bg; accountList.ForeColor = Color.White;
        favoritesList.BackColor = Bg; favoritesList.ForeColor = Color.White;
        statusLabel.BackColor = Head;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(6), BackColor = Bg };
        bar.Controls.AddRange([linkBox, launchButton, serversButton, saveFavoriteButton, addButton, removeButton]);
        foreach (var b in new[] { launchButton, serversButton, saveFavoriteButton, addButton, removeButton })
        { b.FlatStyle = FlatStyle.Flat; b.ForeColor = Color.White; b.BackColor = Head; }
        linkBox.BackColor = Head; linkBox.ForeColor = Color.White;

        Controls.Add(accountList); // fill first so docked edges are laid out around it
        Controls.Add(favoritesList);
        Controls.Add(bar);
        Controls.Add(statusLabel);

        menu.Items.AddRange([launchItem, endItem, removeItem]);
        accountList.ContextMenuStrip = menu;

        accountList.DrawColumnHeader += (_, e) =>
        {
            using var br = new SolidBrush(Head);
            e.Graphics.FillRectangle(br, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Header!.Text, accountList.Font, e.Bounds, Color.White,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
        accountList.DrawItem += (_, e) => { }; // all drawing happens per sub-item
        accountList.DrawSubItem += DrawSubItem;
        accountList.SelectedIndexChanged += (_, _) => UpdateEnabled();
        addButton.Click += async (_, _) => await AddAccountAsync();
        removeButton.Click += (_, _) => RemoveSelected();
        removeItem.Click += (_, _) => RemoveSelected();

        endItem.Click += (_, _) => EndSelected();
        accountList.Groups.AddRange([gRun, gNot]);
        refreshTimer.Tick += (_, _) => RefreshLive();
        refreshTimer.Start();
        FormClosed += (_, _) => refreshTimer.Dispose();

        UpdateEnabled();
        RefreshAccountRows();
        RefreshFavorites();
        UpdateStatus();
    }

    void DrawSubItem(object? s, DrawListViewSubItemEventArgs e)
    {
        var selected = e.Item!.Selected;
        var back = selected ? Sel : e.ColumnIndex is 3 or 4 ? Tint : Bg;
        using (var br = new SolidBrush(back)) e.Graphics.FillRectangle(br, e.Bounds);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.Left;
        if (e.ColumnIndex >= 3) flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Right;
        var r = Rectangle.Inflate(e.Bounds, -4, 0);
        TextRenderer.DrawText(e.Graphics, e.SubItem!.Text, accountList.Font, r, Color.White, flags);
    }

    Account? SelectedAccount => accountList.SelectedItems.Count > 0 ? (Account?)accountList.SelectedItems[0].Tag : null;

    void UpdateEnabled()
    {
        addButton.Enabled = !ReadOnly;
        removeButton.Enabled = removeItem.Enabled = !ReadOnly && SelectedAccount != null;
        endItem.Enabled = SelectedAccount is { } a && tracked.ContainsKey(a.UserId);
    }

    internal void RefreshAccountRows()
    {
        var selKey = accountList.SelectedItems.Count > 0 ? accountList.SelectedItems[0].Name : null;
        accountList.BeginUpdate();
        accountList.Items.Clear();
        foreach (var a in Data.Accounts)
        {
            var item = new ListViewItem(["", "", "", "", "", ""]) { Name = a.UserId.ToString(), Tag = a };
            ApplyRow(item, a);
            accountList.Items.Add(item);
            if (item.Name == selKey) item.Selected = true;
        }
        UpdateGroupHeaders();
        accountList.EndUpdate();
    }

    /// <summary>Sets one row's cells and group from tracked state, in place.</summary>
    void ApplyRow(ListViewItem item, Account a)
    {
        var running = tracked.TryGetValue(a.UserId, out var t);
        item.Group = running ? gRun : gNot;
        item.Text = $"{a.DisplayName} (@{a.Username})";
        var s = item.SubItems;
        s[1].Text = a.NeedsRelogin ? "⚠ Re-login" : running ? "Running" : "Not running";
        if (running && stats.TryGetValue(a.UserId, out var st))
        {
            var up = DateTime.UtcNow - t!.StartedUtc;
            s[2].Text = t.GameName;
            s[3].Text = $"{st.Cpu:0.0}%";
            s[4].Text = $"{st.MemMb:0.0} MB";
            s[5].Text = $"{(int)up.TotalHours}:{up:mm\\:ss}";
        }
        else { s[2].Text = s[3].Text = s[4].Text = s[5].Text = ""; }
    }

    void UpdateGroupHeaders()
    {
        var n = accountList.Items.Cast<ListViewItem>().Count(i => i.Group == gRun);
        gRun.Header = $"Running ({n})";
        gNot.Header = $"Not running ({accountList.Items.Count - n})";
    }

    /// <summary>Starts tracking a launched window; replaces any earlier entry for the same account.</summary>
    internal void Track(TrackedInstance t)
    {
        if (tracked.TryGetValue(t.UserId, out var old)) cpuSamples.Remove(old.Pid);
        tracked[t.UserId] = t;
        RefreshLive();
    }

    void Drop(long userId)
    {
        if (tracked.Remove(userId, out var t)) cpuSamples.Remove(t.Pid);
        stats.Remove(userId);
    }

    void RefreshLive()
    {
        var cores = Environment.ProcessorCount;
        foreach (var t in tracked.Values.ToList())
        {
            try
            {
                using var p = Process.GetProcessById(t.Pid);
                if (p.HasExited || p.ProcessName != InstanceTracker.ProcessName) { Drop(t.UserId); continue; }
                var now = DateTime.UtcNow;
                var cpu = p.TotalProcessorTime;
                var pct = cpuSamples.TryGetValue(t.Pid, out var last)
                    ? InstanceTracker.CpuPercent(last.Cpu, cpu, now - last.At, cores) : 0; // first sample is 0.0%
                cpuSamples[t.Pid] = (cpu, now);
                stats[t.UserId] = (pct, p.WorkingSet64 / 1024.0 / 1024.0);
            }
            catch (Exception) { Drop(t.UserId); } // gone or access denied
        }
        foreach (ListViewItem item in accountList.Items)
            if (item.Tag is Account a) ApplyRow(item, a);
        UpdateGroupHeaders();
        accountList.Invalidate();
        UpdateEnabled();
    }

    void EndSelected()
    {
        if (SelectedAccount is not { } a || !tracked.TryGetValue(a.UserId, out var t)) return;
        if (MessageBox.Show(this, $"End Roblox for {a.DisplayName}?", "End Roblox", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            using var p = Process.GetProcessById(t.Pid);
            if (p.ProcessName == InstanceTracker.ProcessName) p.Kill(); // PID-reuse guard
        }
        catch (Exception) { } // already exited or access denied: just drop it
        Drop(a.UserId);
        RefreshLive();
    }

    void RefreshFavorites()
    {
        favoritesList.Items.Clear();
        foreach (var f in Data.Favorites) favoritesList.Items.Add(new ListViewItem(f.Name) { Tag = f });
    }

    void UpdateStatus()
    {
        statusLabel.Text = (SingletonLock.MultiLaunchSupported ? Lock.Owned ? "Multi-launch on" : "Close Roblox to enable multi-launch" : "Multi-launch unavailable")
            + (ReadOnly ? "  |  Read-only: data file is corrupt, changes will not be saved" : "");
    }

    /// <summary>The only place that writes the store. False when read-only or the write failed.</summary>
    internal bool Save()
    {
        if (ReadOnly) return false;
        try { Store.Save(Data); return true; }
        catch (Exception)
        {
            MessageBox.Show(this, "Could not save your data file. Your change was not kept.", "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    async Task AddAccountAsync()
    {
        if (ReadOnly) return;
        var prev = Data.Accounts.ToList();
        try
        {
            var cookie = await LoginForm.ShowLoginAsync(this);
            if (cookie == null) return;
            var (id, name, display) = await Api.GetAuthenticatedUserAsync(cookie);
            var acc = new Account(id, name, display, Store.Protect(cookie)); // NeedsRelogin cleared
            var i = Data.Accounts.FindIndex(a => a.UserId == id);
            if (i >= 0) Data.Accounts[i] = acc; else Data.Accounts.Add(acc);
            if (!Save()) Data.Accounts = prev;
            RefreshAccountRows();
        }
        catch (Exception) // never surface ex.Message: it could carry request details
        {
            Data.Accounts = prev;
            MessageBox.Show(this, "Could not add account. Check your connection and try again.", "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void RemoveSelected()
    {
        if (ReadOnly || SelectedAccount is not { } a) return;
        if (MessageBox.Show(this, $"Remove {a.DisplayName} (@{a.Username})?", "Remove account", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var prev = Data.Accounts.ToList();
        Data.Accounts.RemoveAll(x => x.UserId == a.UserId);
        if (!Save()) Data.Accounts = prev;
        RefreshAccountRows();
    }
}
