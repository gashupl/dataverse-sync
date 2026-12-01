# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository overview

This repo implements **Dataverse → SQL Server table synchronization** as a Dynamics 365/Power Platform solution, plus a separate **Identity/Portal sample app** that ships alongside it. There are three largely independent subsystems that get built and packaged together:

1. **Sync product** — Dataverse plugins (`src/server/Pg.DataverseSync`) + Azure Functions sync engine (`src/server/Pg.DataverseSync.Engine`) + Admin UI (`src/client/Pg.DataverseSync.Admin`) + PCF control (`src/client/Pg.DataverseSync.Controls`). This is the core purpose of the repo.
2. **Portal API/Web sample** — JWT auth API (`src/server/Pg.DataverseSync.Api`) + standalone web app (`src/client/Pg.DataverseSync.Web`), orchestrated locally via .NET Aspire. Unrelated to the Dataverse data path — it's an auth scaffold, not part of the sync flow.
3. **Dataverse solution package** (`solutions/DataverseSync*`) — unpacked solution XML that bundles the plugin assembly, PCF control, custom APIs, entities, and the Admin app (as a Power Platform *Code App*).

Read `docs/adr/*.md` before touching schema-sync, target-DB-repository testing, or Aspire/docker dev-setup logic — they record non-obvious decisions (see Conventions below).

## End-to-end sync data flow

1. An admin adds/removes a row in the `pg_synctable` Dataverse table (via the Admin app).
2. `SyncTableServiceBusEndpointStepPlugin` (`Pg.DataverseSync.Plugins/SyncTables`) fires on create/update/delete of `pg_synctable` and dynamically registers or unregisters SDK message-processing steps that forward Create/Update/Delete of the *target* entity to Service Bus.
3. When a row in that target entity changes, the registered step serializes a `RemoteExecutionContext` onto the `dv-sync-queue` Service Bus queue.
4. `MessageBusHandlerFunction` (`Pg.DataverseSync.Engine.Functions/MessageBusHandler`, `[ServiceBusTrigger]`) deserializes the message and dispatches it through `IExecutionContextRouter`, upserting data into the SQL Server target via the `Engine.Source` (reads Dataverse) → `Engine.Target`/`Engine.Target.SqlServer` (writes SQL Server) adapter pair. Unsupported/handler errors are dead-lettered.
5. Independently, `SchemaSynchronizationFunction` (`[TimerTrigger("%SchemaSyncSchedule%")]`, every 3 min by default — see ADR-0004) runs `ISyncMetadataService.Execute()`, which diffs/checksums the Dataverse schema against the target DB schema, creates/alters target tables only when the checksum changed, and loads initial data for newly created tables via `IDataLoadService`.
6. `ForceTableResync/*` is an HTTP-triggered Durable Functions orchestration (`ForceTableResyncHttpStarter` → `...Orchestrator` → `...Activity`, polled via `ForceTableResyncStatusFunction`) for the on-demand full table recreate + reload path, driven from the Admin/management app.
7. `GetAllTablesPlugin` / `GetUnsynchronizedTablesPlugin` back the `pg_gettables` / `pg_getunsynchronizedtables` custom APIs that the Admin app uses to list syncable/unsynced tables.

`Engine.Target` defines target-agnostic interfaces (`ITargetDataRepository`, `ITargetSchemaRepository`); `Engine.Target.SqlServer` is the only implementation today — new targets would implement that same interface.

## Portal API/Web (unrelated sample)

