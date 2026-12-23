---
applyTo: "src/server/Pg.DataverseSync/**"
---

# Pg.DataverseSync – architecture guidelines

## 1. What this solution is

`Pg.DataverseSync.sln` builds the plugin package that runs **inside the Dataverse sandbox**
(synchronous/asynchronous plugins and Custom API handlers registered against `pg_synctable`,
`forcefullresync`, `getfullresyncstatus`, `gettables`, `getunsynchronizedtables`, etc.). It targets
**.NET Framework 4.6.2** and is built with MSBuild + PowerApps MSBuild targets, not plain `dotnet build`
— treat it as Windows-only tooling.

Layering (dependencies flow downward only):

```
Pg.DataverseSync.Plugins          ← IPlugin entry points, Custom API handlers, DI wiring
        │
        ├── Pg.DataverseSync.Domain         ← interfaces + business services (no Dataverse SDK calls)
        ├── Pg.DataverseSync.Infrastructure ← repository implementations (talks to IOrganizationService)
        └── Pg.DataverseSync.Model          ← generated early-bound entities/messages/option sets
```

Each project has a parallel `*.Tests` project (xUnit + Moq): `Pg.DataverseSync.Domain.Tests`,
`Pg.DataverseSync.Infrastructure.Tests`, `Pg.DataverseSync.Plugins.Tests`. There is no
`Pg.DataverseSync.Model.Tests` — the Model project is generated code and isn't unit tested directly.

**Rule:** `Domain` must never reference `Microsoft.Xrm.Sdk` query/service types directly in its
service logic — it depends on `Pg.DataverseSync.Domain.Repositories` interfaces, which
`Infrastructure` implements against `IOrganizationService`/`IOrganizationServiceFactory`. Keep that
boundary when adding new services.

## 2. `Pg.DataverseSync.Model` is generated — do not hand-edit

Everything under `Pg.DataverseSync.Model/Entities`, `/Messages`, `/OptionSets`, and
`DataverseContext.cs` is produced by the **DLaB Early Bound Generator v2**, driven by:
- `DLaB.EarlyBoundGeneratorV2.DataverseSyncSettings.xml` (entity/message/action whitelists)
- `Pg.DataverseSync.Model/builderSettings.json` (naming/casing rules)

Rules:
- Never manually edit a auto-generated file.
- Don't try to add tests or chase coverage for this project.

## 3. Plugin / Custom API pattern

Every plugin or Custom API follows the same three-part shape:

```csharp
// 1. Per-plugin dependency registration
[ExcludeFromCodeCoverage]
public class FooLoader : DependencyLoaderBase
{
    public FooLoader()
    {
        Register<IFooRepository, FooRepository>();
        Register<IFooService, FooService>();
    }
}

// 2. IPlugin entry point — only wires the loader + handler type, no logic
[ExcludeFromCodeCoverage]
public class FooPlugin : PluginBase<FooHandler>
{
    public override IDependencyLoader DependencyLoader => new FooLoader();

    public FooPlugin(string unsecureConfiguration, string secureConfiguration)
        : base(typeof(FooPlugin)) { }
}

// 3. Testable handler — all real logic + CanExecute guard lives here
public class FooHandler : PluginHandlerBase
{
    public FooHandler(IFooService fooService) { ... }
    public override bool CanExecute() => /* message/stage/entity guard */;
    public override void Execute() { ... }
}
```

Rules:
- `FooPlugin`/`FooLoader` are marked `[ExcludeFromCodeCoverage]` and contain no logic — don't add
  branching there. All testable behavior belongs in the `*Handler` class.
- `CanExecute()` must check `MessageName`, `Stage` (10 PreValidation / 20 PreOperation /
  40 PostOperation), and `PrimaryEntityName` as needed — see
  `SyncTableServiceBusEndpointStepHandler.CanExecute` for the pattern of guarding create/update/delete
  across pipeline stages.
- Use `PluginHandlerBase.IsReactivation`/`IsDeactivation` helpers for statecode transition checks
  instead of re-implementing pre-image comparisons.
- Resolve dependencies through constructor injection only; the handler is resolved from
  `DependencyLoaderBase.Container` (TinyIoC), never `new`'d up directly in the plugin.
- `DependencyLoaderBase.Container` is a **static** TinyIoC container shared across plugin
  invocations in the same sandbox worker process. Only register per-request state (like the
  resolved `IOrganizationService`) the way `RegisterDefaults` already does — don't cache anything
  that must not leak between unrelated executions/users.
