# Graph Report - MeloBlox  (2026-12-17)

## Corpus Check
- 22 files · ~8,220 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1 file(s) not represented in the graph (top: (none) 1)

## Summary
- 224 nodes · 528 edges · 9 communities
- Extraction: 79% EXTRACTED · 21% INFERRED · 0% AMBIGUOUS · INFERRED: 111 edges (avg confidence: 0.91)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `622ea1f1`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Task
- MainForm
- Task 3: Roblox API, launch URI, single-instance lock
- MeloBlox.Core
- Store
- Fact
- MeloBlox.Tests.csproj
- MeloBlox: multi-account Roblox launcher (design)
- LoginForm

## God Nodes (most connected - your core abstractions)
1. `MainForm` - 46 edges
2. `RobloxApi` - 18 edges
3. `MeloBlox.Core` - 15 edges
4. `Store` - 15 edges
5. `LaunchTarget` - 13 edges
6. `AppData` - 13 edges
7. `SingletonLock` - 13 edges
8. `FakeHandler` - 13 edges
9. `Task 3: Roblox API, launch URI, single-instance lock` - 13 edges
10. `Task 5: Main window, account list, login window` - 11 edges

## Surprising Connections (you probably didn't know these)
- `Task 6: Launching and favorites` --references--> `Favorite`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/Models.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 6: Launching and favorites` --references--> `SessionExpiredException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 3: Roblox API, launch URI, single-instance lock` --references--> `RateLimitedException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs
- `Task 7: Server list window` --references--> `RateLimitedException`  [INFERRED]
  docs/superpowers/plans/2026-12-17-meloblox.md → src/MeloBlox/Core/RobloxApi.cs

## Import Cycles
- None detected.

## Communities (9 total, 0 thin omitted)

### Community 0 - "Task"
Cohesion: 0.15
Nodes (8): Review Focus, Task 7: Server list window, ServerInfo, ServerPage, RobloxApi, FakeHandler, Requests, RobloxApiTests

### Community 1 - "MainForm"
Cohesion: 0.10
Nodes (4): TrackedInstance, LinkParser, MainForm, SelectedAccount

### Community 2 - "Task 3: Roblox API, launch URI, single-instance lock"
Cohesion: 0.10
Nodes (15): File Structure, Global Constraints, MeloBlox Implementation Plan, Task 1: Solution scaffold and link parsing, Task 3: Roblox API, launch URI, single-instance lock, Task 4: Launch check on this PC (decision gate, user runs it), Task 6: Launching and favorites, Task 8: Final check (+7 more)

### Community 3 - "MeloBlox.Core"
Cohesion: 0.11
Nodes (4): MeloBlox.Tests, MeloBlox.Core, RateLimitedException, SessionExpiredException

### Community 4 - "Store"
Cohesion: 0.16
Nodes (12): Task 2: Encrypted storage, Task 5: Main window, account list, login window, Account, AppData, Accounts, Favorites, Favorite, Store (+4 more)

### Community 5 - "Fact"
Cohesion: 0.26
Nodes (3): Task 5b: Track each account's Roblox window, InstanceTracker, InstanceTrackerTests

### Community 6 - "MeloBlox.Tests.csproj"
Cohesion: 0.14
Nodes (12): coverlet.collector (6.0.4), Microsoft.NET.Test.Sdk (17.14.1), Microsoft.Web.WebView2 (1.0.4402.50), System.Security.Cryptography.ProtectedData (11.0.1), xunit (2.9.3), xunit.runner.visualstudio (3.1.4), net10.0-windows, Microsoft.NET.Sdk (+4 more)

### Community 7 - "MeloBlox: multi-account Roblox launcher (design)"
Cohesion: 0.18
Nodes (10): Anti-goals (failure even if it works), Approaches considered, Constraints and facts found, Goals (v1), How it works, Intent, Left to the builder, MeloBlox: multi-account Roblox launcher (design) (+2 more)

### Community 8 - "LoginForm"
Cohesion: 0.15
Nodes (4): MeloBlox.UI, MeloBlox, Program, LoginForm

## Knowledge Gaps
- **20 isolated node(s):** `Accounts`, `Favorites`, `Owned`, `DefaultPath`, `net10.0-windows` (+15 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 70 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `MainForm` connect `MainForm` to `Task`, `Task 3: Roblox API, launch URI, single-instance lock`, `MeloBlox.Core`, `Store`, `Fact`, `LoginForm`?**
  _High betweenness centrality (0.290) - this node is a cross-community bridge._
- **Are the 4 inferred relationships involving `MainForm` (e.g. with `Task 5: Main window, account list, login window` and `Task 5b: Track each account's Roblox window`) actually correct?**
  _`MainForm` has 4 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Accounts`, `Favorites`, `Owned` to the rest of the system?**
  _20 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `MainForm` be split into smaller, more focused modules?**
  _Cohesion score 0.09851551956815115 - nodes in this community are weakly interconnected._
- **Why does `MeloBlox.Core` connect `MeloBlox.Core` to `LoginForm`, `Task 3: Roblox API, launch URI, single-instance lock`, `Store`?**
  _High betweenness centrality (0.089) - this node is a cross-community bridge._
- **Are the 7 inferred relationships involving `RobloxApi` (e.g. with `.GetAuthenticatedUser_Parses()` and `.GetAuthTicket_401_ThrowsSessionExpired()`) actually correct?**
  _`RobloxApi` has 7 INFERRED edges - model-reasoned connections that need verification._
- **Should `Task 3: Roblox API, launch URI, single-instance lock` be split into smaller, more focused modules?**
  _Cohesion score 0.0962566844919786 - nodes in this community are weakly interconnected._