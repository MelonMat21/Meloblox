// Throwaway tool, delete after v1 ships.
using System.Text;
using MeloBlox.Core;

Console.WriteLine("Close all Roblox windows first.");
using var singleton = new SingletonLock();
Console.WriteLine($"Singleton lock owned: {(singleton.TryAcquire() ? "yes" : "no")}");

for (var n = 1; n <= 2; n++)
{
    Console.WriteLine($"--- Account {n} ---");
    Console.Write("Cookie (hidden): ");
    var cookie = ReadMasked();
    Console.Write("Place ID: ");
    long placeId;
    while (!long.TryParse(Console.ReadLine()?.Trim(), out placeId))
        Console.Write("Enter a number: ");
    try
    {
        var ticket = new RobloxApi().GetAuthTicketAsync(cookie).GetAwaiter().GetResult();
        Launcher.Launch(Launcher.BuildUri(ticket, new LaunchTarget(placeId),
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Launcher.NewBrowserTrackerId()));
    }
    catch (Exception ex)
    {
        // Never print ex.Message/stack: could echo request details.
        Console.WriteLine($"Account {n} failed: {ex.GetType().Name} (see type; details withheld).");
        Console.WriteLine("Press Enter to exit."); // keep a double-clicked window open
        Console.ReadLine();
        return 1;
    }
    Console.WriteLine($"Launched account {n}");
}

Console.WriteLine("Both launched. Check that both Roblox windows stay open, then press Enter to exit (this releases the lock).");
Console.ReadLine();
return 0;

static string ReadMasked()
{
    var sb = new StringBuilder();
    while (true)
    {
        var k = Console.ReadKey(intercept: true);
        if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return sb.ToString(); }
        if (k.Key == ConsoleKey.Backspace)
        {
            if (sb.Length > 0) { sb.Length--; Console.Write("\b \b"); }
        }
        else if (!char.IsControl(k.KeyChar)) { sb.Append(k.KeyChar); Console.Write('*'); }
    }
}
