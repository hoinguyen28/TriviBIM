# trivibim

Open-source (Apache-2.0) MCP gateway that lets Claude Code (and any MCP-capable client) drive Autodesk Revit 2022–2027.

The repository has three product areas:

| Area | Location | Stack |
|---|---|---|
| MCP gateway | `src/server`, `src/shared` | C# |
| Revit add-in tools for users | `src/addin` (compiled into every plugin shell) | C# |
| IFC web viewer and optional server | `src/ifc-web` (own `BimPlatform.sln`) | React/Vite viewer, ASP.NET Core server |

## Architecture

The MCP gateway and the Revit add-in are C# only, one plugin shell per Revit 2022–2027. JavaScript/TypeScript is used only in `src/ifc-web/BimPlatform.Viewer`.

```
MCP client (Claude Code / Cursor / Cline / …) → stdio → C# MCP Server (.NET 10 Console App) → TCP or Named Pipe → per-version C# plugin shell → Revit 2022–2027 API
```

Two processes:
- **TriviBIM.Server.exe** — MCP Server, runs as separate process, stdio transport (ModelContextProtocol NuGet)
- **TriviBIM.Plugin.dll** — Revit addin, loads inside Revit.exe, TCP listener (Revit 2022–2024) or Named Pipe (Revit 2025–2027) + ExternalEvent marshalling. Each Revit version gets its own shell DLL compiled from the same `src/shared/` source glob.

