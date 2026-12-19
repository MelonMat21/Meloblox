using System.ComponentModel;
using System.Diagnostics;
using MeloBlox.Core;

namespace MeloBlox.UI;

public sealed class MainForm : Form
{
    static readonly Color Bg = ColorTranslator.FromHtml("#1F1F1F");
    static readonly Color Tint = ColorTranslator.FromHtml("#1B2A3F");
    static readonly Color Sel = ColorTranslator.FromHtml("#2D3F5A");
    static readonly Color Head = ColorTranslator.FromHtml("#2A2A2A");
    static readonly Color Accent = ColorTranslator.FromHtml("#2D6CDF");
    static readonly Color Muted = ColorTranslator.FromHtml("#9A9A9A");
    static readonly Color Good = ColorTranslator.FromHtml("#4CC38A");
    static readonly Color Bad = ColorTranslator.FromHtml("#F0716B");
    static readonly Color Warn = ColorTranslator.FromHtml("#E5A84B");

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

    readonly TextBox linkBox = new() { PlaceholderText = "Paste a game link, or leave empty for Roblox home" };
    readonly Button launchButton = new() { Text = "Launch", Enabled = false, AutoSize = true };
    readonly Button serversButton = new() { Text = "Servers…", AutoSize = true };
    readonly Button saveFavoriteButton = new() { Text = "Save as favorite", Enabled = false, AutoSize = true };
    readonly Button addButton = new() { Text = "Add account", AutoSize = true };
    readonly Button removeButton = new() { Text = "Remove account", AutoSize = true };
    readonly Button myRobloxButton = new() { Text = "My Roblox", AutoSize = true };
    readonly Button rejoinButton = new() { Text = "Rejoin", AutoSize = true, Enabled = false };
    readonly Button endButton = new() { Text = "End Roblox", AutoSize = true, Enabled = false };
    readonly Button hideButton = new() { Text = "Hide", AutoSize = true, Enabled = false };
    readonly Button hideAllButton = new() { Text = "Hide all", AutoSize = true, Enabled = false };
    readonly Dictionary<long, IntPtr> hidden = new(); // Windows reports no main window for a hidden one, so keep its handle
    readonly NotifyIcon notify = new() { Text = "MeloBlox", Icon = SystemIcons.Application };
    long notifyUser; // whose window the last notification was about
    readonly ToolTip tips = new() { AutoPopDelay = 15000 };
    readonly CheckBox lowCpuBox = new() { Text = "Low CPU", AutoSize = true, ForeColor = Color.White, Padding = new Padding(4, 4, 0, 0) };
    readonly CpuLimiter cpuLimiter = new();
    readonly CheckBox antiAfkBox = new() { Text = "Anti-AFK", AutoSize = true, ForeColor = Color.White, Padding = new Padding(4, 4, 0, 0) };
    readonly Button spotButton = new() { Text = "Set click spot", AutoSize = true };
    readonly Button discordButton = new() { Text = "Discord", AutoSize = true };
    DiscordWebhook? discord;
    DiscordBot? bot;
    readonly ContextMenuStrip discordMenu = new();
    readonly ToolStripMenuItem alertsItem = new(), botItem = new();
    readonly HashSet<long> closedByItself = new(); // what /rejoin brings back when no account is given
    PointF? afkSpot; // where Anti-AFK clicks, as a fraction of the window; null = tap Space
    readonly System.Windows.Forms.Timer afkTimer = new() { Interval = (int)AntiAfk.Interval.TotalMilliseconds };
    readonly ListView accountList = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, OwnerDraw = true,
        HideSelection = false, BorderStyle = BorderStyle.None, MultiSelect = false,
    };
    readonly ListView favoritesList = new()
    {
        Dock = DockStyle.Fill, View = View.List, BorderStyle = BorderStyle.None,
    };
    readonly Label statusLabel = new() { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleLeft };
    readonly ContextMenuStrip menu = new();
    readonly ToolStripMenuItem launchItem = new("Launch") { Enabled = false };
    readonly ToolStripMenuItem endItem = new("End Roblox") { Enabled = false };
    readonly ToolStripMenuItem removeItem = new("Remove account");
    readonly ContextMenuStrip favMenu = new();
    readonly ToolStripMenuItem removeFavItem = new("Remove favorite");
    readonly SemaphoreSlim launchGate = new(1, 1);
    DateTime lastLaunchUtc = DateTime.MinValue;
    readonly Dictionary<long, LaunchTarget> lastTargets = new(); // what each account last launched into, for Rejoin
    readonly Dictionary<long, WindowLog> logs = new();
    readonly HashSet<long> wrongAccount = new(); // accounts whose window joined a game as somebody else
    DateTime lastLogCheckUtc;
    readonly Dictionary<long, CancellationTokenSource> queued = new(); // launches still waiting their turn: these can be cancelled
    readonly HashSet<long> starting = new(); // accounts whose window we're still waiting for
    readonly Dictionary<long, (DateTime LaunchedUtc, string Game)> handedOff = new(); // launches Roblox passed to its tray copy; waiting to find that window
    readonly Dictionary<long, DateTime> connectRetryUtc = new(); // when MeloBlox last rejoined an account by itself after a failed connection
    bool adopting, nudging, cpuDenied;
    readonly HashSet<long> retried = new(); // launched a second time by itself after a connection problem
    DateTime lastNudgeUtc;
    int launchSeq;

    internal MainForm(Store store, AppData data, bool readOnly, SingletonLock singleton)
    {
        Store = store; Data = data; ReadOnly = readOnly; Lock = singleton;
        Text = "MeloBlox";
        int S(int px) => LogicalToDeviceUnits(px); // sizes below are at 100% display scaling
        Size = Ui.Fit(this, 1240, 640);
        MinimumSize = Ui.Fit(this, 760, 420);
        linkBox.Width = S(380); statusLabel.Height = S(26);
        Font = new Font("Segoe UI", 10f);
        BackColor = Bg; ForeColor = Color.White;
        accountList.SmallImageList = new ImageList { ImageSize = new Size(1, S(30)) }; // taller rows
        accountList.HandleCreated += (_, _) => SetWindowTheme(accountList.Handle, "DarkMode_ItemsView", null); // readable group headers and dark scrollbar

        foreach (var (t, w) in new[] { ("Account", 230), ("Status", 215), ("Game", 170), ("CPU", 70), ("Memory", 95), ("Running time", 110), ("Window", 80) })
            accountList.Columns.Add(t, S(w));
        accountList.Columns.Add("", 0); // spacer: fills the header strip right of the last column
        foreach (var ev in new Action<EventHandler>[] { h => accountList.SizeChanged += h, h => accountList.ClientSizeChanged += h, h => accountList.HandleCreated += h })
            ev((_, _) => FitSpacer());
        accountList.Layout += (_, _) => FitSpacer();
        accountList.ColumnWidthChanged += (_, _) => FitSpacer();
        FitSpacer();
        accountList.BackColor = Bg; accountList.ForeColor = Color.White;
        favoritesList.BackColor = Bg; favoritesList.ForeColor = Color.White;
        statusLabel.BackColor = Head;

        FlowLayoutPanel Row(string caption, params Control[] items)
        {
            var row = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 6, 8, 0), BackColor = Bg };
            row.Controls.Add(new Label { Text = caption, AutoSize = false, Size = new Size(S(76), S(32)), TextAlign = ContentAlignment.MiddleLeft, ForeColor = Muted });
            row.Controls.AddRange(items);
            return row;
        }
        var gameRow = Row("Game", linkBox, launchButton, serversButton, saveFavoriteButton);
        var accountRow = Row("Account", addButton, removeButton, rejoinButton, endButton, hideButton, hideAllButton, myRobloxButton, lowCpuBox, antiAfkBox, spotButton, discordButton);
        accountRow.Padding = new Padding(8, 2, 8, 8);
        linkBox.Margin = new Padding(3, 6, 3, 3);
        lowCpuBox.CheckedChanged += (_, _) => { Data.LowCpu = lowCpuBox.Checked; Save(tell: false); RefreshLive(); };
        antiAfkBox.CheckedChanged += (_, _) =>
        {
            afkTimer.Interval = (int)AntiAfk.Interval.TotalMilliseconds;
            afkTimer.Enabled = antiAfkBox.Checked;
            lastNudgeUtc = DateTime.UtcNow;
            Data.AntiAfk = antiAfkBox.Checked; Save(tell: false);
            UpdateStatus(antiAfkBox.Checked ? $"Anti-AFK on: every 10 min each window gets {AfkAction}" : "Anti-AFK off");
        };
        afkTimer.Tick += async (_, _) => await NudgeAllAsync();
        spotButton.Click += async (_, _) => await PickSpotAsync();
        discordMenu.Items.AddRange([alertsItem, botItem]);
        discordButton.Click += (_, _) => discordMenu.Show(discordButton, new Point(0, discordButton.Height));
        alertsItem.Click += async (_, _) => await ConnectDiscordAsync();
        botItem.Click += async (_, _) => await ConnectBotAsync();
        FormClosed += (_, _) => afkTimer.Dispose();
        foreach (var b in new[] { launchButton, serversButton, saveFavoriteButton, addButton, removeButton, rejoinButton, endButton, hideButton, hideAllButton, myRobloxButton, spotButton, discordButton })
        { b.FlatStyle = FlatStyle.Flat; b.ForeColor = Color.White; b.BackColor = Head; b.Padding = new Padding(6, 2, 6, 2); b.FlatAppearance.BorderColor = ColorTranslator.FromHtml("#444444"); }
        launchButton.BackColor = Accent; launchButton.FlatAppearance.BorderColor = Accent; // the main action
        tips.SetToolTip(linkBox, "Paste a Roblox game or server link. Leave it empty to open Roblox home, or the favorite you picked.");
        tips.SetToolTip(launchButton, "Start the selected account. Double-clicking an account does the same, brings its window to the front, or rejoins it if it was disconnected.");
        tips.SetToolTip(serversButton, "Pick a specific server of the game in the link.");
        tips.SetToolTip(saveFavoriteButton, "Save the game in the link to Favorites on the right.");
        tips.SetToolTip(addButton, "Sign in to a Roblox account and add it to the list.");
        tips.SetToolTip(removeButton, "Remove the selected account from MeloBlox. Its window keeps running.");
        tips.SetToolTip(rejoinButton, "After a join error, use this instead of Roblox's Retry: restarts the window with this account's own login.");
        tips.SetToolTip(endButton, "Close the selected account's Roblox window.");
        tips.SetToolTip(hideButton, "Take the selected account's Roblox window off your screen and taskbar. The game keeps running. Double-click the account to show it.");
        tips.SetToolTip(hideAllButton, "Hide or show every Roblox window MeloBlox opened.");
        tips.SetToolTip(myRobloxButton, "Open Roblox with your own login, separate from the accounts here.");
        tips.SetToolTip(lowCpuBox, "Run these Roblox windows at lower priority, 2 CPU cores each. The window you're using always runs at full speed.");
        tips.SetToolTip(spotButton, "Choose a spot for Anti-AFK to click instead of tapping Space. Pick a harmless spot, not a buy or summon button.");
        tips.SetToolTip(discordButton, "Get a Discord message when an account needs you, plus one message that shows every account's status and running time. With a bot you can also use /status, /rejoin and /end from Discord. ✓ = connected.");
        tips.SetToolTip(antiAfkBox, "Every 10 minutes, tap Space (or click your chosen spot) in each window so games don't kick you for being idle. Waits for a 5-second pause in your typing and mouse use (1 second if it's running late) and never touches the window you have in front.");
        linkBox.BackColor = Head; linkBox.ForeColor = Color.White;

        Controls.Add(accountList); // fill first so docked edges are laid out around it
        var favPanel = new Panel { Dock = DockStyle.Right, Width = S(220), BackColor = Bg };
        favPanel.Controls.Add(favoritesList); // fill first, then the docked header
        favPanel.Controls.Add(new Label
        {
            Text = "Paste a game link and click Save as favorite. Double-click a favorite to start the selected account in it.",
            Dock = DockStyle.Bottom, Height = S(64), ForeColor = Muted, Padding = new Padding(8, 4, 8, 4), Font = new Font("Segoe UI", 8.5f),
        });
        favPanel.Controls.Add(new Label { Text = "Favorites", Dock = DockStyle.Top, Height = S(30), BackColor = Head, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0) });
        Controls.Add(favPanel);
        Controls.Add(accountRow);
        Controls.Add(gameRow); // added last = top-most
        Controls.Add(statusLabel);

        WindowHider.ShowAll(); // windows left hidden by a crash
        FormClosed += (_, _) =>
        {
            WindowHider.ShowAll(); notify.Dispose();
            cpuLimiter.RestoreAll(); // the games keep running: don't leave them slowed down
        };
        hideButton.Click += (_, _) => { if (SelectedAccount is { } a) { SetHidden(a.UserId, !hidden.ContainsKey(a.UserId)); RefreshLive(); } };
        hideAllButton.Click += (_, _) =>
        {
            var hide = tracked.Keys.Any(id => !hidden.ContainsKey(id));
            foreach (var id in tracked.Keys.ToList()) SetHidden(id, hide);
            RefreshLive();
        };
        notify.BalloonTipClicked += async (_, _) =>
        {
            if (NeedsRejoin(notifyUser) && Data.Accounts.FirstOrDefault(a => a.UserId == notifyUser) is { } a) { await RejoinAsync(a); return; }
            SetHidden(notifyUser, false); BringToFront(notifyUser); RefreshLive();
        };

        menu.Items.AddRange([launchItem, endItem, removeItem]);
        accountList.ContextMenuStrip = menu;
        favMenu.Items.Add(removeFavItem);
        favoritesList.ContextMenuStrip = favMenu;
        launchButton.Click += async (_, _) => await LaunchFromBoxAsync();
        launchItem.Click += async (_, _) => await LaunchFromBoxAsync();
        saveFavoriteButton.Click += (_, _) => SaveFavorite();
        serversButton.Click += (_, _) => OpenServers();
        removeFavItem.Click += (_, _) => RemoveFavorite();
        favMenu.Opening += (_, e) => e.Cancel = favoritesList.SelectedItems.Count == 0;
        favoritesList.DoubleClick += async (_, _) =>
        {
            if (SelectedAccount is not { } a) { UpdateStatus("Pick an account"); return; }
            if (favoritesList.SelectedItems.Count > 0 && favoritesList.SelectedItems[0].Tag is Favorite f)
                await LaunchAsync(a, new LaunchTarget(f.PlaceId));
        };
        linkBox.TextChanged += (_, _) => UpdateEnabled();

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
        myRobloxButton.Click += async (_, _) => await OpenMyRobloxAsync();
        removeButton.Click += (_, _) => RemoveSelected();
        rejoinButton.Click += async (_, _) => { if (SelectedAccount is { } a) await RejoinAsync(a); };
        endButton.Click += (_, _) => EndSelected();
        removeItem.Click += (_, _) => RemoveSelected();

        endItem.Click += (_, _) => EndSelected();
        accountList.DoubleClick += async (_, _) => await OpenOrLaunchSelectedAsync();
        var homeItem = new ToolStripMenuItem("Open Roblox (pick a game)");
        homeItem.Click += async (_, _) => { if (SelectedAccount is { } a) await LaunchAsync(a, Launcher.Home); };
        menu.Items.Insert(1, homeItem);
        var rejoinItem = new ToolStripMenuItem("Rejoin (fixes wrong account after an error)");
        rejoinItem.Click += async (_, _) => { if (SelectedAccount is { } a) await RejoinAsync(a); };
        menu.Items.Insert(2, rejoinItem);
        accountList.Groups.AddRange([gRun, gNot]);
        refreshTimer.Tick += (_, _) => RefreshLive();
        refreshTimer.Start();
        FormClosed += (_, _) => { refreshTimer.Dispose(); discord?.Dispose(); bot?.Dispose(); };

        UpdateEnabled();
        RefreshAccountRows();
        RefreshFavorites();
        if (Data.ProtectedDiscord is { } saved)
        {
            try { discord = new DiscordWebhook(Store.Unprotect(saved), Data.DiscordMessage); }
            catch (Exception) { } // saved by another Windows user or PC: connect again
        }
        if (Data.ProtectedBot is { } savedBot)
        {
            try { StartBot(NewBot(Store.Unprotect(savedBot))); }
            catch (Exception) { } // saved by another Windows user or PC: connect again
        }
        ShowDiscordState();
        PickUpOpenWindows();
        afkSpot = Data.AfkSpot;
        if (afkSpot != null) spotButton.Text = "Clear click spot";
        lowCpuBox.Checked = Data.LowCpu;
        antiAfkBox.Checked = Data.AntiAfk;
        UpdateStatus(closedByItself.Count > 0 ? $"{closedByItself.Count} Roblox window(s) closed while MeloBlox wasn't running. Select an account and click Rejoin to go back to its last game"
            : tracked.Count > 0 ? $"Found {tracked.Count} Roblox window(s) from before" : Data.Accounts.Count == 0 ? "Start here: click Add account and sign in to a Roblox account" : "Select an account, then Launch (or double-click it)");
    }

    bool fitting;
    // exact remainder (minus slack: native ListView shows HSCROLL when total >= client width) so no horizontal scrollbar appears
    void FitSpacer()
    {
        if (fitting) return;
        fitting = true;
        try { accountList.Columns[^1].Width = Math.Max(0, accountList.ClientSize.Width - accountList.Columns.Cast<ColumnHeader>().SkipLast(1).Sum(c => c.Width) - 1); }
        finally { fitting = false; }
    }

    void DrawSubItem(object? s, DrawListViewSubItemEventArgs e)
    {
        var selected = e.Item!.Selected;
        var back = selected ? Sel : e.ColumnIndex is 3 or 4 ? Tint : Bg;
        using (var br = new SolidBrush(back)) e.Graphics.FillRectangle(br, e.Bounds);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.Left;
        if (e.ColumnIndex is >= 3 and <= 5) flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Right;
        var r = Rectangle.Inflate(e.Bounds, -4, 0);
        var fore = e.ColumnIndex != 1 ? Color.White : e.SubItem!.Text[0] switch { '●' => Good, '⚠' => Warn, '✖' => Bad, '…' => Warn, _ => Muted };
        TextRenderer.DrawText(e.Graphics, e.SubItem!.Text, accountList.Font, r, fore, flags);
    }

    Account? SelectedAccount => accountList.SelectedItems.Count > 0 ? (Account?)accountList.SelectedItems[0].Tag : null;

    void UpdateEnabled()
    {
        addButton.Enabled = !ReadOnly;
        removeButton.Enabled = removeItem.Enabled = !ReadOnly && SelectedAccount != null;
        var sel = SelectedAccount;
        var running = sel != null && tracked.ContainsKey(sel.UserId);
        var waiting = sel != null && queued.ContainsKey(sel.UserId);
        endItem.Enabled = endButton.Enabled = running || waiting;
        endItem.Text = endButton.Text = waiting ? "Cancel launch" : "End Roblox";
        rejoinButton.Enabled = sel != null;
        hideButton.Enabled = running;
        hideButton.Text = sel != null && hidden.ContainsKey(sel.UserId) ? "Show" : "Hide";
        hideAllButton.Enabled = tracked.Count > 0;
        hideAllButton.Text = tracked.Count > 0 && tracked.Keys.All(hidden.ContainsKey) ? "Show all" : "Hide all";
        launchButton.Enabled = launchItem.Enabled = sel != null;
        var label = sel == null ? "Launch" : $"Launch {sel.DisplayName}";
        if (launchButton.Text != label) launchButton.Text = label;
        saveFavoriteButton.Enabled = !ReadOnly && LinkParser.Parse(linkBox.Text) is { PlaceId: > 0 };
    }

    internal void RefreshAccountRows()
    {
        FitSpacer();
        var selKey = accountList.SelectedItems.Count > 0 ? accountList.SelectedItems[0].Name : null;
        accountList.BeginUpdate();
        accountList.Items.Clear();
        foreach (var a in Data.Accounts)
        {
            var item = new ListViewItem(["", "", "", "", "", "", "", ""]) { Name = a.UserId.ToString(), Tag = a };
            ApplyRow(item, a);
            accountList.Items.Add(item);
            if (item.Name == selKey) item.Selected = true;
        }
        UpdateGroupHeaders();
        accountList.EndUpdate();
    }

    string StatusOf(Account a)
    {
        var running = tracked.ContainsKey(a.UserId);
        return a.NeedsRelogin ? "⚠ Sign in again" : running && wrongAccount.Contains(a.UserId) ? "⚠ Wrong account" : running ? StateText(a.UserId) : queued.ContainsKey(a.UserId) ? "… Queued" : IsStarting(a.UserId) ? "… Starting" : "Not running";
    }

    /// <summary>Sets one row's cells and group from tracked state, in place.</summary>
    void ApplyRow(ListViewItem item, Account a)
    {
        var running = tracked.TryGetValue(a.UserId, out var t);
        item.Group = running ? gRun : gNot;
        item.Text = $"{a.DisplayName} (@{a.Username})";
        var s = item.SubItems;
        s[1].Text = StatusOf(a);
        s[2].Text = running ? t!.GameName : "";
        s[6].Text = !running ? "" : hidden.ContainsKey(a.UserId) ? "Hidden" : "Shown";
        if (running && stats.TryGetValue(a.UserId, out var st))
        {
            var up = DateTime.UtcNow - t!.StartedUtc;
            s[3].Text = $"{st.Cpu:0.0}%";
            s[4].Text = $"{st.MemMb:0.0} MB";
            s[5].Text = $"{(int)up.TotalHours}:{up:mm\\:ss}";
        }
        else { s[3].Text = s[4].Text = s[5].Text = ""; }
    }

    // Roblox's own Reconnect/Retry signs in with the shared login, often as the wrong account, so these all need MeloBlox's Rejoin
    bool NeedsRejoin(long userId) => tracked.ContainsKey(userId) && (wrongAccount.Contains(userId)
        || logs.GetValueOrDefault(userId)?.State is Core.WindowState.Disconnected or Core.WindowState.VerifyFailed);

    /// <summary>The account the next launch has to wait for, or null.</summary>
    string? QueueHeldBy()
    {
        if (handedOff.Count > 0) return "the last window to show up";
        foreach (var t in tracked.Values)
            if (logs.TryGetValue(t.UserId, out var log) && InstanceTracker.HoldsQueue(log.State, DateTime.UtcNow - t.StartedUtc))
            {
                var name = Data.Accounts.FirstOrDefault(a => a.UserId == t.UserId)?.DisplayName ?? "a window";
                return log.State == Core.WindowState.Verify ? $"{name}'s verification: complete it, or End Roblox on it to skip it" : $"{name} to finish joining";
            }
        return null;
    }

    bool IsStarting(long userId) => starting.Contains(userId) || handedOff.ContainsKey(userId);

    // No known line in the log after two minutes: say so rather than guess (Roblox may have changed its log)
    string UnknownState(long userId) => tracked.TryGetValue(userId, out var t) && DateTime.UtcNow - t.StartedUtc > TimeSpan.FromMinutes(2) ? "● Status unknown" : "● Running";

    string StateText(long userId) => logs.TryGetValue(userId, out var log) ? log.State switch
    {
        Core.WindowState.Home => "● Roblox home",
        Core.WindowState.Joining => "… Joining",
        Core.WindowState.InGame => "● In game",
        Core.WindowState.Verify => "⚠ Verification needed",
        Core.WindowState.VerifyFailed => "⚠ Verification failed",
        Core.WindowState.Disconnected => $"✖ {(log.ConnectFailed ? "Connection failed" : "Disconnected")} ({log.Reason})",
        _ => UnknownState(userId), // nothing in the log yet
    } : UnknownState(userId);

    /// <summary>The account's Roblox window, hidden or not; zero if it has none (yet).</summary>
    IntPtr WindowOf(long userId)
    {
        if (hidden.TryGetValue(userId, out var h)) return h;
        if (!tracked.TryGetValue(userId, out var t)) return IntPtr.Zero;
        try
        {
            using var p = Process.GetProcessById(t.Pid);
            return IsSameProcess(p, t) ? p.MainWindowHandle : IntPtr.Zero;
        }
        catch (Exception) { return IntPtr.Zero; } // exited
    }

    void SetHidden(long userId, bool hide)
    {
        if (hide == hidden.ContainsKey(userId)) return;
        var w = WindowOf(userId);
        if (!hide) { hidden.Remove(userId); WindowHider.Show(w); }
        else if (WindowHider.Hide(w)) hidden[userId] = w;
        else UpdateStatus("That Roblox window isn't ready to hide yet. Try again in a moment.");
    }

    bool BringToFront(long userId)
    {
        var w = WindowOf(userId);
        if (w == IntPtr.Zero) return false;
        WindowHider.BringToFront(w);
        return true;
    }

    void UpdateGroupHeaders()
    {
        var n = accountList.Items.Cast<ListViewItem>().Count(i => i.Group == gRun);
        gRun.Header = $"Running ({n})";
        gNot.Header = $"Not running ({accountList.Items.Count - n})";
    }

    /// <summary>Starts tracking a launched window; replaces any earlier entry for the same account.</summary>
    internal void Track(TrackedInstance t, WindowLog? log = null)
    {
        if (tracked.TryGetValue(t.UserId, out var old)) cpuSamples.Remove(old.Pid);
        tracked[t.UserId] = t;
        logs[t.UserId] = log ?? new WindowLog(t.StartedUtc, InstanceTracker.LogsDir, t.Pid);
        wrongAccount.Remove(t.UserId); closedByItself.Remove(t.UserId);
        RememberWindows();
        RefreshLive();
    }

    void RememberWindows() { Data.Windows = tracked.Values.ToList(); Save(tell: false); }

    // After a restart (or crash) the windows MeloBlox opened are still running: follow them again
    void PickUpOpenWindows()
    {
        foreach (var t in Data.Windows.Where(t => Data.Accounts.Any(a => a.UserId == t.UserId)).ToList())
        {
            if (t.Target is { } target) lastTargets[t.UserId] = target;
            closedByItself.Add(t.UserId); // closed together with MeloBlox (PC restart, crash); Track takes it out again
            try
            {
                using var p = Process.GetProcessById(t.Pid);
                if (!IsSameProcess(p, t)) continue;
                cpuLimiter.PickUp(p);
            }
            catch (Exception) { continue; } // closed meanwhile
            Track(t);
        }
        if (Data.Windows.Count != tracked.Count) RememberWindows();
    }

    // A window that closes within a minute may have been refused at sign-in ("Authentication Failed"); Roblox's log says which.
    // If so, hold the account back: quick retries don't help.
    void WindowGone(TrackedInstance t)
    {
        var log = logs.GetValueOrDefault(t.UserId);
        log?.ReadNew(); // its last lines
        Drop(t.UserId);
        closedByItself.Add(t.UserId); // whatever the reason, /rejoin brings it back; End Roblox and Rejoin don't come through here
        if (log is { NoConnection: true } && log.State == Core.WindowState.Starting)
        {
            if (retried.Add(t.UserId) && Data.Accounts.FirstOrDefault(a => a.UserId == t.UserId) is { } again)
                _ = LaunchAsync(again, lastTargets.GetValueOrDefault(t.UserId, Launcher.Home),
                    text => TellDiscord(t.UserId, $"Couldn't connect to Roblox's servers. Second try: {text}")); // once; it waits its turn like any launch
            else
            {
                UpdateStatus($"{NameOf(t.UserId)}'s Roblox couldn't connect to Roblox's servers (network or DNS problem). Check your internet, then launch it again.");
                TellDiscord(t.UserId, "Couldn't connect to Roblox's servers. Launch it again in MeloBlox.");
            }
        }
        else if (DateTime.UtcNow - t.StartedUtc < TimeSpan.FromMinutes(1)
            && (log is { Found: true } ? log.Refused : InstanceTracker.SignInRefused(t.StartedUtc, InstanceTracker.LogsDir)))
        {
            refusedAtUtc[t.UserId] = DateTime.UtcNow;
            UpdateStatus($"{NameOf(t.UserId)}'s Roblox was refused at sign-in (Authentication Failed). MeloBlox will hold it back for {Launcher.RefusedCooldown.TotalMinutes} min.");
            TellDiscord(t.UserId, $"Refused at sign-in. Wait {Launcher.RefusedCooldown.TotalMinutes} min, then launch it again in MeloBlox.");
        }
        else if (log is not { State: not Core.WindowState.Starting } // it got as far as home or a game: you closed it
            && DateTime.UtcNow - t.StartedUtc < TimeSpan.FromSeconds(30)) handedOff[t.UserId] = (t.StartedUtc, t.GameName);
        else ClosedByItself(t.UserId);
    }

    void ClosedByItself(long userId)
    {
        closedByItself.Add(userId);
        TellDiscord(userId, "Its Roblox window closed. " + (bot == null ? "Launch it again in MeloBlox." : "Use /rejoin, or launch it again in MeloBlox."));
    }

    void TellDiscord(long userId, string what) => discord?.Alert($"⚠ {DiscordWebhook.Plain(NameOf(userId))}: {what}", DateTime.UtcNow);

    string NameOf(long userId) => Data.Accounts.FirstOrDefault(a => a.UserId == userId)?.DisplayName ?? "An account";

    // Without this the account looks "Not running", gets launched again, and Roblox kicks its first window (error 276)
    async Task AdoptHandedOffAsync()
    {
        if (adopting || handedOff.Count == 0) return;
        adopting = true;
        try
        {
            foreach (var (userId, launch) in handedOff.ToList())
            {
                var known = tracked.Values.Select(t => t.Pid).ToHashSet();
                var found = await Task.Run(() => InstanceTracker.FindHandoffWindow(launch.LaunchedUtc, InstanceTracker.LogsDir, known));
                if (IsDisposed) return;
                if (found is { } w && tracked.Values.All(t => t.Pid != w.Pid))
                {
                    handedOff.Remove(userId);
                    if (Data.Accounts.Any(a => a.UserId == userId))
                        Track(new TrackedInstance(userId, w.Pid, launch.Game, w.StartedUtc, lastTargets.GetValueOrDefault(userId)), w.Log);
                }
                else if (DateTime.UtcNow - launch.LaunchedUtc > TimeSpan.FromSeconds(60)) // you closed it, or it never opened
                {
                    handedOff.Remove(userId);
                    UpdateStatus($"{NameOf(userId)}'s Roblox window closed or never opened. Launch it again.");
                    ClosedByItself(userId);
                }
            }
        }
        catch (Exception) { } // a log or process vanished mid-look: the next second tries again
        finally { adopting = false; }
    }

    void Drop(long userId)
    {
        if (tracked.Remove(userId, out var t)) { cpuSamples.Remove(t.Pid); cpuLimiter.Restore(t.Pid); }
        SetHidden(userId, false); // the account is removed but its window lives on: don't leave it invisible
        stats.Remove(userId); logs.Remove(userId); wrongAccount.Remove(userId);
        if (t != null) RememberWindows();
    }

    // Only tells you: the check itself is yours to do, and no window opens by itself
    void Alert(long userId, string what)
    {
        TellDiscord(userId, $"{what}. " + (NeedsRejoin(userId) ? bot == null ? "Double-click it in MeloBlox to rejoin." : "Use /rejoin, or double-click it in MeloBlox." : "Complete it yourself in its Roblox window."));
        if (tracked.TryGetValue(userId, out var t) && t.Pid == AntiAfk.ForegroundPid()) return; // you're looking at it
        notifyUser = userId;
        notify.Visible = true;
        notify.ShowBalloonTip(10_000, Data.Accounts.FirstOrDefault(a => a.UserId == userId)?.DisplayName ?? "MeloBlox", what + (NeedsRejoin(userId) ? ". Click to rejoin. Don't use Roblox's Reconnect." : ". Click to show its window."), ToolTipIcon.Warning);
    }

    string DiscordStatus() => "**MeloBlox**\n" + string.Join("\n", Data.Accounts.Select(a =>
    {
        var line = $"{StatusOf(a)} · {DiscordWebhook.Plain(a.DisplayName)}";
        if (!tracked.TryGetValue(a.UserId, out var t)) return line;
        var up = DateTime.UtcNow - t.StartedUtc;
        return $"{line} · {DiscordWebhook.Plain(t.GameName)} · {(int)up.TotalHours}h {up.Minutes}m";
    }));

    async Task SendDiscordAsync()
    {
        if (discord is not { } d) return;
        await d.SendAsync(DiscordStatus(), DateTime.UtcNow);
        if (d != discord || IsDisposed) return; // disconnected meanwhile
        if (d.Gone)
        {
            DisconnectDiscord();
            UpdateStatus("Discord no longer accepts that webhook link, so alerts are off. Click Discord > Connect alerts to set them up again");
        }
        else if (Data.DiscordMessage != d.StatusMessage) { Data.DiscordMessage = d.StatusMessage; Save(tell: false); }
    }

    void ShowDiscordState()
    {
        discordButton.Text = discord == null && bot == null ? "Discord" : "Discord ✓";
        alertsItem.Text = discord == null ? "Connect alerts (webhook)…" : "Disconnect alerts";
        botItem.Text = bot == null ? "Connect bot (/status, /rejoin, /end)…" : "Disconnect bot";
    }

    DiscordBot NewBot(string token) => new(token, RunBotCommand, () => Data.Accounts.Select(a => ($"{a.DisplayName} (@{a.Username})", a.UserId.ToString())));

    async void StartBot(DiscordBot b)
    {
        bot = b;
        await b.RunAsync();
        if (b != bot || IsDisposed || !b.Refused) return;
        DisconnectBot();
        UpdateStatus("Discord no longer accepts the bot's token, so the bot is off. Click Discord > Connect bot to set it up again");
    }

    void DisconnectBot()
    {
        bot?.Dispose(); bot = null;
        Data.ProtectedBot = null; Save(tell: false);
        ShowDiscordState();
    }

    async Task ConnectBotAsync()
    {
        if (bot != null)
        {
            if (MessageBox.Show(this, "Disconnect the Discord bot?", "Disconnect bot", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) { DisconnectBot(); UpdateStatus("Discord bot disconnected"); }
            return;
        }
        if (Prompt("Paste your Discord bot's token", "", secret: true) is not { } text) return;
        if (DiscordBot.ParseToken(text) is not { } token) { UpdateStatus("Not a bot token. In Discord's developer site: your app > Bot > Reset Token > Copy"); return; }
        discordButton.Enabled = false;
        try
        {
            var b = NewBot(token);
            UpdateStatus("Connecting the Discord bot…");
            if (!await b.PrepareAsync() || IsDisposed)
            {
                b.Dispose();
                if (!IsDisposed) UpdateStatus(b.Refused ? "Discord doesn't accept that bot token. Reset it on the developer site and copy it again" : "Couldn't reach Discord. Check your connection and try again");
                return;
            }
            Data.ProtectedBot = Store.Protect(token);
            var saved = Save();
            StartBot(b);
            ShowDiscordState();
            UpdateStatus(saved ? "Discord bot connected. Try /status in your server" : "Discord bot connected until you close MeloBlox");
            if (MessageBox.Show(this, "The bot is connected. Open Discord's page to add it to your server? (Not needed if it's already there.)", "Discord bot", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo(b.InviteLink) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception) { UpdateStatus("Couldn't open the browser. Add the bot from Discord's developer site: your app > Installation"); }
        finally { discordButton.Enabled = true; }
    }

    /// <summary>A command from Discord; only the bot's owner gets here. Never opens a dialog: nobody may be at the PC to close it.</summary>
    string RunBotCommand(string command, string? account, Action<string> later)
    {
        if (command == "status") return DiscordStatus();
        List<Account> chosen;
        if (string.IsNullOrWhiteSpace(account) && command == "rejoin")
        {
            chosen = Data.Accounts.Where(a => NeedsRejoin(a.UserId) || closedByItself.Contains(a.UserId)).ToList();
            if (chosen.Count == 0) return "No account needs a rejoin. To restart one anyway, pick it in the command.";
        }
        else
        {
            chosen = Data.Accounts.Where(a => a.UserId.ToString() == account || a.Username.Equals(account, StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
            if (chosen.Count == 0) return "No account called that. Pick one from the list that appears while you type.";
        }
        if (command == "end") return EndAccount(chosen[0]);
        if (command != "rejoin") return "MeloBlox doesn't know that command.";
        foreach (var a in chosen) _ = RejoinAsync(a, text => later($"{DiscordWebhook.Plain(a.DisplayName)}: {text}"));
        return $"Rejoining {string.Join(", ", chosen.Select(a => DiscordWebhook.Plain(a.DisplayName)))}. Accounts start one at a time.";
    }

    void DisconnectDiscord()
    {
        discord?.Dispose(); discord = null;
        Data.ProtectedDiscord = null; Data.DiscordMessage = 0; Save(tell: false);
        ShowDiscordState();
    }

    async Task ConnectDiscordAsync()
    {
        if (discord != null)
        {
            if (MessageBox.Show(this, "Stop sending alerts and status to Discord?", "Disconnect Discord", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            DisconnectDiscord(); UpdateStatus("Discord disconnected");
            return;
        }
        if (Prompt("Paste your Discord webhook link", "", secret: true) is not { } text) return;
        if (DiscordWebhook.Parse(text) is not { } link) { UpdateStatus("Not a Discord webhook link. In Discord: channel settings > Integrations > Webhooks > Copy Webhook URL"); return; }
        discordButton.Enabled = false;
        try
        {
            var d = new DiscordWebhook(link);
            d.Alert("MeloBlox is connected. You'll get a message like this when an account needs you.", DateTime.UtcNow);
            var sent = await d.SendAsync(DiscordStatus(), DateTime.UtcNow);
            if (IsDisposed || !sent)
            {
                d.Dispose();
                if (!IsDisposed) UpdateStatus(d.Gone ? "Discord doesn't know that webhook. Copy its link again" : "Couldn't post to Discord. Check your connection, and that the webhook is for a normal text channel");
                return;
            }
            discord = d;
            Data.ProtectedDiscord = Store.Protect(link); Data.DiscordMessage = d.StatusMessage;
            ShowDiscordState();
            UpdateStatus(Save() ? "Discord connected. Check the channel for a test message" : "Discord connected until you close MeloBlox");
        }
        finally { discordButton.Enabled = true; }
    }

    string GameLabel(long placeId) => Data.Favorites.FirstOrDefault(f => f.PlaceId == placeId)?.Name ?? $"Place {placeId}";

    // Roblox windows share one saved login, so a home-screen window can join a game as the last account that signed in.
    void CheckLogs()
    {
        if (DateTime.UtcNow - lastLogCheckUtc < TimeSpan.FromSeconds(2)) return;
        lastLogCheckUtc = DateTime.UtcNow;
        foreach (var (userId, log) in logs)
        {
            var before = log.State;
            var read = log.ReadNew();
            if (log.State != Core.WindowState.Starting) retried.Remove(userId); // it got in
            if (log.State != before && log.State is (Core.WindowState.Verify or Core.WindowState.VerifyFailed or Core.WindowState.Disconnected))
            {
                // once per half hour: every rejoin is a new sign-in, and a server that stays down needs you to look
                var again = log.ConnectFailed && DateTime.UtcNow - connectRetryUtc.GetValueOrDefault(userId) > TimeSpan.FromMinutes(30);
                Alert(userId, StateText(userId)[2..] + (again ? ". MeloBlox rejoins it in a minute, or do it yourself now" : ""));
                if (again) { connectRetryUtc[userId] = DateTime.UtcNow; _ = RetryFailedJoinAsync(userId, log, TimeSpan.FromMinutes(1)); }
            }
            if (read is not { } join) continue;
            if (lastTargets.GetValueOrDefault(userId, Launcher.Home) == Launcher.Home)
            {
                lastTargets[userId] = new LaunchTarget(join.PlaceId); // Rejoin goes straight into the game with this account's own ticket
                tracked[userId] = tracked[userId] with { GameName = GameLabel(join.PlaceId), Target = lastTargets[userId] };
                RememberWindows();
            }
            if (join.UserId == userId) { wrongAccount.Remove(userId); continue; }
            if (!wrongAccount.Add(userId)) continue;
            string Name(long id) => Data.Accounts.FirstOrDefault(a => a.UserId == id)?.DisplayName ?? "another account";
            UpdateStatus($"{Name(userId)}'s window joined as {Name(join.UserId)}. Double-click {Name(userId)} to fix it.");
            Alert(userId, $"Joined as {Name(join.UserId)}");
        }
    }

    void RefreshLive()
    {
        FitSpacer();
        if (SingletonLock.MultiLaunchSupported && !Lock.Owned && Lock.TryAcquire()) UpdateStatus("Ready"); // the last early Roblox closed
        _ = AdoptHandedOffAsync();
        var cores = Environment.ProcessorCount;
        var slot = 0;
        var inFront = AntiAfk.ForegroundPid();
        foreach (var t in tracked.Values.OrderBy(x => x.StartedUtc).ToList())
        {
            try
            {
                using var p = Process.GetProcessById(t.Pid);
                if (p.HasExited || !IsSameProcess(p, t)) { WindowGone(t); continue; }
                ApplyLowCpu(p, slot++, cores, p.Id == inFront || logs.GetValueOrDefault(t.UserId)?.State is Core.WindowState.Joining or Core.WindowState.Verify or Core.WindowState.VerifyFailed);
                var now = DateTime.UtcNow;
                var cpu = p.TotalProcessorTime;
                var pct = cpuSamples.TryGetValue(t.Pid, out var last)
                    ? InstanceTracker.CpuPercent(last.Cpu, cpu, now - last.At, cores) : 0; // first sample is 0.0%
                cpuSamples[t.Pid] = (cpu, now);
                stats[t.UserId] = (pct, p.WorkingSet64 / 1024.0 / 1024.0);
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException) { WindowGone(t); } // no such process
            catch (Exception) { } // Windows wouldn't let us read it this time, but it's still running
        }
        CheckLogs();
        _ = SendDiscordAsync();
        if (!nudging) foreach (var (id, w) in hidden.ToList()) if (!WindowHider.IsHidden(w)) SetHidden(id, false); // Roblox showed or replaced it
        foreach (ListViewItem item in accountList.Items)
            if (item.Tag is Account a) ApplyRow(item, a);
        UpdateGroupHeaders();
        accountList.Invalidate();
        UpdateEnabled();
    }

    /// <summary>After a join error, Roblox's Retry uses the PC's shared saved login (often another account).
    /// Rejoin closes this account's window and relaunches it with its own fresh login into the same game.</summary>
    /// <param name="report">Gets the outcome when Discord asked for it.</param>
    async Task RejoinAsync(Account a, Action<string>? report = null)
    {
        var target = lastTargets.GetValueOrDefault(a.UserId, Launcher.Home);
        if (logs.GetValueOrDefault(a.UserId)?.State == Core.WindowState.Disconnected) target = target with { JobId = null }; // that server may be gone: any server of the game will do
        if (tracked.TryGetValue(a.UserId, out var t))
        {
            starting.Add(a.UserId); // no second launch while the old window closes
            try
            {
                using var p = Process.GetProcessById(t.Pid);
                var ours = IsSameProcess(p, t); // PID-reuse guard: only our own window
                if (ours) p.Kill();
                Drop(a.UserId); // before waiting: the refresh would take it for a window that closed by itself
                RefreshLive();
                if (ours) await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (Exception) { } // already gone, or slow to close
            finally { starting.Remove(a.UserId); }
            if (StillRunning(t)) // a second window would get this account kicked (error 276)
            {
                if (!tracked.ContainsKey(a.UserId)) Track(t);
                UpdateStatus($"{a.DisplayName}'s old window didn't close. Close it yourself, then launch the account again.");
                report?.Invoke("its old window didn't close, so it wasn't started again.");
                return;
            }
            if (tracked.TryGetValue(a.UserId, out var now) && now.Pid == t.Pid) { Drop(a.UserId); RefreshLive(); }
        }
        if (!IsStarting(a.UserId)) closedByItself.Add(a.UserId); // if this launch fails, the next /rejoin tries again
        await LaunchAsync(a, target, report);
    }

    // The game's server didn't answer, usually because the game is restarting its servers: give it a moment, then go back in
    async Task RetryFailedJoinAsync(long userId, WindowLog log, TimeSpan wait)
    {
        await Task.Delay(wait);
        if (IsDisposed || logs.GetValueOrDefault(userId) != log || !log.ConnectFailed) return; // you already fixed or closed it
        if (Data.Accounts.FirstOrDefault(a => a.UserId == userId) is { } a) await RejoinAsync(a, text => TellDiscord(userId, $"Rejoining after a failed connection: {text}"));
    }

    static bool StillRunning(TrackedInstance t)
    {
        try
        {
            using var p = Process.GetProcessById(t.Pid);
            return !p.HasExited && IsSameProcess(p, t);
        }
        catch (Exception e) { return e is not (ArgumentException or InvalidOperationException); } // those mean it's gone; anything else, it's there
    }

    /// <summary>Your own Roblox login; not tracked, so MeloBlox never ends it.</summary>
    internal async Task OpenMyRobloxAsync()
    {
        try { await Launcher.LaunchMyRobloxAsync(Api); UpdateStatus("Opened your own Roblox"); }
        catch (UpdateWouldCloseWindowsException e) { UpdateStatus(ErrorNote(e)); }
        catch (FileNotFoundException) { UpdateStatus(NoRoblox); }
        catch (Exception) { UpdateStatus("Couldn't start Roblox."); }
    }

    // Anti-AFK: only MeloBlox-launched (tracked) windows; waits while you're using the PC so it never steals your typing
    string AfkAction => afkSpot == null ? "a Space tap" : "a click on your chosen spot";

    // Pick the Anti-AFK click spot: you point at it in one MeloBlox window, and every window in that game gets the same relative spot
    async Task PickSpotAsync()
    {
        if (afkSpot != null)
        {
            afkSpot = Data.AfkSpot = null; Save(tell: false); spotButton.Text = "Set click spot";
            UpdateStatus("Anti-AFK will tap Space again");
            return;
        }
        spotButton.Enabled = false;
        try
        {
            for (var i = 5; i > 0; i--)
            {
                UpdateStatus($"Point your mouse at a harmless spot inside a MeloBlox Roblox window... {i}");
                await Task.Delay(1000);
            }
            var (window, pid, cursor) = AntiAfk.UnderCursor();
            if (!tracked.Values.Any(t => t.Pid == pid)) { UpdateStatus("That wasn't a Roblox window MeloBlox opened. Click Set click spot and try again."); return; }
            var place = PlaceOf(tracked.Values.First(t => t.Pid == pid).UserId);
            if (place == 0) { UpdateStatus("Join a game in that window first: the spot is saved for one game."); return; }
            afkSpot = AntiAfk.SpotIn(AntiAfk.ClientOnScreen(window), cursor);
            if (afkSpot == null) { UpdateStatus("Point inside the game area, not the title bar. Try again."); return; }
            Data.AfkSpot = afkSpot; Data.AfkSpotPlace = place; Save(tell: false);
            spotButton.Text = "Clear click spot";
            UpdateStatus("Spot saved. Anti-AFK will click it every 10 minutes in windows of this game; other games get a Space tap" + (antiAfkBox.Checked ? "" : " once you tick Anti-AFK"));
        }
        finally { spotButton.Enabled = true; }
    }

    long PlaceOf(long userId) => logs.GetValueOrDefault(userId)?.CurrentPlace ?? 0; // where it is now, not where it was launched

    async Task NudgeAllAsync()
    {
        if (nudging) return;
        var late = DateTime.UtcNow - lastNudgeUtc;
        if (AntiAfk.UserBusyNow(AntiAfk.QuietNeededMs(late))) { afkTimer.Interval = 2_000; return; } // watch for the next pause
        afkTimer.Interval = (int)AntiAfk.Interval.TotalMilliseconds;
        lastNudgeUtc = DateTime.UtcNow;
        nudging = true;
        try { await NudgeEachAsync(); }
        finally { nudging = false; }
    }

    async Task NudgeEachAsync()
    {
        foreach (var t in tracked.Values.ToList())
        {
            try
            {
                if (logs.GetValueOrDefault(t.UserId)?.State is Core.WindowState.Verify or Core.WindowState.VerifyFailed) continue; // never send input to a human check
                using var p = Process.GetProcessById(t.Pid);
                if (IsSameProcess(p, t) && p.Id != AntiAfk.ForegroundPid()) await AntiAfk.NudgeAsync(WindowOf(t.UserId), PlaceOf(t.UserId) is > 0 and var here && here == Data.AfkSpotPlace ? afkSpot : null); // you're using that one: not idle, and a nudge would break a press-and-hold check
            }
            catch (Exception) { } // exited: the refresh drops it
        }
    }

    // Low CPU: below-normal priority and 2 cores per window. Only MeloBlox-launched (tracked) windows are touched.
    void ApplyLowCpu(Process p, int slot, int cores, bool fullSpeed)
    {
        try
        {
            if (lowCpuBox.Checked && !fullSpeed) // the window you're using, or one with a human check, runs at full speed (security checks fail when it lags)
            {
                cpuLimiter.Limit(p, InstanceTracker.LowCpuMask(slot, cores));
            }
            else cpuLimiter.Restore(p.Id);
        }
        catch (Exception) { if (!cpuDenied) UpdateStatus("Windows didn't allow changing a Roblox window's CPU use"); cpuDenied = true; } // say it once
    }

    void EndSelected()
    {
        if (SelectedAccount is not { } a) return;
        var waiting = queued.ContainsKey(a.UserId);
        TrackedInstance? t = null;
        if (!waiting && !tracked.TryGetValue(a.UserId, out t)) return;
        if (!waiting && MessageBox.Show(this, $"End Roblox for {a.DisplayName}?", "End Roblox", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        // the dialog pumped messages: the entry may have changed meanwhile
        if (t != null && (!tracked.TryGetValue(a.UserId, out var cur) || cur.Pid != t.Pid)) return;
        EndAccount(a);
    }

    /// <summary>Closes the account's window, or cancels its launch. Returns what it did.</summary>
    string EndAccount(Account a)
    {
        if (queued.TryGetValue(a.UserId, out var waiting)) { closedByItself.Remove(a.UserId); waiting.Cancel(); return $"{DiscordWebhook.Plain(a.DisplayName)}'s launch was cancelled."; }
        if (IsStarting(a.UserId)) return $"{DiscordWebhook.Plain(a.DisplayName)} is still starting. Try again in a minute.";
        closedByItself.Remove(a.UserId);
        if (!tracked.TryGetValue(a.UserId, out var t)) return $"{DiscordWebhook.Plain(a.DisplayName)} isn't running.";
        try
        {
            using var p = Process.GetProcessById(t.Pid);
            if (IsSameProcess(p, t)) p.Kill(); // PID-reuse guard
        }
        catch (Exception) when (StillRunning(t)) // forgetting it would let a second window start, and Roblox kicks the first (error 276)
        {
            UpdateStatus($"Windows didn't let MeloBlox close {a.DisplayName}'s window. Close it yourself.");
            return $"Windows didn't let MeloBlox close {DiscordWebhook.Plain(a.DisplayName)}'s window.";
        }
        catch (Exception) { } // already exited
        Drop(a.UserId);
        RefreshLive();
        return $"Ended {DiscordWebhook.Plain(a.DisplayName)}.";
    }

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hWnd, string app, string? id);

    // Double-click a row: bring its Roblox window to the front, or launch it into the link box game / selected favorite.
    async Task OpenOrLaunchSelectedAsync()
    {
        if (SelectedAccount is not { } a) return;
        if (NeedsRejoin(a.UserId)) { await RejoinAsync(a); return; }
        SetHidden(a.UserId, false);
        if (BringToFront(a.UserId)) { RefreshLive(); return; }
        var target = LinkParser.Parse(linkBox.Text);
        if (target == null && favoritesList.SelectedItems.Count > 0 && favoritesList.SelectedItems[0].Tag is Favorite f)
            target = new LaunchTarget(f.PlaceId);
        await LaunchAsync(a, target ?? Launcher.Home); // nothing chosen: open Roblox home so the user picks a game
    }

    static bool IsSameProcess(Process p, TrackedInstance t) =>
        p.ProcessName == InstanceTracker.ProcessName
        && Math.Abs((p.StartTime.ToUniversalTime() - t.StartedUtc).TotalSeconds) <= 2;

    void RefreshFavorites()
    {
        favoritesList.Items.Clear();
        foreach (var f in Data.Favorites) favoritesList.Items.Add(new ListViewItem(f.Name) { Tag = f });
    }

    void UpdateStatus(string? note = null)
    {
        statusLabel.Text = (note != null ? note + "  |  " : "") + (SingletonLock.MultiLaunchSupported ? Lock.Owned ? "Multi-launch on" : "Close Roblox to enable multi-launch" : "Multi-launch unavailable")
            + (ReadOnly ? "  |  Read-only: data file is corrupt, changes will not be saved" : "");
    }

    /// <summary>The only place that writes the store. False when read-only or the write failed.</summary>
    internal bool Save(bool tell = true)
    {
        if (ReadOnly) return false;
        try { Store.Save(Data); return true; }
        catch (Exception)
        {
            if (tell) MessageBox.Show(this, "Could not save your data file. Your change was not kept.", "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    async Task AddAccountAsync()
    {
        if (ReadOnly) return;
        try
        {
            // only accept a cookie Roblox actually recognises: right after login it can still be a stale/rotating one
            var cookie = await LoginForm.ShowLoginAsync(this, async c =>
            {
                try { await Api.GetAuthenticatedUserAsync(c); return true; }
                catch (SessionExpiredException) { return false; }
                catch (Exception) { return true; } // other failures: close and let the call below report them
            });
            if (cookie == null) return;
            var (id, name, display) = await Api.GetAuthenticatedUserAsync(cookie);
            var i = Data.Accounts.FindIndex(a => a.UserId == id);
            var acc = new Account(id, name, display, Store.Protect(cookie), BrowserTrackerId: i >= 0 ? Data.Accounts[i].BrowserTrackerId : 0); // NeedsRelogin cleared
            var prev = Data.Accounts.ToList();
            if (i >= 0) Data.Accounts[i] = acc; else Data.Accounts.Add(acc);
            if (!Save()) Data.Accounts = prev;
        }
        catch (Exception ex) // never surface ex.Message: it could carry request details
        {
            var why = ex switch
            {
                SessionExpiredException => "Roblox didn't accept that login. Try again.",
                RateLimitedException => "Roblox is rate-limiting. Wait a minute and try again.",
                ChallengeRequiredException => "Roblox wants this account to confirm it's human. Sign in on roblox.com, finish the check there, then try again.",
                RobloxRefusedException r => $"Roblox refused (error {r.Status}{(r.Reason != null ? ": " + r.Reason : "")}).",
                HttpRequestException { StatusCode: { } code } => $"Roblox refused the request (error {(int)code}).",
                HttpRequestException => "Couldn't reach Roblox. Check your connection and try again.",
                TaskCanceledException => "Roblox didn't answer in time. Check your connection and try again.",
                _ => $"Something went wrong ({ex.GetType().Name}).",
            };
            MessageBox.Show(this, "Could not add account. " + why, "MeloBlox", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshAccountRows();
    }

    void RemoveSelected()
    {
        if (ReadOnly || SelectedAccount is not { } a) return;
        if (MessageBox.Show(this, $"Remove {a.DisplayName} (@{a.Username})?", "Remove account", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var prev = Data.Accounts.ToList();
        Data.Accounts.RemoveAll(x => x.UserId == a.UserId);
        if (!Save()) Data.Accounts = prev;
        else Drop(a.UserId); // stop tracking; the process itself is left running
        RefreshAccountRows();
    }

    async Task LaunchFromBoxAsync()
    {
        if (SelectedAccount is not { } a) { UpdateStatus("Pick an account"); return; }
        var target = LinkParser.Parse(linkBox.Text);
        if (target == null && string.IsNullOrWhiteSpace(linkBox.Text)) { await OpenOrLaunchSelectedAsync(); return; } // no link: favorite or Roblox home
        if (target == null) { UpdateStatus("Not a Roblox game or server link"); return; }
        await LaunchAsync(a, target);
    }

    const string NoRoblox = "Roblox isn't installed on this PC. Install it from roblox.com/download, then try again.";

    static string ErrorNote(Exception ex) => ex switch
    {
        UpdateWouldCloseWindowsException => "Roblox has an update, and installing it closes every open Roblox window. Close them all (also in the tray), then launch this one first.",
        RateLimitedException => "Roblox is rate-limiting; wait a few seconds and try again",
        ChallengeRequiredException => "Roblox wants this account to confirm it's human. Click Add account, sign in to it again and finish the check, then launch.",
        RobloxRefusedException r => $"Roblox refused the launch (error {r.Status}{(r.Reason != null ? ": " + r.Reason : "")}).",
        // a status code means Roblox answered but refused; no code means the network failed
        HttpRequestException { StatusCode: { } code } => $"Roblox refused the launch (error {(int)code}). Try again in a minute.",
        HttpRequestException => "Couldn't reach Roblox. Check your connection.",
        TaskCanceledException => "Roblox didn't answer in time. Check your connection and try again.",
        _ => "Couldn't launch Roblox.",
    };

    // One browser id per account, made on its first launch and saved, the way a real browser keeps its own
    long TrackerIdFor(long userId)
    {
        var i = Data.Accounts.FindIndex(a => a.UserId == userId);
        if (i < 0) return Launcher.NewBrowserTrackerId();
        if (Data.Accounts[i].BrowserTrackerId == 0)
        {
            Data.Accounts[i] = Data.Accounts[i] with { BrowserTrackerId = Launcher.NewBrowserTrackerId() };
            Save(); // read-only or failed save: it still works for this session
        }
        return Data.Accounts[i].BrowserTrackerId;
    }

    readonly Dictionary<long, PlayerVersion> players = new(); // last known versions: without one, the wrong version could start and Roblox's installer closes every window
    readonly Dictionary<long, DateTime> refusedAtUtc = new(); // accounts whose window Roblox closed right away

    internal async Task LaunchAsync(Account account, LaunchTarget target, Action<string>? report = null)
    {
        // quick retries of a refused account only add failed sign-ins, so hold it back for a while
        if (refusedAtUtc.TryGetValue(account.UserId, out var refused) && Launcher.CooldownLeft(refused, DateTime.UtcNow) is { } left && left > TimeSpan.Zero)
        {
            UpdateStatus($"{account.DisplayName} was refused by Roblox at sign-in. Try again in {Math.Ceiling(left.TotalMinutes)} min: retrying sooner doesn't help.");
            report?.Invoke($"Roblox refused its sign-in. Try again in {Math.Ceiling(left.TotalMinutes)} min.");
            return;
        }
        // the same account in two windows makes games kick it ("save was updated from another server")
        if (tracked.ContainsKey(account.UserId) || IsStarting(account.UserId))
        {
            UpdateStatus($"{account.DisplayName} is already running or queued. Right-click > Rejoin to restart it.");
            report?.Invoke("already starting or queued.");
            return;
        }
        starting.Add(account.UserId); // also blocks a duplicate while it waits in the queue
        var seq = ++launchSeq;
        var released = false;
        string? note = null;
        using var cancel = new CancellationTokenSource();
        queued[account.UserId] = cancel;
        UpdateEnabled();
        var inGate = false;
        try
        {
            await launchGate.WaitAsync(cancel.Token); // one launch at a time, spaced by Launcher.LaunchGap
            inGate = true;
            var wait = Launcher.WaitBeforeNext(lastLaunchUtc, DateTime.UtcNow, Launcher.LaunchGap);
            if (wait > TimeSpan.Zero)
            {
                UpdateStatus($"Waiting {Math.Ceiling(wait.TotalSeconds)}s before launching {account.DisplayName} (avoids Roblox's human check)…");
                await Task.Delay(wait, cancel.Token);
            }
            // once held, wait for 10 calm seconds: after a cancelled check the next one shows up within a few
            for (var calm = QueueHeldBy() == null ? 10 : 0; calm < 10 && !IsDisposed; calm++)
            {
                if (QueueHeldBy() is { } held) { calm = -1; UpdateStatus($"{account.DisplayName} is next. Waiting for {held}"); }
                await Task.Delay(1000, cancel.Token);
            }
            if (IsDisposed) return;
            queued.Remove(account.UserId); // from here it really starts
            if (Data.Accounts.FirstOrDefault(x => x.UserId == account.UserId) is not { } current) return; // removed while queued
            account = current; // you may have signed in to it again while it waited: use that login, not the old one
            // Without the lock, Roblox tells the window that's already open to quit when a new one starts: never launch over a running game
            if (SingletonLock.MultiLaunchSupported && !Lock.TryAcquire() && InstanceTracker.RobloxPids().Count > 0)
            {
                note = $"{account.DisplayName} not launched: close all Roblox windows first";
                if (report == null && seq == launchSeq) // one message, not one per queued account
                    MessageBox.Show(this, "Roblox was already open before MeloBlox, so Roblox allows only one window. Launching now would close the game that's running.\n\nClose every Roblox window (also check the tray by the clock), wait until MeloBlox says \"Multi-launch on\", then launch your accounts.",
                        "Close Roblox first", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string ticket;
            PlayerVersion? player;
            try
            {
                var cookie = Store.Unprotect(account.ProtectedCookie);
                if (target.ShareCode != null) target = await Api.ResolveShareAsync(target.ShareCode, cookie);
                player = await Api.GetPlayerVersionAsync(cookie) ?? players.GetValueOrDefault(account.UserId);
                if (player != null) players[account.UserId] = player;
                ticket = await Api.GetAuthTicketAsync(cookie);
                var ri = Data.Accounts.FindIndex(x => x.UserId == account.UserId);
                if (ri >= 0 && Data.Accounts[ri].NeedsRelogin) { Data.Accounts[ri] = Data.Accounts[ri] with { NeedsRelogin = false }; Save(); RefreshAccountRows(); }
            }
            catch (NotSupportedException)
            {
                note = "This kind of share link isn't supported. Open it in a browser and copy the game link.";
                return;
            }
            catch (Exception ex) when (ex is SessionExpiredException or System.Security.Cryptography.CryptographicException or FormatException)
            {
                var i = Data.Accounts.FindIndex(x => x.UserId == account.UserId);
                if (i >= 0) { Data.Accounts[i] = Data.Accounts[i] with { NeedsRelogin = true }; Save(); RefreshAccountRows(); }
                note = "Login expired. Click Add account and sign in to it again.";
                return;
            }
            var uri = Launcher.BuildUri(ticket, target, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), TrackerIdFor(account.UserId));
            var before = InstanceTracker.RobloxPids();
            var launchedAt = DateTime.Now;
            using var launched = Launcher.Launch(uri, player);
            lastLaunchUtc = DateTime.UtcNow;
            lastTargets[account.UserId] = target; // for Rejoin
            launchGate.Release(); released = true; // let the next queued launch start its wait
            UpdateStatus("Waiting for Roblox window…");
            var pid = launched?.Id ?? await InstanceTracker.WaitForNewPidAsync(before, TimeSpan.FromSeconds(20));
            DateTime? started = null;
            if (pid is int pp)
            {
                try
                {
                    using var p = Process.GetProcessById(pp);
                    var st = p.StartTime;
                    if (st >= launchedAt - TimeSpan.FromSeconds(2)) started = st.ToUniversalTime();
                }
                catch (Exception) { } // exited already
            }
            var game = target == Launcher.Home ? "Roblox home" : GameLabel(target.PlaceId);
            if (started is { } su && pid is int pid2 && !tracked.Values.Any(t => t.Pid == pid2) && Data.Accounts.Any(x => x.UserId == account.UserId))
            {
                Track(new TrackedInstance(account.UserId, pid2, game, su, target));
                // Roblox keeps one saved login per PC: home-screen windows can fall back to the last account after an error
                if (target == Launcher.Home && tracked.Count > 1)
                    note = "Tip: with several accounts, pick the game in MeloBlox (link or favorite) so each window keeps its own account";
            }
            else { handedOff[account.UserId] = (launchedAt.ToUniversalTime(), game); note = "Looking for its Roblox window…"; }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { UpdateStatus(note = $"{account.DisplayName}'s launch cancelled"); }
        catch (FileNotFoundException) { note = NoRoblox; }
        catch (Exception ex) { note = ex is Win32Exception w ? $"Couldn't start Roblox (error {w.NativeErrorCode})." : ErrorNote(ex); }
        finally
        {
            if (inGate && !released) launchGate.Release();
            queued.Remove(account.UserId);
            starting.Remove(account.UserId);
            UpdateEnabled();
            report?.Invoke(note ?? "started. Use /status to see when it's in the game.");
            if (seq == launchSeq) UpdateStatus(note); // a newer launch owns the status line
        }
    }

    void OpenServers()
    {
        if (LinkParser.Parse(linkBox.Text) is not { PlaceId: > 0 } t) { UpdateStatus("Paste a game link first"); return; }
        var placeId = t.PlaceId;
        new ServerListForm(placeId, Api, async job =>
        {
            if (SelectedAccount is not { } a) { UpdateStatus("Pick an account"); return; }
            await LaunchAsync(a, new LaunchTarget(placeId, JobId: job));
        }).Show(this);
    }

    void SaveFavorite()
    {
        if (ReadOnly || LinkParser.Parse(linkBox.Text) is not { PlaceId: > 0 } t) return;
        if (Data.Favorites.Any(f => f.PlaceId == t.PlaceId)) { UpdateStatus("Already a favorite"); return; }
        var name = Prompt("Favorite name", $"Place {t.PlaceId}");
        if (string.IsNullOrWhiteSpace(name)) return;
        Data.Favorites.Add(new Favorite(t.PlaceId, name.Trim()));
        if (!Save()) Data.Favorites.RemoveAt(Data.Favorites.Count - 1);
        RefreshFavorites();
    }

    void RemoveFavorite()
    {
        if (ReadOnly || favoritesList.SelectedItems.Count == 0 || favoritesList.SelectedItems[0].Tag is not Favorite f) return;
        var prev = Data.Favorites.ToList();
        Data.Favorites.Remove(f);
        if (!Save()) Data.Favorites = prev;
        RefreshFavorites();
    }

    string? Prompt(string title, string def, bool secret = false)
    {
        using var dlg = new Form
        {
            Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false, ClientSize = LogicalToDeviceUnits(new Size(300, 80)), BackColor = Bg, ForeColor = Color.White,
        };
        var box = new TextBox { Text = def, Left = LogicalToDeviceUnits(10), Top = LogicalToDeviceUnits(10), Width = LogicalToDeviceUnits(280), BackColor = Head, ForeColor = Color.White, UseSystemPasswordChar = secret };
        var ok = new Button { Text = "OK", Left = LogicalToDeviceUnits(130), Top = LogicalToDeviceUnits(44), AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = LogicalToDeviceUnits(215), Top = LogicalToDeviceUnits(44), AutoSize = true, DialogResult = DialogResult.Cancel };
        dlg.Controls.AddRange([box, ok, cancel]);
        dlg.AcceptButton = ok; dlg.CancelButton = cancel;
        return dlg.ShowDialog(this) == DialogResult.OK ? box.Text : null;
    }
}
