using MeloBlox.Core;

namespace MeloBlox.UI;

/// <summary>Non-modal browser for a game's public servers; double-click or Join hands the job id to joinJob.</summary>
public sealed class ServerListForm : Form
{
    static readonly Color Bg = ColorTranslator.FromHtml("#1F1F1F");
    static readonly Color Head = ColorTranslator.FromHtml("#2A2A2A");
    static readonly Color Sel = ColorTranslator.FromHtml("#2D3F5A");

    readonly long placeId;
    readonly RobloxApi api;
    readonly Func<string, Task> joinJob;
    readonly DataGridView grid = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false, BorderStyle = BorderStyle.None, EnableHeadersVisualStyles = false, BackgroundColor = Bg,
        GridColor = Head, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
    };
    readonly Button joinButton = new() { Text = "Join", AutoSize = true, Enabled = false };
    readonly Button moreButton = new() { Text = "Load more", AutoSize = true, Enabled = false };
    readonly Label statusLabel = new() { Dock = DockStyle.Bottom, TextAlign = ContentAlignment.MiddleLeft, BackColor = Head };
    string? cursor;
    bool loading, joining, failed;

    public ServerListForm(long placeId, RobloxApi api, Func<string, Task> joinJob)
    {
        this.placeId = placeId; this.api = api; this.joinJob = joinJob;
        Text = $"Servers - place {placeId}";
        Size = Ui.Fit(this, 560, 480);
        statusLabel.Height = LogicalToDeviceUnits(24);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Bg; ForeColor = Color.White;

        grid.Columns.Add("players", "Players");
        grid.Columns.Add("ping", "Ping");
        grid.Columns.Add("job", "Job ID");
        grid.Columns[0].FillWeight = 20; grid.Columns[1].FillWeight = 15; grid.Columns[2].FillWeight = 65;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Head; grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Head;
        grid.DefaultCellStyle.BackColor = Bg; grid.DefaultCellStyle.ForeColor = Color.White;
        grid.DefaultCellStyle.SelectionBackColor = Sel; grid.DefaultCellStyle.SelectionForeColor = Color.White;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6), BackColor = Bg };
        bar.Controls.AddRange([joinButton, moreButton]);
        foreach (var b in new[] { joinButton, moreButton })
        { b.FlatStyle = FlatStyle.Flat; b.ForeColor = Color.White; b.BackColor = Head; }

        Controls.Add(grid); // fill first so docked edges are laid out around it
        Controls.Add(bar);
        Controls.Add(statusLabel);

        grid.SelectionChanged += (_, _) => UpdateEnabled();
        grid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await JoinSelectedAsync(); };
        joinButton.Click += async (_, _) => await JoinSelectedAsync();
        moreButton.Click += async (_, _) => await LoadAsync();
        Shown += async (_, _) => await LoadAsync();
    }

    void UpdateEnabled()
    {
        joinButton.Enabled = !joining && grid.SelectedRows.Count > 0;
        moreButton.Enabled = !loading && (cursor != null || failed);
        moreButton.Text = failed ? "Retry" : "Load more";
    }

    async Task LoadAsync()
    {
        if (loading) return;
        loading = true; failed = false; UpdateEnabled();
        statusLabel.Text = "Loading…";
        try
        {
            var page = await api.GetServersAsync(placeId, cursor);
            if (IsDisposed) return;
            foreach (var s in page.Servers)
                grid.Rows.Add($"{s.Playing}/{s.MaxPlayers}", s.Ping?.ToString() ?? "", s.JobId);
            cursor = page.NextCursor;
            statusLabel.Text = grid.Rows.Count == 0 ? "No public servers" : $"{grid.Rows.Count} servers";
        }
        catch (Exception ex)
        {
            failed = true;
            if (!IsDisposed) statusLabel.Text = ErrorNote(ex);
        }
        finally
        {
            loading = false;
            if (!IsDisposed) UpdateEnabled();
        }
    }

    async Task JoinSelectedAsync()
    {
        if (joining || grid.SelectedRows.Count == 0 || grid.SelectedRows[0].Cells[2].Value is not string job) return;
        joining = true; UpdateEnabled();
        try { await joinJob(job); }
        catch (Exception ex) { if (!IsDisposed) statusLabel.Text = ErrorNote(ex); }
        finally { joining = false; if (!IsDisposed) UpdateEnabled(); }
    }

    static string ErrorNote(Exception ex) => ex switch
    {
        RateLimitedException => "Roblox is rate-limiting; wait a few seconds and try again",
        HttpRequestException => "Couldn't reach Roblox. Check your connection.",
        TaskCanceledException => "Roblox didn't answer in time. Try again.",
        _ => "Something went wrong.",
    };
}