Communication: newline-delimited JSON (NDJSON). Discovery files written per Revit instance in `%LOCALAPPDATA%\Hoi\TriviBIM\`:
- `revit-<year>-<pid>.json` — per-instance descriptor (schema 3) for every instance, plus the legacy `revit-<year>.json` for older servers
- `revit-2022.json` / `revit-2023.json` / `revit-2024.json` — legacy per-year files: TCP transport (port OS-assigned) + auth token + PID
- `revit-2025.json` / `revit-2026.json` / `revit-2027.json` — legacy per-year files: Named Pipe transport + auth token + PID

Discovery file format (`schema_version=3`):
```json
{
  "schema_version": 3,
  "host_app": "revit",
  "host_year": 2024,
  "revit_year": 2024,
  "target_id": "revit-2024-67890",
  "pid": 67890,
  "process_start_utc": "2026-10-06T08:00:00.000Z",
  "transport": "tcp",
  "port": 49891,
  "pipe_name": null,
  "auth_token": "...",
  "capabilities": ["tool_catalog", "controlled_failures_v1", "dialog_answers_v2"]
}
```

`window_title` is not in the descriptor — the server reads it live from the process. The server binds to exactly one instance by scanning these files (skipping any whose `pid` is dead, deduplicating per-instance vs legacy by pid). Use `--target 2022` / `pid:<n>` / `id:revit-<year>-<pid>` (4-digit calendar year, NOT legacy R-codes) to pin a specific instance when multiple Revits run. Agents should call `revit_list_available_targets` to enumerate live instances and `revit_get_current_target` to inspect the pinned target rather than guessing version strings — `revit_switch_target` hard-fails with an educational error if passed an R-code like `R24`.

Other per-user data under the same root:
- `failures\ledger.db` — local failure ledger (operations, incidents, user decisions). Never delete it to clear state; the user's Issues → Reset backs it up to `failures\backups\` before emptying it (the newest five backups are kept). Open it read-only when inspecting.
- `catalog\revit-<year>.json` — dialog and failure catalogue the add-in builds at run time from the Revit installed on that machine. It contains Autodesk text: never commit it, package it, or copy its text into tests or docs.

## Project Structure

```
src/
├── TriviBIM.sln         # Solution (Server + 6 plugin shells)
│
├── server/                   # MCP Server (Console App, .NET 10)
│   ├── TriviBIM.Server.csproj
│   ├── Program*.cs           # Host startup, server options/instructions, toolset registration (partial class)
│   ├── ToolGateway*.cs       # SendToRevit / CallAsync + transport client to plugin shells
│   └── Tools/                # One file per toolset class (QueryTools, CreateTools, MetaTools, …)
│
├── shared/                   # Source shared by all plugin shells (glob-included)
│   ├── Handlers/             # Command files grouped by domain; namespaces remain TriviBIM.Plugin.Handlers
│   ├── Commands/             # Ribbon button commands
│   ├── Config/               # Configuration loaders
│   ├── Infrastructure/       # shared Revit/schema/file/permission helpers
│   │   ├── Execution/        # dispatch, ExternalEvent and request lifecycle
│   │   ├── Responses/        # response guards, paging, compaction and spill
│   │   ├── ChangeTracking/   # change capture, model identity and history transfer
│   │   ├── Scripting/        # send_code compile host, script contracts and identity
│   │   └── UI/               # runtime glue for the History, Issues and Settings windows
│   ├── Documents/            # Checkpoints and backup-file handling
│   ├── Presentation/         # History, Issues, Settings and Toast UI
│   ├── Ribbon/               # Ribbon helpers
│   ├── Failures/             # Controlled failures: warning/dialog capture, policy, local ledger, Revit message catalogue
│   ├── Transport/            # TcpTransportServer, PipeTransportServer, ITransportServer
│   ├── Logging/              # McpLogger
│   ├── Security/             # AuthToken, SecretMasker
│   ├── Survey/               # Change-impact survey engine
│   ├── Lint/                 # Firm profiles, view-naming analysis
│   ├── Localization/         # UI strings for every locale (completeness is tested)
│   ├── ToolCatalog/          # Tool catalogue models shared with the server
│   ├── Update/               # Update check and notices
│   ├── ToolBaker/            # Self-evolution engine (list_baked_tools, run_baked_tool, adaptive suggestions)
│   ├── Reports/              # Agent reports: parser, store, change buffer, click navigation, Reports window
│   └── Views/                # HistoryWindow, History → Issues
│
├── addin/                    # Ribbon tools for Revit users, namespace TriviBIM.Addin; .cs and .xaml glob-included like shared/
│
├── ifc-web/                  # IFC viewer + optional server; not part of TriviBIM.sln
│   ├── BimPlatform.sln
│   ├── BimPlatform.Viewer/   # React + Vite; opens local files in the browser
│   ├── BimPlatform.API/      # ASP.NET Core: accounts, upload; serves the built viewer
│   ├── BimPlatform.Application/ Domain/ Infrastructure/   # MediatR, entities, EF Core + xBIM
│   └── BimPlatform.Tests/
│
├── plugin-r22/               # Revit 2022 shell (.NET 4.8, TCP)
├── plugin-r23/               # Revit 2023 shell (.NET 4.8, TCP)
├── plugin-r24/               # Revit 2024 shell (.NET 4.8, TCP)
├── plugin-r25/               # Revit 2025 shell (.NET 8 target; 2025.5 runs it on .NET 10), Named Pipe
├── plugin-r26/               # Revit 2026 shell (.NET 8 target; 2026.5 runs it on .NET 10), Named Pipe
└── plugin-r27/               # Revit 2027 shell (.NET 10, Named Pipe)
```

## Build & Deploy

```bash
# Build everything (Server + all 6 plugin shells).
# Revit MUST be closed first — the build auto-deploys plugin DLLs into
# %APPDATA%\Autodesk\Revit\Addins\20XX\TriviBIM\ which Revit would otherwise lock.
dotnet build src/TriviBIM.sln -c Debug

# If TriviBIM.Server.exe is locked by an active MCP client session,
# disconnect the client first — do NOT taskkill it blindly.

# Build one shell without deploying (Revit may stay open). In Git Bash use -p:, not /p:.
dotnet build src/plugin-r24/TriviBIM.Plugin.R24.csproj -c Release -p:TriviBIMSkipDeploy=true
```

Each shell auto-deploys to `%APPDATA%\Autodesk\Revit\Addins\<year>\TriviBIM\` for its target year, plus a matching `TriviBIM.R<nn>.addin` manifest at the parent level.
MCP Server runs from `src/server/bin/Debug/net10.0/TriviBIM.Server.exe`.

### IFC web

```bash
# Viewer (local files need no server: open /#/local-viewer)
cd src/ifc-web/BimPlatform.Viewer && npm ci && npm run dev      # http://localhost:5173
npm run build                                                   # output: BimPlatform.API/wwwroot/viewer
npm run build:static                                            # output: dist/, local files only, any static host
npm run typecheck && npm test

