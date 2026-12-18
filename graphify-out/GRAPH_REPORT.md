# Graph Report - MeloBlox  (2026-12-18)

## Corpus Check
- 28 files · ~18,602 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 365 nodes · 909 edges · 12 communities (11 shown, 1 thin omitted)
- Extraction: 85% EXTRACTED · 15% INFERRED · 0% AMBIGUOUS · INFERRED: 133 edges (avg confidence: 0.9)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `cc72c244`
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
- ServerListForm
- AntiAfk
- Guide

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 71 edges
2. `AntiAfk` - 32 edges
3. `RobloxApi` - 24 edges
4. `MeloBlox.Core` - 18 edges
5. `LaunchTarget` - 17 edges
6. `Store` - 16 edges
7. `FakeHandler` - 16 edges
8. `ServerListForm` - 15 edges
9. `AppData` - 14 edges
10. `SingletonLock` - 14 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Launcher`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Launcher.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 6: Launching and favorites` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `RateLimitedException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 5: Main window, account list, login window` --references--> `SingletonLock`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/SingletonLock.cs

## Import Cycles
- None detected.

## Communities (12 total, 1 thin omitted)

### Community 0 - "Task"
Cohesion: 0.12
Nodes (14): Review Focus, Task 7: Server list window, ServerInfo, ServerPage, ChallengeRequiredException, RateLimitedException, RobloxApi, RobloxRefusedException (+6 more)

### Community 1 - "MainForm"
Cohesion: 0.09
Nodes (5): TrackedInstance, LinkParser, MainForm, AfkAction, SelectedAccount

### Community 2 - "LaunchTarget"
Cohesion: 0.12
Nodes (7): Task 3: Roblox API, launch URI, single-instance lock, Task 4: Launch check on this PC (decision gate, user runs it), Launcher, LaunchTarget, SingletonLock, Owned, LauncherTests

### Community 3 - "MeloBlox.Core"
Cohesion: 0.09
Nodes (4): MeloBlox.Tests, MeloBlox.Core, LinkParserTests, Cases

### Community 4 - "Store"
Cohesion: 0.13
Nodes (18): File Structure, Global Constraints, MeloBlox Implementation Plan, Task 1: Solution scaffold and link parsing, Task 2: Encrypted storage, Task 5: Main window, account list, login window, Task 6: Launching and favorites, Task 8: Final check (+10 more)

### Community 5 - "Fact"
Cohesion: 0.11
Nodes (6): Task 5b: Track each account's Roblox window, InstanceTracker, LogsDir, JoinLog, AntiAfkTests, InstanceTrackerTests

### Community 6 - "MeloBlox.Tests.csproj"
Cohesion: 0.14
Nodes (12): coverlet.collector (6.0.4), Microsoft.NET.Test.Sdk (17.14.1), Microsoft.Web.WebView2 (1.0.4402.50), System.Security.Cryptography.ProtectedData (11.0.1), xunit (2.9.3), xunit.runner.visualstudio (3.1.4), net10.0-windows, Microsoft.NET.Sdk (+4 more)

### Community 7 - "MeloBlox: multi-account Roblox launcher (design)"
Cohesion: 0.17
Nodes (11): Anti-goals (failure even if it works), Approaches considered, Constraints and facts found, Goals (v1), How it works, Intent, Launch check result (2026-12-17), Left to the builder (+3 more)

### Community 8 - "ServerListForm"
Cohesion: 0.08
Nodes (6): MeloBlox.UI, MeloBlox, Program, LoginForm, ServerListForm, Ui

### Community 9 - "AntiAfk"
Cohesion: 0.11
Nodes (8): AntiAfk, InputSize, INPUT, KEYBDINPUT, LASTINPUTINFO, MOUSEINPUT, POINT, RECT

### Community 11 - "Guide"
Cohesion: 0.11
Nodes (18): Adding an account, Anti-AFK, Build from source, Choosing a server, Contents, Download and install, End Roblox, Favorites (+10 more)

## Knowledge Gaps
- **25 isolated node(s):** `InputSize`, `LogsDir`, `Accounts`, `Favorites`, `Status` (+20 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 102 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **1 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `LaunchTarget`, `MeloBlox.Core`, `Store`, `Fact`, `ServerListForm`, `AntiAfk`?**
  _High betweenness centrality (0.304) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 4 INFERRED edges - model-reasoned connections that need verification._
- **What connects `InputSize`, `LogsDir`, `Accounts` to the rest of the system?**
  _25 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Task` be split into smaller, more focused modules?**
  _Cohesion score 0.12056737588652482 - nodes in this community are weakly interconnected._
- **Why does `AntiAfk` connect `AntiAfk` to `LaunchTarget`, `MeloBlox.Core`, `Fact`?**
  _High betweenness centrality (0.081) - this node is a cross-community bridge._
- **Are the 10 inferred relationships involving `RobloxApi` (e.g. with `.GetAuthenticatedUser_Parses()` and `.GetAuthTicket_401_ThrowsSessionExpired()`) actually correct?**
  _`RobloxApi` has 10 INFERRED edges - model-reasoned connections that need verification._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.08672699849170437 - nodes in this community are weakly interconnected._