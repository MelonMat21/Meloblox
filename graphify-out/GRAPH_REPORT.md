# Graph Report - MeloBlox  (2026-12-19)

## Corpus Check
- 35 files · ~29,593 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 556 nodes · 1572 edges · 19 communities (12 shown, 7 thin omitted)
- Extraction: 86% EXTRACTED · 14% INFERRED · 0% AMBIGUOUS · INFERRED: 217 edges (avg confidence: 0.88)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `4a3bf31c`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Task
- MainForm
- LaunchTarget
- Store
- Fact
- MeloBlox.Tests.csproj
- MeloBlox: multi-account Roblox launcher (design)
- DiscordBot
- AntiAfk
- Guide
- ServerListForm
- CpuLimiter
- MeloBlox.Core
- WindowState
- MeloBlox.Tests
- LinkParserTests
- LinkParser.cs

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 110 edges
2. `AntiAfk` - 34 edges
3. `RobloxApi` - 31 edges
4. `DiscordBot` - 27 edges
5. `WindowLog` - 27 edges
6. `AppData` - 27 edges
7. `MeloBlox.Core` - 26 edges
8. `DiscordWebhook` - 25 edges
9. `InstanceTrackerTests` - 20 edges
10. `LaunchTarget` - 19 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Launcher`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Launcher.cs
- `Task 5: Main window, account list, login window` --references--> `Account`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 6: Launching and favorites` --references--> `Favorite`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 5: Main window, account list, login window` --references--> `AppData`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs

## Import Cycles
- None detected.

## Communities (19 total, 7 thin omitted)

### Community 0 - "Task"
Cohesion: 0.12
Nodes (14): Task 6: Launching and favorites, Task 7: Server list window, ServerInfo, ServerPage, ChallengeRequiredException, RateLimitedException, RobloxApi, RobloxRefusedException (+6 more)

### Community 1 - "MainForm"
Cohesion: 0.07
Nodes (5): TrackedInstance, Account, MainForm, AfkAction, SelectedAccount

### Community 2 - "LaunchTarget"
Cohesion: 0.09
Nodes (16): File Structure, Global Constraints, MeloBlox Implementation Plan, Review Focus, Task 1: Solution scaffold and link parsing, Task 3: Roblox API, launch URI, single-instance lock, Task 4: Launch check on this PC (decision gate, user runs it), Task 5: Main window, account list, login window (+8 more)

### Community 4 - "Store"
Cohesion: 0.12
Nodes (18): Task 2: Encrypted storage, AppData, Accounts, AfkSpot, AfkSpotPlace, AntiAfk, DiscordMessage, Favorites (+10 more)

### Community 5 - "Fact"
Cohesion: 0.07
Nodes (12): Task 5b: Track each account's Roblox window, InstanceTracker, LogsDir, WindowLog, CurrentPlace, Found, NoConnection, Reason (+4 more)

### Community 6 - "MeloBlox.Tests.csproj"
Cohesion: 0.17
Nodes (10): coverlet.collector (6.0.4), Microsoft.NET.Test.Sdk (17.14.1), Microsoft.Web.WebView2 (1.0.4402.50), System.Security.Cryptography.ProtectedData (11.0.1), xunit (2.9.3), xunit.runner.visualstudio (3.1.4), net10.0-windows, Microsoft.NET.Sdk (+2 more)

### Community 7 - "MeloBlox: multi-account Roblox launcher (design)"
Cohesion: 0.17
Nodes (11): Anti-goals (failure even if it works), Approaches considered, Constraints and facts found, Goals (v1), How it works, Intent, Launch check result (2026-12-17), Left to the builder (+3 more)

### Community 8 - "DiscordBot"
Cohesion: 0.09
Nodes (11): DiscordBot, InviteLink, Refused, DiscordWebhook, Gone, StatusMessage, DiscordBotTests, FakeRest (+3 more)

### Community 9 - "AntiAfk"
Cohesion: 0.08
Nodes (11): AntiAfk, InputSize, INPUT, KEYBDINPUT, LASTINPUTINFO, MOUSEINPUT, POINT, RECT (+3 more)

### Community 11 - "Guide"
Cohesion: 0.09
Nodes (22): Adding an account, Anti-AFK, Build from source, Choosing a server, Contents, Discord alerts and status, Discord bot: status and rejoin from your phone, Download and install (+14 more)

### Community 12 - "ServerListForm"
Cohesion: 0.08
Nodes (6): MeloBlox.UI, MeloBlox, Program, LoginForm, ServerListForm, Ui

### Community 15 - "WindowState"
Cohesion: 0.25
Nodes (8): WindowState, Disconnected, Home, InGame, Joining, Starting, Verify, VerifyFailed

## Knowledge Gaps
- **50 isolated node(s):** `InputSize`, `AllCores`, `Refused`, `InviteLink`, `StatusMessage` (+45 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 135 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **7 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `LaunchTarget`, `Store`, `Fact`, `DiscordBot`, `AntiAfk`, `ServerListForm`, `CpuLimiter`?**
  _High betweenness centrality (0.320) - this node is a cross-community bridge._
- **Are the 7 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 7 INFERRED edges - model-reasoned connections that need verification._
- **What connects `InputSize`, `AllCores`, `Refused` to the rest of the system?**
  _50 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Task` be split into smaller, more focused modules?**
  _Cohesion score 0.11524822695035461 - nodes in this community are weakly interconnected._
- **Why does `MeloBlox.Core` connect `MeloBlox.Core` to `Task`, `LaunchTarget`, `DiscordBotTests.cs`, `ServerListForm`, `MeloBlox.Tests`, `LinkParserTests`, `LinkParser.cs`?**
  _High betweenness centrality (0.072) - this node is a cross-community bridge._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.06862745098039216 - nodes in this community are weakly interconnected._
- **Why does `WindowLog` connect `Fact` to `MainForm`, `DiscordBotTests.cs`, `DiscordBot`, `ServerListForm`, `WindowState`?**
  _High betweenness centrality (0.070) - this node is a cross-community bridge._