# Optional server (PostgreSQL required)
dotnet build src/ifc-web/BimPlatform.sln
dotnet run --project src/ifc-web/BimPlatform.API                # http://localhost:5251
```

`appsettings*.json` keep `ConnectionStrings:DefaultConnection` and `Storage:BasePath` empty. Set them with `dotnet user-secrets --project src/ifc-web/BimPlatform.API set <key> <value>`; never commit real values. The first administrator comes from `dotnet run --project src/ifc-web/BimPlatform.API -- create-admin --username <name>`, which asks for the password. `Storage:MaxUploadBytes` limits one IFC file (default 500,000,000). Never commit project IFC files.

## Code Architecture (main rule)

Applies to all new code in every area: add-in, gateway, server, web. Decide the structure before writing the first line; never pile a feature into a few large files.

- One folder per feature, with layers in subfolders. Namespaces follow folders. One type per file, file name = type name.
- Dependencies point one way: entry point → ViewModel → service interface → service → models. A lower layer never knows the one above.
- The entry point (command, controller, page) is thin: it wires objects and returns a result, with no logic.
- Rules and calculations stay free of Revit, WPF, HTTP and database types so they can be unit tested.
- A `switch` on the same kind must not appear in several places: write one class per kind behind an interface (example: `INumberingTarget`).
- Use `Common/` only for code that at least two features need or that is clearly generic. Look there and in `src/shared` before writing a helper.
- Do not create empty layers: add a subfolder only when it has a real file.
- When touching old code that breaks these rules, follow them for the new part and tell the user; do not refactor the rest unasked.

Add-in tool layout (`src/addin/Tools/Numbering` is the reference):

```
src/addin/
├── AddinRibbon.cs            # Buttons only
├── Common/                   # Shared by several tools
└── Tools/<Tool>/
    ├── <Tool>Cmd.cs          # IExternalCommand: build service, ViewModel, View; show
    ├── IServices/            # Interfaces the ViewModel depends on
    ├── Models/               # Plain data, no Revit types
    ├── Services/             # Revit reads and transactions; pure algorithms in their own classes
    ├── ViewModels/           # State and commands; no Revit API calls
    ├── Views/                # XAML; code-behind only for what XAML cannot do
    └── Utils/                # Helpers of this tool only