- `Pg.DataverseSync.Api` exposes a single `AuthController` (JWT login/refresh — see `docs/JwtAuthenticationFlow.png`), backed by `Api.Application` services (`TokenService`, `UserService`) and `Api.Infrastructure` EF Core repositories against `Api.Db`, which is a **SQL Server Database Project** (`.sqlproj`) containing only declarative `Schemas/`/`Tables/` SQL files — no executable code (consistent with ADR-0002/0003's "no auto-generated heavy schema" approach).
- `Pg.DataverseSync.Api.AppHost` is a .NET Aspire app host used only for local dev: it references a **manually pre-created** Docker SQL Server container (ADR-0002 — Aspire does not auto-provision it), starts the API wired to that connection string, and starts the Web app (`npm run dev`) wired to the API's URL/CORS origin.
- `Pg.DataverseSync.Web` is a standalone React Router app (`application/{context,hooks,services}` implements `AuthContext`/`useAuth`/`authService` against the API) — has no relationship to Dataverse.

## Admin app vs. Web app

- **Admin** (`src/client/Pg.DataverseSync.Admin`) is a **Power Platform Code App** (`@microsoft/power-apps` + `@microsoft/power-apps-vite`, `.power/schemas/`). It talks **directly to Dataverse**, not to the Portal API. `src/generated/` holds Power Platform–schema-generated services per Dataverse table/custom API (e.g. `Pg_synctablesService`, `Pg_gettablesService`); `src/domain` wraps those into app-level models/services; `src/components` + `src/hooks` build the table-sync management UI. Its `dist/` build output is copied into `solutions/DataverseSync_managed/CanvasApps/.../CodeAppPackages` during the build pipeline, i.e. it ships *inside* the Dataverse solution.
- **Web** (`src/client/Pg.DataverseSync.Web`) is the standalone portal from the unrelated Api sample, not packaged into the Dataverse solution.

## Build & test commands

### .NET solutions (three independent solutions, no shared `Directory.Build.props`/`.editorconfig`/`global.json` — each `.csproj` stands alone)

```powershell
# Dataverse plugins solution (msbuild, not `dotnet build`)
nuget restore src\server\Pg.DataverseSync\Pg.DataverseSync.sln
msbuild src\server\Pg.DataverseSync\Pg.DataverseSync.sln /p:Configuration=Release /p:Platform="Any CPU"

# Sync engine (Azure Functions)
dotnet build src\server\Pg.DataverseSync.Engine\Pg.DataverseSync.Engine.slnx -c Release

# Portal API (Aspire)
dotnet build src\server\Pg.DataverseSync.Api\Pg.DataverseSync.Api.slnx -c Release
```

Run a single test project with `dotnet test path\to\*.Tests.csproj`. CI runs all three solutions' `*.Tests.dll` assemblies through `vstest.console.exe` with code coverage (see `.github/workflows/_template-build.yml`), not `dotnet test`.

`Pg.DataverseSync.Api.Infrastructure.Tests` (the `DatabaseSchemaRepository`-adjacent tests) intentionally does **not** cover the schema repository class itself (ADR-0001 — requires a local LocalDB setup not easily reproducible on CI agents).

To run the Engine Functions locally, copy `Pg.DataverseSync.Engine.Functions/local.settings.json.template` to `local.settings.json` and fill in `ServiceBusConnectionString`, `DataverseConnectionString`, and `TargetDatabaseConnectionString`. To run the Api/Aspire stack locally, first manually create the SQL Server Docker container (ADR-0002) and set the connection string in `appsettings.Development.json` — Aspire does not provision it for you.

### Client apps

```powershell
# Admin app (Power Platform Code App)
cd src\client\Pg.DataverseSync.Admin
npm install
npm run build   # tsc -b && vite build
npm run lint
npm run test    # vitest

# Web app (standalone portal) — no test script configured
cd src\client\Pg.DataverseSync.Web
npm install
npm run build
npm run lint

# PCF control
cd src\client\Pg.DataverseSync.Controls\TableSelector
npm install
npm run build   # pcf-scripts build
npm run lint
```

## Dataverse solution folders (`solutions/`)

`solutions/DataverseSync` (unmanaged) and `solutions/DataverseSync_managed` (managed) are **unpacked exports from a live Dataverse environment**, regenerated by the `solution-export.yml` workflow (manual trigger → opens a PR). Don't hand-edit entity/relationship/customization XML here expecting it to flow back to Dataverse; change the source (plugin code, Admin app, or the Dataverse environment itself) and re-export. The plugin assembly and PCF control bundle files under `solutions/` are deliberately excluded from the export (rebuilt and copied in by `_template-build.yml` instead) — see `config/solution-mappings.xml` for how the plugin `.nupkg` is mapped in during packaging.

## CI/CD pipeline shape

- `pull-request-quality-check.yml` and `feature-branch-build.yml` both call the reusable `_template-build.yml` (build all 3 .NET solutions + PCF + Web + Admin, run tests, SonarQube analysis).
- `main-branch-build.yml` also calls `_template-build.yml` (with `artifacts-build-upload: true`) and then conditionally chains `_template-power-platform-release.yml` (deploy solution), `_template-azure-ioc-*.yml` (Terraform plan/apply from `config/azure-templates`), and `_template-azure-code-release.yml` (deploy Functions/Web), gated by `workflow_dispatch` boolean inputs.
- SonarQube excludes `src/client/Pg.DataverseSync.Admin/src/generated/**` and the hand-written-but-mechanical `Pg.DataverseSync.Model/**` / `Pg.DataverseSync.Engine.Core/Model/**` from both analysis and coverage.

# Git rules

## Never commit without explicit permission

- NEVER run `git commit`, `git push`, `git merge`, `git rebase`, `git reset`,
  `git tag` or any other command that records or publishes changes to the
  repository unless I have explicitly asked for it in the current conversation.
- Make code changes in the working tree only and leave them uncommitted.
- When the work is done, summarize the changes and ask: "Do you want me to commit this?"
- Permission to commit applies to that one commit only. It does not carry over
  to later changes or later sessions.
- Do not create commits as a side effect of other tasks (for example fixing
  tests, running formatters or releasing).