# Graph Report - MeloBlox  (2026-12-17)

## Corpus Check
- 27 files · ~14,701 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 302 nodes · 746 edges · 11 communities (10 shown, 1 thin omitted)
- Extraction: 84% EXTRACTED · 16% INFERRED · 0% AMBIGUOUS · INFERRED: 122 edges (avg confidence: 0.9)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `5a0fe2d0`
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

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 63 edges
2. `RobloxApi` - 22 edges
3. `MeloBlox.Core` - 18 edges
4. `AntiAfk` - 17 edges
5. `LaunchTarget` - 16 edges
6. `Store` - 15 edges
7. `ServerListForm` - 15 edges
8. `FakeHandler` - 15 edges
9. `SingletonLock` - 14 edges
10. `AppData` - 13 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Launcher`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Launcher.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `LaunchTarget`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 6: Launching and favorites` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SingletonLock`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/SingletonLock.cs
- `Task 4: Launch check on this PC (decision gate, user runs it)` --references--> `SingletonLock`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/SingletonLock.cs

## Import Cycles
- None detected.

## Communities (11 total, 1 thin omitted)

### Community 0 - "Task"
Cohesion: 0.12
Nodes (15): Review Focus, Task 3: Roblox API, launch URI, single-instance lock, Task 7: Server list window, ServerInfo, ServerPage, ChallengeRequiredException, RateLimitedException, RobloxApi (+7 more)

### Community 1 - "MainForm"
Cohesion: 0.09
Nodes (4): TrackedInstance, LinkParser, MainForm, SelectedAccount

### Community 2 - "LaunchTarget"
Cohesion: 0.17
Nodes (4): Task 4: Launch check on this PC (decision gate, user runs it), Launcher, LaunchTarget, LauncherTests

### Community 3 - "MeloBlox.Core"
Cohesion: 0.08
Nodes (7): MeloBlox.Tests, MeloBlox.UI, MeloBlox, MeloBlox.Core, Program, LinkParserTests, Cases

### Community 4 - "Store"
Cohesion: 0.09
Nodes (20): File Structure, Global Constraints, MeloBlox Implementation Plan, Task 1: Solution scaffold and link parsing, Task 2: Encrypted storage, Task 5: Main window, account list, login window, Task 6: Launching and favorites, Task 8: Final check (+12 more)

### Community 5 - "Fact"
Cohesion: 0.19
Nodes (4): Task 5b: Track each account's Roblox window, InstanceTracker, AntiAfkTests, InstanceTrackerTests

### Community 6 - "MeloBlox.Tests.csproj"
Cohesion: 0.14
Nodes (12): coverlet.collector (6.0.4), Microsoft.NET.Test.Sdk (17.14.1), Microsoft.Web.WebView2 (1.0.4402.50), System.Security.Cryptography.ProtectedData (11.0.1), xunit (2.9.3), xunit.runner.visualstudio (3.1.4), net10.0-windows, Microsoft.NET.Sdk (+4 more)

### Community 7 - "MeloBlox: multi-account Roblox launcher (design)"
Cohesion: 0.17
Nodes (11): Anti-goals (failure even if it works), Approaches considered, Constraints and facts found, Goals (v1), How it works, Intent, Launch check result (2026-12-17), Left to the builder (+3 more)

### Community 8 - "ServerListForm"
Cohesion: 0.10
Nodes (3): LoginForm, ServerListForm, Ui

### Community 9 - "AntiAfk"
Cohesion: 0.16
Nodes (6): AntiAfk, InputSize, INPUT, KEYBDINPUT, LASTINPUTINFO, MOUSEPAD

## Knowledge Gaps
- **23 isolated node(s):** `InputSize`, `Accounts`, `Favorites`, `Status`, `Reason` (+18 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 78 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **1 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `LaunchTarget`, `MeloBlox.Core`, `Store`, `Fact`, `ServerListForm`, `AntiAfk`?**
  _High betweenness centrality (0.328) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 4 INFERRED edges - model-reasoned connections that need verification._
- **What connects `InputSize`, `Accounts`, `Favorites` to the rest of the system?**
  _23 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Task` be split into smaller, more focused modules?**
  _Cohesion score 0.12210915818686402 - nodes in this community are weakly interconnected._
- **Why does `MeloBlox.Core` connect `MeloBlox.Core` to `Task`, `Store`?**
  _High betweenness centrality (0.095) - this node is a cross-community bridge._
- **Are the 9 inferred relationships involving `RobloxApi` (e.g. with `.GetAuthenticatedUser_Parses()` and `.GetAuthTicket_401_ThrowsSessionExpired()`) actually correct?**
  _`RobloxApi` has 9 INFERRED edges - model-reasoned connections that need verification._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.08985507246376812 - nodes in this community are weakly interconnected._