- All non-fatal issues should be traced via `localPluginContext.Trace(...)` /
  `ITracingService.Trace(...)`; user-facing failures should throw
  `InvalidPluginExecutionException` with an actionable message (see
  `ServiceBusEndpointStepHandler`'s `CreateStepsForEntity`/`DeleteStepsForEntity` try/catch shape).
- No `async`/`await` in plugin code paths — the Dataverse plugin pipeline is synchronous.
- Never modify the `PluginBase` class or the content of the `Pg.DataverseSync.Plugins/Core/` folder until you're explicitly asked to do so.
- Plugins registered against entity-related messages (`Create`, `Update`, `Delete` etc.) should always be inside the `Pg.DataverseSync.Plugins/EntityName/` folder. If there is a requirement for a plugin registered on multiple different entities - always ask how to handle this situation.
- Plugins registered against Custom API requests should always be inside `Pg.DataverseSync.Plugins/CustomApi/`.
- Never put business logic operating on Dataverse data directly inside plugin classes. All the business logic should be implemented as domain services and data access should be handled by repository classes.

## 4. Repository pattern

- Repositories implement interfaces declared in `Pg.DataverseSync.Domain.Repositories` and live in
  `Pg.DataverseSync.Infrastructure.Repositories`.
- Most repositories derive from `DataRepository` (which gets `IOrganizationService` from
  `IOrganizationServiceFactory.CreateOrganizationService(null)` — i.e. the calling user context —
  plus `ITracingService`) to reuse `GetSdkMessageId`/`GetSdkMessageFilterId`/
  `GetStandardTablesFromMetadata`. Only bypass this base if a repository genuinely doesn't need
  those helpers.
- Use `DataverseContext` (the generated `OrganizationServiceContext`) with LINQ for querying inside a
  `using` block; use the raw `IOrganizationService` (`service.Create/Delete/Execute`) for writes and
  metadata requests.
- Keep repository methods narrow and named after the Dataverse concept they return (e.g.
  `GetActiveSynchronizedTables`, `GetStandardTablesFromMetadata`) — don't bleed query-building
  concerns into `Domain` services.

## 5. Domain services

- Services derive from `ServiceBase` (constructor takes `ITracingService`) and implement an
  interface from `Pg.DataverseSync.Domain.Services`.
- Services depend only on repository interfaces + DTOs (`Pg.DataverseSync.Domain.Dto`), never on
  `Microsoft.Xrm.Sdk` entity/metadata types directly — mapping Dataverse types to DTOs is the
  repository's job.

## 6. Testing conventions

- Test framework: **xUnit + Moq** (`xunit`, `Moq`), one test project per production project,
  mirroring its folder structure (`Core/`, `Services/`, `Repositories/`, `CustomApi/`,
  `SyncTables/`, ...).
- `Pg.DataverseSync.Plugins.Tests` — use `PluginHandlerTestBase.CreateLocalPluginContext(...)` to get
  a mocked `ILocalPluginContext` with `TracingService`/`InputParameters`/`OutputParameters`
  pre-wired; construct handlers directly with mocked service dependencies and call `CanExecute()`/
  `Execute()` — don't go through `PluginBase<T>.Execute(IServiceProvider)` in unit tests.
- `Pg.DataverseSync.Infrastructure.Tests` — use `RepositoryTestsBase` for a mocked
  `ITracingService`, and `FakeOrganizationServiceFactory` to hand a fake/mocked
  `IOrganizationService` to repositories under test instead of mocking `IOrganizationServiceFactory`
  directly.
- When adding a new handler/service/repository, add the matching test file in the same relative
  path in the sibling `*.Tests` project — don't skip tests because "it's just a plugin."

## 7. Build & solution hygiene

- This is a classic .NET Framework solution; build it with `msbuild` (after `nuget restore`), not
  `dotnet build` (CI uses `nuget restore Pg.DataverseSync.sln` then
  `msbuild ... /p:Configuration=Release /p:Platform="Any CPU"` — see
  `.github/workflows/_template-build.yml`). Run tests via `vstest.console.exe`
  (the repo doesn't currently use `dotnet test` for this solution) with `/Collect:"Code Coverage"`
  if you need parity with CI.
- Never try to deploy plugins to Dataverse by yourself. Your only responsibility is local development and any release management activity is outside the scope of your responsibilities.

## 8. Naming & misc conventions

- Favor the existing `Foo`/`FooLoader`/`FooHandler` + `IFooService`/`FooService` +
  `IFooRepository`/`FooRepository` naming symmetry when adding new features — it's what lets
  `DependencyLoaderBase` registrations read consistently across the codebase.
- Don't introduce a second DI container or service locator — `TinyIoC` via
  `DependencyLoaderBase`/`DependencyLoaderBase.Container` is the only DI mechanism in this
  solution.