```

Server features follow the existing projects: controller → MediatR handler (`Application`) → repository or service (`Infrastructure`). Web features: API client → hook → component, not one large page.

## Revit API First (main rule)

Anything the Revit API can do is written directly with the Revit API, not through a third-party library.

- Do not add wrapper or helper libraries for Revit: `Nice3point.Revit.Extensions`, `Nice3point.Revit.Toolkit`, Revit.Async, ricaun packages and similar. They break between Revit years and package versions.
- Look for the built-in API before writing a helper (`UnitUtils`, `NamingUtils`, `FilteredElementCollector` filters, `ExternalEvent`, …). If a short form is still wanted, write a small extension method in `src/addin/Common` or `src/shared/Infrastructure`.
- Year differences go through `REVIT*` constants and `RevitCompat`, not a library.
- `Nice3point.Revit.Api.RevitAPI` and `RevitAPIUI` are the only exception: they hold Autodesk's own API assemblies, are used at compile time only (`PrivateAssets="all"`) and are not shipped. They let CI and machines without that Revit year build all six shells.
- A new NuGet package for something the Revit API or .NET does not cover needs the owner's approval first.

## Long Sessions (main rule)

- Save work in progress to `.claude/session-progress.md` before the context reaches 70% of the auto-compact window: what is done, what is in progress and where it stopped, next steps, decisions, running agents. Then go on working; do not stop to report the save.
- Compaction runs automatically at 70%. Afterwards read that file and continue the unfinished work without waiting, unless it was already waiting for the user's decision.

## Key Patterns

### Threading
- TCP listener / Named Pipe listener on background thread
- ConcurrentQueue<PendingRequest> with per-request TaskCompletionSource
- ExternalEvent.Raise() marshals to Revit UI thread
- One live command per ExternalEvent (re-Raise if the queue still has work); skip completed TCS (timeout/cancel)
- Wire responses: agent-visible warning from 64 KiB, strong warning above 256 KiB; past the ~700 KiB enforcement budget (compact bytes; headroom below the 1 MiB delivered ceiling) reads reject with command-specific scope hints and completed mutations return compact `success=true` summaries. Eight approved bulk tools support `output=inline|file` to `%LOCALAPPDATA%\Hoi\TriviBIM\spill\`; `send_code` and oversized `run_baked_tool` output auto-spill. Spill files are local same-machine artifacts, kept 36h by default (`--spill-retention-hours`, `TRIVIBIM_SPILL_RETENTION_HOURS`, `spillRetentionHours`; an invalid value uses 36). Age is the only reason to delete one: no file-count cap removes a file younger than the retention time.
- Shutdown: cancel all pending TCS, stop transport, dispose ExternalEvent

### Commands
- IRevitCommand interface: Name, Description, Execute(UIApplication, paramsJson) → CommandResult
- Explicit dictionary registration in CommandDispatcher (`Register(new …Handler())`), not reflection
- Each handler = 1 file in `Handlers/<Domain>/`; keep namespace `TriviBIM.Plugin.Handlers`. The solution-level `Shared source` folder displays the same physical source files.
- All return DTOs (anonymous objects) — NEVER serialize Revit API objects directly
- Unit conversion: Revit internal (feet) → mm using SpecTypeId/ForgeTypeId

### MCP Tools
- The bare binary registers the default toolsets (`query,create,view,meta`); `--toolsets all` gives the full surface, including the bake suggestion tools (adaptive bake only turns on their opt-in usage recording). `install.ps1` seeds `trivibim.config.json` with `toolsets=all` so installed machines get the full surface. Tool counts are not repeated here: the source of truth is `tests/TriviBIM.Tests/Golden/tools-list*.json`, and the README and CHANGELOG quote them (checked by `ToolCountDocumentationTests`). ALL MCP-facing names prefixed `revit_` (e.g. `revit_create_grid`). Server↔plugin wire command names stay unprefixed and unchanged.
- Tools live in `[McpServerToolType, Toolset("<name>")]` classes grouped by domain (query, create, modify, delete, view, export, annotation, mep, schedule, sheets, materials, geometry, rooms, links, structural, lint, toolbaker, meta, documents, families, graphics, organization, parameters, workflows), one file each in `src/server/Tools/`. Each tool = `[McpServerTool]` static method with param docs + examples. A shell whose arguments are plain values is `=> await ToolGateway.CallAsync("<wire_command>", new { ... })`; a shell that parses or normalizes input uses `ToolGateway.CallWithParamsAsync("<wire_command>", () => { ...; return new { ... }; })` so the parsing runs inside the helper's `try` and bad input still returns `Error: ...` text. Read-only and timeout guards stay as statements before the call. New classes must also be added to `Program.ResolveRegisteredToolTypes` (`Program.ToolRegistration.cs`).
- Progressive disclosure (A3): default toolsets are `query,create,view,meta`. `--toolsets all` (or an explicit CSV) and `--read-only` gate the rest. `structural` is write-capable and **off** unless requested. `--read-only` filters individual tools by their document/file effects, including read tools within otherwise write-capable toolsets, and removes arbitrary code and baked-tool execution.
- Tool Search: the server `instructions` field is populated at startup (keyword-dense) so MCP clients can discover the surface.
- `revit_batch_execute` (A6): TransactionGroup-wrapped multi-command call, max 20 sub-commands. Caller timeout is separate from native execution: retain the operation ID and query status before retrying; a started request can complete later.

### Controlled failures (warnings and dialogs)
- Warnings, errors and dialogs raised during an MCP call are handled in `src/shared/Failures/`. By default an unapproved warning or error rolls the current change back, records an incident in the local ledger and returns `_failure` / `_operation` receipts. Historical Issues and uncertainty remain review evidence, not a persistent write gate; current-operation, live reservation, capture/storage and native-action checks still apply. Details: [docs/controlled-failures.md](docs/controlled-failures.md).
- Never add code that dismisses Revit dialogs or deletes warnings just so a call passes. Complete warnings may be acknowledged only after durable recording under the owner's explicit `accept-and-log` warning policy, matching model-specific rules/grants, or when matched as pre-existing model warnings (same definition and same elements or a subset from the pre-write snapshot, recorded as `observed` / `pre_existing_warnings`). Error, corruption and incomplete capture still roll back. Warning policy does not authorize answering native dialogs; those need their separate supported UI decisions, otherwise they stay with the user. A TaskDialog can also use a permitted answer explicitly declared before the write through `revit_set_dialog_answers`; the add-in records authorization before applying it and reports the native outcome. User rules/grants take priority; undeclared or denied choices stay with the user. See `docs/dialog-answer-policy.md`.
- A call that waits on a dialog or outlives its timeout returns a pending receipt with an `operationId` (`waiting_for_user`, `timed_out_running`). The result arrives later through `revit_get_operation_status` (its `waitSeconds` waits on the server) or once as `_previousOperation`. Never resend the request unchanged.
- Dialogs and warnings from the user's own work in Revit stay as Revit shows them; the add-in only notes them and reports them once (`_userDialogs`).
- Non-read commands require a matching gateway and add-in (`controlled_failures_v1`); update both together.

## Revit 2022 Specifics

- .NET Framework 4.8
- ElementId: use `.IntegerValue` (int 32-bit)
- Floor creation: `doc.Create.NewFloor()` (deprecated but only option in Revit 2022)
- Ceiling: `Ceiling.Create()` (available since Revit 2022)
- Parameter types: ForgeTypeId via `GetDataType()` / `SpecTypeId`
- Unit detection: `SpecTypeId.Length`, `SpecTypeId.PipeSize`, etc.
- Newtonsoft.Json 13.0.3 (Revit ships 12.x — binding redirect handles it)
- Roslyn: Microsoft.CodeAnalysis.CSharp 4.13.0 (4.14+ needs System.Collections.Immutable 9.0, which the .NET 8 hosts of Revit 2025/2026 do not provide), use AppDomain.GetAssemblies() for refs

## Multi-Version Architecture

- MCP Server: one process, NOT affected by Revit version
- Plugin: one thin shell per Revit year (`src/plugin-rXX/`), all compiling the same `src/shared/**` source glob
- Target frameworks: Revit 2022/2023/2024 = .NET 4.8; 2025/2026 = .NET 8 (`net8.0-windows7.0`); 2027 = .NET 10 (`net10.0-windows7.0`)
- Transport: TCP for Revit 2022–2024, Named Pipe for Revit 2025–2027 (`ITransportServer` abstraction in `src/shared/Transport/`)
- API version differences use the shell's compile-time `REVIT*` constants (including year-specific overloads such as `REVIT2026`) and the `RevitCompat` helper in `src/shared/Infrastructure/`; do not infer API support from runtime display strings
- Revit 2026+: `ElementId.IntegerValue` removed → use `.Value` or `RevitCompat.GetId()`
- Revit 2026+: `EnableDynamicLoading=true` in csproj; Revit 2027 adds `<UseWPF>true</UseWPF>`
- All shells use Nice3point.Revit.Api NuGet packages pinned to the matching year

## Decision Log

- C# MCP Server over TypeScript: single-language simplicity, direct Revit API access patterns
- One plugin project per Revit year, all compiling `src/shared/` (no separate Plugin/Commands projects): reduces csproj + build complexity
- Port 0 over port scanning: OS-assigned ports avoid conflicts with other dev tools
- DTO mapping mandatory: Revit objects not serializable (circular refs, COM interop)
- AppDomain.GetAssemblies() for Roslyn refs: fixes Assembly.Load crash in Revit context
- ForgeTypeId/SpecTypeId for unit detection: UnitType deprecated in Revit 2022+
- Named Pipe for Revit 2025+: avoids loopback-firewall prompt UX on modern Windows
- Add-in tools share `TriviBIM.Plugin.dll` instead of having their own projects: one ribbon tab, shared helpers, no six extra csproj
- `src/ifc-web` has its own solution: building the add-in must not pull in the web server
- IFC geometry is rendered in the browser by web-ifc (WASM); the server uses xBIM for metadata only, avoiding native geometry dependencies
- The viewer uses That Open (`@thatopen/components`, `fragments`, `web-ifc`), pinned to exact versions; bump `VERSION` in `modelCache.ts` with them. xeokit was rejected for its AGPL licence, ifc-lite's renderer for its fast-changing API
- The viewer uses `HashRouter` and relative asset paths so one build works under `/viewer/` and in any static folder
- IFC property values are stored as flat rows so they can be queried by name
