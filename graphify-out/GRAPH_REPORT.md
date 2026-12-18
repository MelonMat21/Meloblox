# Graph Report - MeloBlox  (2026-12-18)

## Corpus Check
- 29 files · ~22,620 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 446 nodes · 1145 edges · 12 communities (11 shown, 1 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 148 edges (avg confidence: 0.89)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `2bb2f9bc`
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
- WindowState
- AntiAfk
- Guide

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 89 edges
2. `AntiAfk` - 34 edges
3. `RobloxApi` - 24 edges
4. `WindowLog` - 22 edges
5. `AppData` - 22 edges
6. `MeloBlox.Core` - 20 edges
7. `LaunchTarget` - 19 edges
8. `Store` - 17 edges
9. `InstanceTrackerTests` - 17 edges
10. `FakeHandler` - 16 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Launcher`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Launcher.cs
- `Task 6: Launching and favorites` --references--> `Favorite`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `RateLimitedException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 7: Server list window` --references--> `RateLimitedException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs

## Import Cycles
- None detected.

## Communities (12 total, 1 thin omitted)

### Community 0 - "Task"
Cohesion: 0.08
Nodes (14): Review Focus, Task 6: Launching and favorites, ChallengeRequiredException, RateLimitedException, RobloxApi, RobloxRefusedException, Reason, Status (+6 more)

### Community 1 - "MainForm"
Cohesion: 0.07
Nodes (4): TrackedInstance, MainForm, AfkAction, SelectedAccount

### Community 2 - "LaunchTarget"
Cohesion: 0.13
Nodes (7): Task 3: Roblox API, launch URI, single-instance lock, Task 4: Launch check on this PC (decision gate, user runs it), Launcher, LaunchTarget, SingletonLock, Owned, LauncherTests

### Community 3 - "MeloBlox.Core"
Cohesion: 0.06
Nodes (10): MeloBlox.Tests, MeloBlox.UI, MeloBlox, MeloBlox.Core, LinkParser, Program, Ui, LinkParserTests (+2 more)

### Community 4 - "Store"
Cohesion: 0.10
Nodes (25): File Structure, Global Constraints, MeloBlox Implementation Plan, Task 1: Solution scaffold and link parsing, Task 2: Encrypted storage, Task 5: Main window, account list, login window, Task 7: Server list window, Task 8: Final check (+17 more)

### Community 5 - "Fact"
Cohesion: 0.08
Nodes (11): Task 5b: Track each account's Roblox window, InstanceTracker, LogsDir, WindowLog, Found, NoConnection, Reason, Refused (+3 more)

### Community 6 - "MeloBlox.Tests.csproj"
Cohesion: 0.17
Nodes (10): coverlet.collector (6.0.4), Microsoft.NET.Test.Sdk (17.14.1), Microsoft.Web.WebView2 (1.0.4402.50), System.Security.Cryptography.ProtectedData (11.0.1), xunit (2.9.3), xunit.runner.visualstudio (3.1.4), net10.0-windows, Microsoft.NET.Sdk (+2 more)

### Community 7 - "MeloBlox: multi-account Roblox launcher (design)"
Cohesion: 0.17
Nodes (11): Anti-goals (failure even if it works), Approaches considered, Constraints and facts found, Goals (v1), How it works, Intent, Launch check result (2026-12-17), Left to the builder (+3 more)

### Community 8 - "WindowState"
Cohesion: 0.15
Nodes (8): WindowState, Disconnected, Home, InGame, Joining, Starting, Verify, VerifyFailed

### Community 9 - "AntiAfk"
Cohesion: 0.07
Nodes (11): AntiAfk, InputSize, INPUT, KEYBDINPUT, LASTINPUTINFO, MOUSEINPUT, POINT, RECT (+3 more)

### Community 11 - "Guide"
Cohesion: 0.10
Nodes (19): Adding an account, Anti-AFK, Build from source, Choosing a server, Contents, Download and install, End Roblox, Favorites (+11 more)

## Knowledge Gaps
- **40 isolated node(s):** `InputSize`, `Starting`, `Home`, `Joining`, `InGame` (+35 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 123 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **1 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `LaunchTarget`, `MeloBlox.Core`, `Store`, `Fact`, `AntiAfk`?**
  _High betweenness centrality (0.332) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 4 INFERRED edges - model-reasoned connections that need verification._
- **What connects `InputSize`, `Starting`, `Home` to the rest of the system?**
  _40 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Task` be split into smaller, more focused modules?**
  _Cohesion score 0.08294930875576037 - nodes in this community are weakly interconnected._
- **Why does `MeloBlox.Core` connect `MeloBlox.Core` to `Task`, `Store`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.07287784679089027 - nodes in this community are weakly interconnected._
- **Why does `WindowLog` connect `Fact` to `WindowState`, `Task`, `MeloBlox.Core`, `MainForm`?**
  _High betweenness centrality (0.077) - this node is a cross-community bridge._