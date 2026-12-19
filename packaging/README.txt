MeloBlox - run several Roblox accounts at once
==============================================

What you need
- Windows 10 or 11 (64-bit).
- Roblox installed (roblox.com/download). Open it once so it finishes setting up.
- Nothing else. MeloBlox includes everything it needs. If the login window ever says
  WebView2 is missing, click Yes and install it from Microsoft's page.

Start
1. Unzip this folder anywhere (for example Documents\MeloBlox). Don't run it from inside the zip.
2. Close every Roblox window, then double-click MeloBlox.exe.
   If Windows shows "Windows protected your PC", click More info > Run anyway.
3. The bottom line should say "Multi-launch on". If it says "Close Roblox to enable multi-launch",
   close all Roblox windows (check the tray by the clock too). It switches by itself within a second.

Add your accounts
- Click Add account and sign in. Repeat for each account.
- Accounts are saved only on this PC and this Windows user. On another PC, add them again.

Play
- Select an account and click Launch (or double-click it).
- Paste a game link first to go straight into that game, or leave it empty to open Roblox home.
- Save games you play often with Save as favorite, then double-click a favorite to launch the selected account in it.
- Accounts start one at a time, at least 20 seconds apart. Waiting ones show "Queued".
  To take one out, select it and click Cancel launch.

Low CPU and Anti-AFK
- Low CPU makes the windows you aren't using lighter on your PC.
- Anti-AFK taps Space in each window every 10 minutes, except the window you have in front.
  It can't tap while the PC is asleep or locked.
- MeloBlox remembers both, and finds its open windows again after a restart.

Hide the windows
- Click Hide (selected account) or Hide all. The games keep running. Double-click an account to show its window.
- The Status column tells you when a window disconnects or needs a verification, and Windows shows a notification.

Discord alerts (optional)
- In Discord, make a private text channel, then: channel settings > Integrations > Webhooks >
  New Webhook > Copy Webhook URL. In MeloBlox, click Discord > Connect alerts and paste it.
- You get a message when an account needs you, and one message that shows every account's status.
- Keep that link secret: anyone who has it can post in your channel.
- To check, rejoin or end accounts from Discord, connect your own bot. Steps: github.com/MelonMat21/Meloblox

If something goes wrong
- "Verification needed": complete it yourself in the Roblox window. The next account waits until you do.
  MeloBlox can't solve or stop these checks.
- "Connection failed (279)": the game's server didn't answer. MeloBlox rejoins once by itself after a minute.
- "Disconnected", "Verification failed" or "Wrong account": double-click the account to rejoin.
  Don't press Roblox's Retry or Reconnect: they can sign in as another account.
- "Sign in again" next to an account: click Add account and sign in to that account again.
- Hover over any button in MeloBlox to see what it does.
