using System.Windows.Forms;
using MeloBlox.Core;

namespace MeloBlox.Tests;

public class WindowHiderTests
{
    [Fact]
    public void Hide_ThenShowAll_BringsTheWindowBack()
    {
        Exception? failed = null;
        var ui = new Thread(() =>
        {
            try
            {
                using var mine = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new(-5000, -5000) };
                mine.Show();
                Assert.False(WindowHider.IsHidden(mine.Handle));
                Assert.True(WindowHider.Hide(mine.Handle));
                Assert.True(WindowHider.IsHidden(mine.Handle));
                WindowHider.ShowAll(); // what a restart after a crash does
                Assert.False(WindowHider.IsHidden(mine.Handle));
                Assert.False(WindowHider.Hide(IntPtr.Zero));
            }
            catch (Exception e) { failed = e; }
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start();
        ui.Join();
        Assert.Null(failed);
    }
}
