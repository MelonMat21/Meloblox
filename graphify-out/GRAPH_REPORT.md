# Graph Report - MeloBlox  (2026-12-18)

## Corpus Check
- 31 files · ~21,995 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 438 nodes · 1110 edges · 13 communities (11 shown, 2 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 142 edges (avg confidence: 0.9)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `b7759a7a`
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
- .Pids

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 83 edges
2. `AntiAfk` - 34 edges
3. `RobloxApi` - 24 edges
4. `WindowLog` - 22 edges
5. `MeloBlox.Core` - 21 edges
6. `LaunchTarget` - 17 edges
7. `InstanceTrackerTests` - 17 edges
8. `Store` - 16 edges
9. `FakeHandler` - 16 edges
10. `WindowHider` - 15 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Launcher`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Launcher.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `LaunchTarget`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 6: Launching and favorites` --references--> `Favorite`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SingletonLock`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/SingletonLock.cs
- `Task 5: Main window, account list, login window` --references--> `LoginForm`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/UI/LoginForm.cs

## Import Cycles
- None detected.

## Communities (13 total, 2 thin omitted)

### Community 0 - "Task"
Cohesion: 0.12
Nodes (16): Review Focus, Task 3: Roblox API, launch URI, single-instance lock, Task 6: Launching and favorites, Task 7: Server list window, ServerInfo, ServerPage, ChallengeRequiredException, RateLimitedException (+8 more)

### Community 1 - "MainForm"
Cohesion: 0.07
Nodes (5): TrackedInstance, LinkParser, MainForm, AfkAction, SelectedAccount

### Community 2 - "LaunchTarget"
Cohesion: 0.09
Nodes (11): WindowState, Disconnected, Home, InGame, Joining, Starting, Verify, VerifyFailed (+3 more)

### Community 3 - "MeloBlox.Core"
Cohesion: 0.08
Nodes (5): MeloBlox.Tests, MeloBlox.Core, LinkParserTests, Cases, WindowHiderTests

### Community 4 - "Store"
Cohesion: 0.10
Nodes (20): File Structure, Global Constraints, MeloBlox Implementation Plan, Task 1: Solution scaffold and link parsing, Task 2: Encrypted storage, Task 4: Launch check on this PC (decision gate, user runs it), Task 5: Main window, account list, login window, Task 8: Final check (+12 more)

### Community 5 - "Fact"
Cohesion: 0.09
Nodes (11): Task 5b: Track each account's Roblox window, InstanceTracker, LogsDir, WindowLog, Found, NoConnection, Reason, Refused (+3 more)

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
Cohesion: 0.08
Nodes (9): AntiAfk, InputSize, INPUT, KEYBDINPUT, LASTINPUTINFO, MOUSEINPUT, POINT, RECT (+1 more)

### Community 11 - "Guide"
Cohesion: 0.10
Nodes (19): Adding an account, Anti-AFK, Build from source, Choosing a server, Contents, Download and install, End Roblox, Favorites (+11 more)

## Knowledge Gaps
- **37 isolated node(s):** `InputSize`, `Starting`, `Home`, `Joining`, `InGame` (+32 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 120 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **2 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `LaunchTarget`, `MeloBlox.Core`, `Store`, `Fact`, `ServerListForm`, `AntiAfk`?**
  _High betweenness centrality (0.320) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 4 INFERRED edges - model-reasoned connections that need verification._
- **What connects `InputSize`, `Starting`, `Home` to the rest of the system?**
  _37 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Task` be split into smaller, more focused modules?**
  _Cohesion score 0.11836734693877551 - nodes in this community are weakly interconnected._
- **Why does `MeloBlox.Core` connect `MeloBlox.Core` to `Task`, `ServerListForm`, `Store`?**
  _High betweenness centrality (0.084) - this node is a cross-community bridge._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.07341269841269842 - nodes in this community are weakly interconnected._
- **Why does `WindowLog` connect `Fact` to `Task`, `MainForm`, `LaunchTarget`, `MeloBlox.Core`?**
  _High betweenness centrality (0.078) - this node is a cross-community bridge._