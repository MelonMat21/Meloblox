# MeloBlox

Run several Roblox accounts at the same time, each in its own window, from one simple dashboard.

- Add accounts through a built-in Roblox login window
- Launch several accounts at once, into Roblox home, a game, a favorite or a specific server
- See every running window with its live status, game, CPU, memory and running time
- **Hide** the Roblox windows and get a Windows notification when one disconnects or needs a verification
- Optional **Discord** alerts, plus one message that shows every account's status and running time
- Optional **Discord bot** to check, rejoin or end accounts from your phone
- Fix a disconnected or wrong account by double-clicking it
- Optional **Low CPU** and **Anti-AFK**
- Remembers your settings, and finds its open windows again after a restart

> MeloBlox is a fan-made tool and is not affiliated with or endorsed by Roblox Corporation.

---

## Contents

- [Download and install](#download-and-install)
- [Quick start](#quick-start)
- [The main window](#the-main-window)
- [Guide](#guide)
- [Troubleshooting](#troubleshooting)
- [Privacy and safety](#privacy-and-safety)
- [How several windows work](#how-several-windows-work)
- [Build from source](#build-from-source)

---

## Download and install

**You need:** Windows 10 or 11 (64-bit) and Roblox installed ([roblox.com/download](https://www.roblox.com/download)). Open Roblox once so it finishes setting up.

1. Go to **[Releases](https://github.com/MelonMat21/Meloblox/releases/latest)** and download **MeloBlox.zip**.
2. Right-click the zip and choose **Extract All…**. Put the folder anywhere, for example `Documents\MeloBlox`. Don't run the app from inside the zip.
3. Double-click **MeloBlox.exe**.

Nothing else needs to be installed. MeloBlox brings everything it needs.

**"Windows protected your PC"?** That appears because the app isn't code-signed. Click **More info → Run anyway**. You only need to do this the first time.

---

## Quick start

1. **Close every Roblox window**, including any in the taskbar tray.
2. Open **MeloBlox**. The bottom line should say **Multi-launch on**.
3. Click **Add account** and sign in to a Roblox account. Repeat for each account.
4. Select an account and click **Launch** (or double-click the account).
5. Select the next account and launch it too. Each one opens in its own window.

That's it. Read on for the details.

---

## The main window

```
Game     [ paste a game link… ]  [Launch Alt2]  [Servers…]  [Save as favorite]
Account  [Add account] [Remove account] [Rejoin] [End Roblox] [Hide] [Hide all] [My Roblox]
         ☐ Low CPU  ☐ Anti-AFK  [Set click spot]  [Discord]
──────────────────────────────────────────────────────────────────────────────────────────────
Account      Status                  Game            CPU    Memory    Running time  Window
Running (2)
  Alt1       ● In game               Grow a Garden   9.9%   1033 MB   0:51:00       Hidden
  Alt2       ⚠ Verification needed   Roblox home    10.5%   1291 MB   0:12:00       Shown
Not running (2)
  Alt3       … Queued
  Alt4       Not running
──────────────────────────────────────────────────────────────────────────────────────────────
Alt3 is next. Waiting for Alt2's verification: complete it, or End Roblox on it to skip it  |  Multi-launch on
```

Your favorites are listed on the right.

| Part | What it does |
|---|---|
| **Game row** | Choose where the selected account goes: paste a link, or leave it empty for Roblox home. |
| **Account row** | Add, remove, rejoin, close or hide accounts, plus your own Roblox, Low CPU, Anti-AFK and its click spot, and Discord alerts. |
| **Account list** | Every account, grouped into Running and Not running. |
| **Favorites** | Games you saved. Double-click one to launch the selected account in it. |
| **Bottom line** | What MeloBlox is doing, any error, and whether multi-launch is on. |

**What the status means**

| Status | Meaning | What to do |
|---|---|---|
| ● **In game** / ● **Roblox home** / … **Joining** | Everything is fine. | Nothing |
| … **Queued** | Waiting its turn to launch. | Nothing, or click **Cancel launch** |
| … **Starting** | Its window is opening. | Nothing |
| ⚠ **Verification needed** | Roblox wants you to prove you're human. | Show the window and complete it yourself |
| ⚠ **Verification failed** | The check expired or failed. | Double-click the account to rejoin |
| ⚠ **Wrong account** | The window joined as another account. | Double-click the account to rejoin |
| ✖ **Disconnected (AFK)** | Kicked for being idle. | Double-click the account to rejoin |
| ✖ **Connection failed (279)** | The game's server didn't answer, often because the game is restarting its servers. | Nothing: MeloBlox rejoins it after a minute, once per half hour. If it fails again, wait a few minutes and double-click the account |
| ✖ **Disconnected (error 276)** | The same account joined from somewhere else. | Double-click the account to rejoin |
| ⚠ **Sign in again** | The saved login expired. | Click **Add account** and sign in to it again |
| ● **Status unknown** | MeloBlox can't read this window's state. | Look at the window yourself |
| **Not running** | No window open for this account. | Launch it when you want to play |

Hover over any button to see what it does.

---

## Guide

### Adding an account

1. Click **Add account**. A Roblox login window opens.
2. Sign in the way you normally do: password, email code, passkey, Google or Apple.
3. The window closes by itself once Roblox accepts the login, and the account appears in the list.

To refresh an expired login, do the same thing with the same account. It replaces the old login.

### Launching

Select an account, then:

| You want to… | Do this |
|---|---|
| Open Roblox and pick a game yourself | Leave the link box empty and click **Launch**. |
| Join a specific game | Paste the game's link (from roblox.com) and click **Launch**. |
| Join a private server | Paste the private server link and click **Launch**. |
| Join a game you saved | Double-click it in **Favorites**. |
| Bring a running window to the front | Double-click the account. |
| Restart a disconnected or wrong account | Double-click the account. |

**Launch queue:** launches are spaced at least **20 seconds apart**, to lower the chance that Roblox asks you to prove you're human. You can launch several accounts right after each other. Each waits its turn (**… Queued**), and the bottom line shows the countdown. To take one out of the queue, select it and click **Cancel launch**.

**One window per account:** the same account can't run in two windows, because games kick you for that ("save was updated from another server"). MeloBlox stops you from doing it by accident.

### Choosing a server

1. Paste a game link.
2. Click **Servers…** to see that game's public servers, with player counts and ping.
3. Select an account in the main window, then double-click a server (or click **Join**).

### Favorites

1. Paste a game link and click **Save as favorite**, then give it a name.
2. Double-click a favorite to launch the selected account into that game.
3. Right-click a favorite to remove it.

### Rejoin (wrong account after an error)

Roblox keeps **one saved login per PC**, shared by every Roblox window. When a window hits a join error (such as *Error 529*) and you press Roblox's **Retry**, it can switch to whichever account signed in last.

The same can happen when you open several accounts on Roblox's home screen and pick the game there. To avoid it, save the game as a favorite and launch each account with it. MeloBlox shows **⚠ Wrong account** when a window joined as somebody else.

Closing a Roblox window can also leave Roblox running in the tray by the clock. That copy belongs to no MeloBlox account and opens as the last one that signed in, which disconnects that account (*Error 276*). Right-click the tray icon and quit it.

**Don't press Retry or Reconnect.** Instead, double-click the account in MeloBlox, or select it and click **Rejoin**. It closes only that account's window and opens it again with that account's own login, in the same game.

### Hide windows and watch their status

Select an account and click **Hide** to take its Roblox window off your screen and taskbar, or click **Hide all**. The game keeps running. **Double-click the account** to show its window again. If the account was disconnected, failed a verification or joined as the wrong account, double-clicking rejoins it instead. Closing MeloBlox shows every hidden window.

The **Status** column shows what each window is doing. See [what the status means](#the-main-window).

When a window disconnects, needs a verification or joins as the wrong account, you also get a Windows notification. Click it to show that window, or to rejoin if that is what it needs.

MeloBlox starts accounts **one at a time**. The next one waits until the last one has opened and no verification is open, so a new launch doesn't pop up on top of a check. If you don't want to complete a check, click **End Roblox** on that account and the queue moves on. Anti-AFK shows a hidden window for a moment when it taps, and leaves windows with an open verification alone.

### End Roblox

Select an account and click **End Roblox** to close its window. MeloBlox only closes windows it opened itself. It never touches your other Roblox windows.

### My Roblox (your own account alongside)

**My Roblox** opens Roblox with the login saved on this PC (your main account), as a separate window next to the MeloBlox accounts.

Tip: always start **MeloBlox first**, then open your own Roblox. If Roblox is opened first, only one window can run at a time.

### Low CPU

Tick **Low CPU** to run MeloBlox's Roblox windows at a lower priority, limited to 2 CPU cores each. That's handy when several windows are idle. The window you're using, and any window that is joining or has a verification open, runs at full speed. Untick it, or close MeloBlox, to put the windows back to the settings they had.

### Anti-AFK

Tick **Anti-AFK** and every 10 minutes MeloBlox briefly taps **Space** in each of its windows, so games don't kick you for being idle.

- **Click instead of Space:** join a game, click **Set click spot**, then within 5 seconds point your mouse at a harmless spot inside that window (empty ground, not a buy or summon button). Every window in that same game gets clicked at that relative spot; windows in other games get a Space tap. Click **Clear click spot** to go back to Space.
- It waits for a 5-second pause in your typing and mouse use. If it's running late, a 1-second pause is enough, so your other accounts aren't kicked while you play one.
- MeloBlox remembers Low CPU, Anti-AFK and the click spot for next time.
- It only touches windows MeloBlox opened.
- It never touches the window you have in front, so it can't break a "Press and hold" check there. When you leave the PC, put MeloBlox in front, or the Roblox window in front gets kicked for being idle.
- It can't tap while the PC is asleep or locked. For long runs, keep a laptop plugged in and turn off sleep in Windows' power settings.
- Use it sparingly. Long, constant idling across many accounts is the kind of pattern Roblox may flag.

### Discord alerts and status

MeloBlox can post to a Discord channel through a webhook:

- **Alerts** when an account needs a verification, fails one, disconnects, joins as the wrong account, can't sign in or its window closes. If your internet is down, they are sent when it's back.
- **One status message** with every account's status, game and running time. MeloBlox edits it about once a minute, without notifying you.

To set it up:

1. In Discord, make a **private** text channel. Anyone in it can see your account names.
2. Open the channel's settings, then **Integrations > Webhooks > New Webhook > Copy Webhook URL**.
3. In MeloBlox, click **Discord > Connect alerts**, paste the link and click **OK**. A test message appears in the channel.
4. For alerts on your phone, set that channel's notifications to **All Messages**. Pin the status message so it's easy to find.

Click **Discord ✓ > Disconnect alerts** to stop.

Good to know:

- **Keep the webhook link secret.** Anyone who has it can post in your channel. If it leaks, delete the webhook in Discord.
- Your PC must be on with MeloBlox open. If the status message says it was updated more than a few minutes ago, one of them has stopped.
- Closing a window with **End Roblox** or **Rejoin** sends no alert. Closing it with its own **X** does, because MeloBlox can't tell that from a crash.
- The webhook only sends messages. To rejoin from Discord, add the bot below.

### Discord bot: status and rejoin from your phone

| Command | What it does |
|---|---|
| `/status` | Shows every account's status, game and running time. |
| `/rejoin` | Restarts every account that was disconnected, joined as the wrong account, whose window closed by itself (also while MeloBlox was closed), or that failed to start again. |
| `/rejoin account` | Restarts that account, even if it's running. |
| `/end account` | Closes that account's window, or takes it out of the launch queue. |

To set it up:

1. Go to [discord.com/developers/applications](https://discord.com/developers/applications), click **New Application** and give it a name.
2. Open **Bot**, click **Reset Token** and copy the token.
3. In MeloBlox, click **Discord > Connect bot**, paste the token and click **OK**.
4. Click **Yes** when MeloBlox offers to open Discord's page, and add the bot to your server.
5. Type `/status` in your server. If the command isn't there yet, restart Discord.

Good to know:

- **It only obeys you:** the Discord account that created the bot. Only you see its answers.
- **Keep the token secret.** Anyone who has it controls the bot. If it leaks, click **Reset Token** on Discord's site.
- Your PC must be on with MeloBlox open.
- Rejoins use the normal launch queue. An account goes back to the last game MeloBlox saw it in, also after MeloBlox or the PC restarted with its window open. After a disconnect it joins any server of that game, because the old server may be gone.
- It can't complete verifications. Do those yourself at the PC.

---

## Troubleshooting

**Only one Roblox window opens / "Close Roblox to enable multi-launch"**
Roblox was already running when MeloBlox started, so Roblox allows one window and each new one would close the last. MeloBlox won't launch in that state. Close **all** Roblox windows (check the taskbar tray and Task Manager for *RobloxPlayerBeta*). MeloBlox switches to **Multi-launch on** by itself within a second.

**All Roblox windows close at once / "Installer encountered a critical error"**
Roblox gives some accounts a different version of its app. Starting an account with the wrong version makes Roblox run its installer, which closes every open window. The error appears when two installers run at once. MeloBlox starts each account with its own version to prevent this, and doesn't launch while other windows are open if it can't find out which version to use. Opening Roblox from the website or the Start menu can still trigger it, so use MeloBlox instead.

**"Roblox has an update, and installing it closes every open Roblox window"**
That account needs a version that isn't installed yet. When you're ready, close all Roblox windows (also in the tray), launch that account first and let it update, then launch the others.

**"Roblox isn't installed on this PC"**
Install Roblox from [roblox.com/download](https://www.roblox.com/download), open it once, then try again.

**The login window says WebView2 is missing**
Click **Yes** to open Microsoft's download page, install the *WebView2 Runtime*, then click **Add account** again. Most Windows 10/11 PCs already have it.

**"Press and hold" keeps saying "Please try again"**
Hold the button without moving the mouse until it fills completely, or click it once and hold **Space**. If it keeps failing, close that window, sign in to the account at roblox.com in a browser and pass the check there, then click **Rejoin**. After many failures, wait 15–30 minutes before trying again.

**"Roblox wants this account to confirm it's human"**
Roblox wants a human check for that account. Click **Add account**, sign in to that account again, and finish the check in the login window. MeloBlox will never solve these checks for you.

**"Roblox refused the launch (error 403: User is moderated)"**
Roblox has put a moderation action (warning or ban) on that account. Sign in at roblox.com in a browser to see the notice and what to do. MeloBlox can't launch it until Roblox lifts it.

**The next account doesn't launch**
Look at the bottom line: it says what MeloBlox is waiting for, usually a verification in another window. Complete that check, or click **End Roblox** on that account to skip it.

**Can I stop Roblox's verifications?**
No. Roblox decides when to show them, sometimes in the middle of a game, and MeloBlox won't solve or avoid them. Launching and rejoining less often may help. If you leave accounts running while you're away, one that gets a verification will probably stop until you complete it.

**"Roblox is rate-limiting"**
Too many requests in a short time. Wait a minute and try again.

**An account switched to a different account after an error**
See [Rejoin](#rejoin-wrong-account-after-an-error).

**An account shows "Not running" but its window is open**
MeloBlox picks its own windows up again after a restart, but not one you opened yourself or one Roblox moved to a new process. Close that Roblox window, then launch the account from MeloBlox again.

**"Couldn't connect to Roblox's servers (network or DNS problem)"**
Your internet dropped out for a moment while the window was signing in. MeloBlox launches it once more by itself. If it keeps happening, restart your router.

**"MeloBlox is already open"**
It's already running. Check the taskbar.

---

## Privacy and safety

- **Your logins stay on your PC.** They are encrypted with Windows' own protection (DPAPI) and can only be read by your Windows user on this PC. Copying the data file to another PC won't work. Add the accounts again there.
- **MeloBlox talks only to Roblox**, and to Discord if you connect alerts or the bot. Discord gets your account names, status, games and running times, never your logins. No analytics, no servers of its own.
- **Never share your login or `.ROBLOSECURITY` cookie** with anyone, including someone claiming to "fix" MeloBlox.
- **Use at your own risk.** Roblox doesn't officially support running several copies at once and decides what is allowed on its platform, so it carries some risk. Some games also ban AFK play. Follow the [Roblox Terms of Use](https://en.help.roblox.com/hc/articles/115004647846). MeloBlox has no cheats, bots or ban-evasion features and won't get around Roblox's checks.

---

## How several windows work

Roblox normally allows one copy at a time: each copy looks for a named Windows lock, and a new copy makes the old one close. MeloBlox takes that lock first, so no Roblox copy can use it to close another. That's why MeloBlox has to be open before Roblox. It doesn't change Roblox's files or memory.

---

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows.

```powershell
git clone https://github.com/MelonMat21/Meloblox.git
cd Meloblox
dotnet test                                   # run the tests
dotnet run --project src/MeloBlox             # run MeloBlox
powershell -File packaging\publish.ps1        # build dist\MeloBlox.zip (self-contained exe + how-to)
```

**Project layout**

| Folder | Contents |
|---|---|
| `src/MeloBlox/Core` | Roblox API calls, launching, multi-launch lock, encrypted storage, Discord alerts and bot, CPU and Anti-AFK helpers |
| `src/MeloBlox/UI` | The main window, login window and server list |
| `tests/MeloBlox.Tests` | Unit tests (xUnit) |
| `packaging` | Build script and the `README.txt` that ships in the zip |
