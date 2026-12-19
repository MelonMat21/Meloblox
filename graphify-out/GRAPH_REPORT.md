# Graph Report - MeloBlox  (2026-12-19)

## Corpus Check
- 33 files · ~26,361 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 507 nodes · 1388 edges · 14 communities (12 shown, 2 thin omitted)
- Extraction: 86% EXTRACTED · 14% INFERRED · 0% AMBIGUOUS · INFERRED: 196 edges (avg confidence: 0.88)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `1e96eab9`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Task
- MainForm
- LaunchTarget
- MeloBlox.Core
- Store
- Fact
- MeloBlox.Tests.csproj
- MeloBlox: multi-account Roblox launcher (design)
- AntiAfk
- Guide
- ServerListForm
- CpuLimiter
- DiscordWebhook

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 100 edges
2. `AntiAfk` - 34 edges
3. `RobloxApi` - 31 edges
4. `WindowLog` - 27 edges
5. `AppData` - 26 edges
6. `MeloBlox.Core` - 24 edges
7. `DiscordWebhook` - 24 edges
8. `InstanceTrackerTests` - 20 edges
9. `LaunchTarget` - 19 edges
10. `Store` - 19 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Launcher`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Launcher.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `LaunchTarget`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 6: Launching and favorites` --references--> `Favorite`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 7: Server list window` --references--> `RateLimitedException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SingletonLock`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/SingletonLock.cs

## Import Cycles
- None detected.

## Communities (14 total, 2 thin omitted)

### Community 0 - "Task"
Cohesion: 0.10
Nodes (13): Review Focus, Task 3: Roblox API, launch URI, single-instance lock, Task 6: Launching and favorites, ChallengeRequiredException, RateLimitedException, RobloxApi, RobloxRefusedException, Reason (+5 more)

### Community 1 - "MainForm"
Cohesion: 0.07
Nodes (6): TrackedInstance, Favorite, LaunchTarget, MainForm, AfkAction, SelectedAccount

### Community 2 - "LaunchTarget"
Cohesion: 0.09
Nodes (12): WindowState, Disconnected, Home, InGame, Joining, Starting, Verify, VerifyFailed (+4 more)

### Community 3 - "MeloBlox.Core"
Cohesion: 0.08
Nodes (7): MeloBlox.Tests, MeloBlox.Core, LinkParser, CpuLimiterTests, LinkParserTests, Cases, WindowHiderTests

### Community 4 - "Store"
Cohesion: 0.07
Nodes (29): File Structure, Global Constraints, MeloBlox Implementation Plan, Task 1: Solution scaffold and link parsing, Task 2: Encrypted storage, Task 4: Launch check on this PC (decision gate, user runs it), Task 5: Main window, account list, login window, Task 7: Server list window (+21 more)

### Community 5 - "Fact"
Cohesion: 0.08
Nodes (12): Task 5b: Track each account's Roblox window, InstanceTracker, LogsDir, WindowLog, CurrentPlace, Found, NoConnection, Reason (+4 more)

### Community 6 - "MeloBlox.Tests.csproj"
Cohesion: 0.17
Nodes (10): coverlet.collector (6.0.4), Microsoft.NET.Test.Sdk (17.14.1), Microsoft.Web.WebView2 (1.0.4402.50), System.Security.Cryptography.ProtectedData (11.0.1), xunit (2.9.3), xunit.runner.visualstudio (3.1.4), net10.0-windows, Microsoft.NET.Sdk (+2 more)

### Community 7 - "MeloBlox: multi-account Roblox launcher (design)"
Cohesion: 0.17
Nodes (11): Anti-goals (failure even if it works), Approaches considered, Constraints and facts found, Goals (v1), How it works, Intent, Launch check result (2026-12-17), Left to the builder (+3 more)

### Community 9 - "AntiAfk"
Cohesion: 0.07
Nodes (11): AntiAfk, InputSize, INPUT, KEYBDINPUT, LASTINPUTINFO, MOUSEINPUT, POINT, RECT (+3 more)

### Community 11 - "Guide"
Cohesion: 0.09
Nodes (21): Adding an account, Anti-AFK, Build from source, Choosing a server, Contents, Discord alerts and status, Download and install, End Roblox (+13 more)

### Community 12 - "ServerListForm"
Cohesion: 0.09
Nodes (6): MeloBlox.UI, MeloBlox, Program, LoginForm, ServerListForm, Ui

### Community 14 - "DiscordWebhook"
Cohesion: 0.24
Nodes (6): DiscordWebhook, Gone, StatusMessage, DiscordWebhookTests, FakeDiscord, Got

## Knowledge Gaps
- **47 isolated node(s):** `InputSize`, `AllCores`, `StatusMessage`, `Gone`, `Starting` (+42 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 127 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `LaunchTarget`, `MeloBlox.Core`, `Store`, `Fact`, `AntiAfk`, `ServerListForm`, `CpuLimiter`, `DiscordWebhook`?**
  _High betweenness centrality (0.325) - this node is a cross-community bridge._
- **Are the 6 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 6 INFERRED edges - model-reasoned connections that need verification._
- **What connects `InputSize`, `AllCores`, `StatusMessage` to the rest of the system?**
  _47 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Task` be split into smaller, more focused modules?**
  _Cohesion score 0.10338983050847457 - nodes in this community are weakly interconnected._
- **Why does `WindowLog` connect `Fact` to `Task`, `MainForm`, `LaunchTarget`, `MeloBlox.Core`, `AntiAfk`, `ServerListForm`, `DiscordWebhook`?**
  _High betweenness centrality (0.077) - this node is a cross-community bridge._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.07063063063063063 - nodes in this community are weakly interconnected._
- **Why does `MeloBlox.Core` connect `MeloBlox.Core` to `Task`, `LaunchTarget`, `Store`, `ServerListForm`?**
  _High betweenness centrality (0.072) - this node is a cross-community bridge._