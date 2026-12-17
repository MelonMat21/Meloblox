namespace MeloBlox.UI;

static class Ui
{
    /// <summary>A size given at 100% scaling, scaled to the PC's display scaling and kept inside its screen.</summary>
    public static Size Fit(Control c, int w, int h)
    {
        var area = Screen.FromControl(c).WorkingArea;
        var s = c.LogicalToDeviceUnits(new Size(w, h));
        return new Size(Math.Min(s.Width, area.Width), Math.Min(s.Height, area.Height));
    }
}
