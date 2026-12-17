# MeloBlox: multi-account Roblox launcher (design)

Date: 2026-12-17

## Intent

The user wants to run several of their own Roblox accounts at the same time, each playing a different game,
without logging out and in. They want their own version of Roblox Account Manager (RAM) rather than using RAM itself,
trimmed to what they need.

## Goals (v1)

1. **Account list.** Add an account through a built-in Roblox login window (no manual cookie copying). Remove an account.
   Show username and display name.
2. **Launch.** Pick an account, paste a game link or place ID, click Launch: that account opens in that game in its own
   Roblox window.
3. **Multi-instance.** Every launch opens a new Roblox window; earlier ones keep running.
4. **Favorites.** Save a game (place ID + name) and relaunch it in one click with the selected account.
5. **Join a specific server.**
   - Paste a server link (public server link with a job ID, or a private server link) and join it.
   - Or open a server list for a place (player count, max players, ping) and join a chosen server.

## Non-goals

Joining a friend's server, account groups/notes, a local web API, auto-rejoin, anything that plays unattended,
syncing between PCs, exporting saved logins, macOS/Linux.

## Anti-goals (failure even if it works)

- Saved logins readable by anything but this Windows user: no plaintext session cookie on disk, in logs, or in error
  messages.
- Breaking the user's normal Roblox use (closing their windows, changing Roblox settings or files).
- Features for ban evasion or bots.

## Constraints and facts found

- This PC has the .NET 10 SDK, the WebView2 runtime (Edge 159), and Roblox installed under `%LOCALAPPDATA%\Roblox`.
- Roblox allows one client per PC by holding a named system-wide lock at startup. Known names: `ROBLOX_singletonMutex`
  (older), `ROBLOX_singletonEvent` (current). The launcher creates and holds **both** for as long as it runs, so every
  Roblox client starts as a non-first instance. Multi-instance only works while MeloBlox is open: say so in the UI.
  **Builder must verify on this PC** which name the installed client uses (Sysinternals Handle or a test launch of two
  accounts) before relying on it.
- *My call:* if Roblox is already running when MeloBlox starts, MeloBlox can't take the lock. It still starts, shows
  "Close Roblox to enable multi-launch", and tries to take the lock again before every launch. No background monitoring,
  and it never closes the user's Roblox windows.
- *My call:* building starts with a throwaway spike: hold the lock, launch two accounts into two games with the
  auth-ticket flow, and confirm both stay open. This checks the lock name and also whether Roblox's newer
  device-bound sessions break the ticket flow. The UI is built after the spike. *User's decision:* if the lock
  trick fails, build the app anyway as a single-window launcher (accounts, favorites, server join) and show that
  multi-launch is unavailable. If the ticket flow itself fails, stop and report: nothing else works without it.
- Roblox can change the lock name, the launch protocol, or the auth endpoints at any time; keep each in one place.

## Approaches considered

| Approach | Trade-off | Chosen? |
|---|---|---|
| A. Lock-holder only, accounts signed in via separate browser profiles | Least code, stores no logins; clumsy switching | No |
| B. Small PowerShell launcher (paste cookie, launch) | Zero install, readable; no login window, weak UI for server lists | No |
| C. Own RAM-style desktop app in C# (WinForms + WebView2) | More work; login window, server list and favorites become practical | **Yes**, user's pick |

## How it works

**Stack:** C# .NET 10, WinForms, `Microsoft.Web.WebView2` NuGet package, `System.Security.Cryptography.ProtectedData`.
Single-window app, plus a login window and a server-list window.

**Storage:** `%LOCALAPPDATA%\MeloBlox\data.json`:
- accounts: user ID, username, display name, session cookie encrypted with Windows DPAPI (`ProtectedData`, CurrentUser scope),
  stored as base64.
- favorites: place ID, game name. *Builder's/my call: favorites are one shared list, not per account, since the user
  picks the account at launch time anyway.*
Write atomically (temp file + replace) so a crash can't wipe saved accounts.

**Adding an account:** open a WebView2 window on `https://www.roblox.com/login` with a fresh, temporary browser profile
folder (so accounts don't bleed into each other). When the `.ROBLOSECURITY` cookie appears, read it, call
`https://users.roblox.com/v1/users/authenticated` for ID and names, save, close the window, delete the temp profile.
Re-adding an existing user ID updates its cookie.

**Launching (one account, one game):**
1. Get a one-time auth ticket: `POST https://auth.roblox.com/v1/authentication-ticket` with the account cookie and
   `Referer: https://www.roblox.com/`. The first call returns 403 with an `x-csrf-token` header; repeat with that token.
   The ticket comes back in the `rbx-authentication-ticket` response header.
2. Start the `roblox-player:` protocol URL (via `Process.Start` with shell execute), containing the ticket, launch time,
   and a URL-encoded `placelauncherurl`:
   - plain game: `https://www.roblox.com/Game/PlaceLauncher.ashx?request=RequestGame&placeId={id}`
   - specific server: `request=RequestGameJob&placeId={id}&gameId={jobId}`
   - private server: `request=RequestPrivateGame&placeId={id}&linkCode={code}`
   Builder: confirm the current URL format against Roblox Account Manager's source or a fresh browser launch.
3. A 401 means the saved login expired: mark the account "needs re-login" in the list.

**Link parsing:** accept a bare place ID; `roblox.com/games/{placeId}/...` (with optional `privateServerLinkCode=`);
`roblox.com/games/start?placeId=..&gameInstanceId=..`. Newer `roblox.com/share?code=..&type=Server` links need resolving
through Roblox's share-link API; *my call: support them if the resolve call is straightforward, else show a clear
"unsupported link" message.*

**Server list:** `GET https://games.roblox.com/v1/games/{placeId}/servers/Public?limit=100` (follow `nextPageCursor`
with a "load more" button). Show players/max and ping; double-click joins with the selected account.

## Tests

Unit tests for link parsing (every format above plus junk input) and for a DPAPI save/load round trip.
Manual check: launch two accounts into two different games at once and confirm both stay open.

## Left to the builder

Layout and styling, project and file structure, error-message wording, HTTP client details, how ping is displayed.

## Launch check result (2026-12-17)

- Roblox version-dd5930ab197f4590 creates both `ROBLOX_singletonMutex` and `ROBLOX_singletonEvent`.
- Holding both before launch did **not** keep a second window open: the user's two-account LaunchCheck kept one window. A controller test without logins kept one window both with and without the lock.
- The ticket flow itself works: the account launched signed in.
- Outcome: MeloBlox ships in single-window mode (`SingletonLock.MultiLaunchSupported = false`), as the user decided. Flip it to `true` if a future Roblox version allows it again.

- Update: the lock held ROBLOX_singletonEvent as an event; current Roblox opens it as a mutex. Both names are now held as owned mutexes and multi-launch is back on (untested with real accounts). The earlier check was also muddied by a broken roblox-player link registration.
