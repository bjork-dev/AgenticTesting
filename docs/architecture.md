# Project system architecture

## Status and decisions

This document defines the planned architecture, not an existing implementation.
It complements [the implementation plan](plan.md) and [README](../README.md).

| Area | Decision |
| --- | --- |
| Deployment shape | Modular monolith: one ASP.NET Core API and one Angular application |
| Backend | C# on .NET 10 LTS; domain-driven design (DDD), vertical slices |
| Persistence | EF Core 10 with SQL Server 2022 Developer containers for local/CI |
| Frontend | Standalone Angular 22 components, signals, Tailwind CSS 4, Zard CLI source components |
| Access | Local-only loopback API without authentication; network access requires a separately approved authenticated design |
| Integration | [OpenAPI 3.1 contract](contracts/openapi.yaml), typed HTTP DTOs, RFC 9457 Problem Details |

Keep the MVP simple: no microservices, message broker, event sourcing, generic
repository framework, or global state-management library by default. Immutable
estimate/forecast history does not require event sourcing. Exact runtime and
tool versions are recorded in [ADR-0002](decisions/0002-foundation-contract.md).

## System boundaries

```mermaid
flowchart LR
  User[Personal workspace user] --> UI[Angular features and ZardUI]
  UI --> State[Signal state and typed HTTP client]
  State --> API[ASP.NET Core vertical slices]
  API --> Domain[DDD model and domain policies]
  API --> EF[EF Core infrastructure]
  EF --> SQL[(Microsoft SQL Server)]
```

The browser never accesses SQL Server. All workspace scoping, validation, and
domain decisions are enforced by the API. The MVP API binds only to loopback;
reject untrusted Host/Origin values and cross-origin mutations, and do not
configure permissive CORS. UI validation improves feedback but is not
authoritative. Any network exposure requires an owner-approved authenticated
access design. External-system synchronization remains outside the MVP; future
adapters must not leak external DTOs into the domain.

## Backend: DDD with vertical slices

### Domain boundaries and invariants

Use a shared ubiquitous language for projects, tasks, effort, capacity, forecasts,
and tags. Name the C# task entity `ProjectTask` to avoid ambiguity with async
`Task`. Organize the monolith into logical administration, forecasting, and
historical-estimation areas; they need not become separate services or databases.

| Model | Responsibility |
| --- | --- |
| Project aggregate | Project lifecycle, calendar/capacity, project-level scheduling/graph revision |
| ProjectTask aggregate | Task transitions, tags, estimate revisions, actual-effort entries |
| Forecast snapshot | Immutable captured input and completed forecast result with provenance |
| Value objects | Effort hours, three-point estimates, normalized tags, working calendar |
| Domain policies | Dependency validation, scheduling, similarity eligibility/scoring |

Project tasks reference their project by identity; do not load the entire project
task collection for every command. Capture completed-task metadata for historical
comparisons rather than relying on mutable current tags.

Aggregates enforce their local invariants through behavior, not public setters
or controller-only checks. Policies needing several tasks receive the required
data from the slice handler; the domain itself does not query EF Core.
Cross-task graph mutations require a transaction and a shared project revision
check so concurrent individually valid changes cannot jointly introduce a cycle.

### Code structure and dependency direction

```text
backend/src/
  ProjectSystem.Domain/
    Projects/
    Tasks/
    Forecasting/
    HistoricalEstimation/
  ProjectSystem.Infrastructure/
    Persistence/
      ProjectSystemDbContext.cs
      Configurations/
      Migrations/
  ProjectSystem.Api/
    Features/
      Projects/CreateProject/
      Tasks/ReviseEstimate/
      Forecasts/CreateForecast/
      Suggestions/GetSuggestion/
    Composition/
```

Domain has no ASP.NET Core or EF Core dependency. Infrastructure references
Domain and contains EF mappings and database concerns. API references Domain and
Infrastructure and wires dependencies at the composition root.

Each slice owns its endpoint, request/response DTOs, validation, handler, and
use-case orchestration. Keep shared domain behavior in Domain and shared database
configuration in Infrastructure; do not duplicate invariants in each slice.
Slice handlers may use the scoped DbContext directly; introduce a narrow port
only when a real boundary requires it. A mediator library is optional, not a
prerequisite. Do not create controller/service/repository layers for every use case.

Commands load the relevant aggregate, apply behavior, and persist atomically.
Queries use no-tracking projections to contract DTOs, with bounded pagination.
Do not expose EF entities, IQueryable, or domain internals through HTTP.

### EF Core and SQL Server

Use `Microsoft.EntityFrameworkCore.SqlServer` with an EF Core version compatible
with the pinned .NET SDK. DbContext is scoped per request/unit of work and is not
thread-safe; never share it between concurrent forecast calculations.

- Configure mappings explicitly, including foreign keys, delete behavior, bounded
  text lengths, indexes, and normalized-tag uniqueness/collation semantics.
- Persist effort with explicit decimal precision (starting proposal:
  `decimal(18,4)`); map timestamps to `datetimeoffset` and retain a separate
  timezone/calendar definition for local scheduling.
- Use SQL Server `rowversion` for optimistic concurrency, not as a timestamp.
  Expose an opaque version token in the contract; require `If-Match` on
  conditional mutations and return HTTP 412 for stale tokens (428 when the
  required token is missing). Keep domain conflicts separate as HTTP 409; do
  not silently overwrite or blindly retry stale writes.
- Retain history on archival; avoid cascading deletion of estimate revisions,
  effort entries, completion metadata, and snapshots.
- Use transactions for invariant-sensitive multi-row changes. Coordinate every
  graph-changing command through the same project revision mechanism.
- Capture coherent, versioned forecast inputs transactionally, release database
  locks, then perform bounded simulation outside the transaction. Persist the
  result against that immutable input with an idempotency key; identify newer
  project revisions in the UI rather than relabeling an older forecast as current.

Use SQL Server 2022 Developer containers for local development and CI, with
isolated databases per developer/test run. Pin a reviewed immutable image
reference when adding B0 provisioning. Production edition, hosting, license
eligibility, backup, and restore remain release decisions. Do not require
Windows-only LocalDB for the Linux CI environment.

Keep connection strings in host configuration/user secrets, not committed files.
Require encrypted production connections and valid certificate verification.
Use separate least-privilege runtime and migration identities; the runtime
identity must not require schema-alteration permission. Apply reviewed migrations
as an explicit release step, not concurrently at every application startup.

### Forecasting and historical estimates

Keep scheduling/simulation and similarity algorithms deterministic, independent
of HTTP and persistence, and testable with supplied calendars, inputs, and seeds.
Store algorithm version, assumptions, source revisions, effective simulation
sample count, and suggestion provenance in immutable snapshots. No suggestion
updates a task estimate until explicitly accepted.

Use the F0 policy in [ADR-0002](decisions/0002-foundation-contract.md): sample
remaining task effort with a triangular distribution, independently per task;
schedule one dependency-ready task at a time in oldest-created order with stable
ID tie-breaking; and report P50/P80/P95 finish dates. Label aggregate PERT
weighted expected effort separately from the simulated effort mean. Use the
project's IANA timezone calendar, defaulting to weekdays 09:00-17:00. Do not hold
a database transaction while calculating a forecast. If measured workloads
later require asynchronous execution, first define durable job/status/retry
semantics; do not add an untracked fire-and-forget request task.

Historical suggestions use completed same-workspace tasks with positive actual
effort and completion-time tag snapshots. Score normalized key/value tag overlap
with equal-weight Jaccard similarity; require at least five eligible tasks with
similarity >= 0.5. Return insufficient data otherwise. Suggestions target
not-started tasks; acceptance maps actual-effort P25/median/P75 to
optimistic/likely/pessimistic estimate hours and creates an immutable revision.

## Frontend: signals and ZardUI

### Feature structure and data flow

```text
frontend/src/app/
  core/api/                  # Contract DTOs, HTTP clients, error translation
  shared/ui/                 # ZardUI primitives and shared presentation
  features/
    projects/
    tasks/
    forecasts/
    suggestions/
```

Use lazy feature routes and standalone components. A feature owns its views,
signal state, and feature-specific presentation; `shared/ui` contains no project
domain logic. Keep API contract DTOs separate from view models where needed.

Use private writable `signal` state and expose readonly signals to views.
Use `computed` for filters, totals, selection-dependent views, and other derived
state. Update collections immutably. Use `effect` only for genuine side effects,
not to copy derived values into another writable signal.

Keep RxJS where it is useful for HTTP, debouncing, and cancellation; bridge into
signals at a clear boundary using supported Angular interop. Cancel superseded
requests and guard against stale responses. Represent loading, success, empty,
and failure explicitly; never turn a failed API call into an empty successful list.
Use typed reactive forms with signal-derived presentation; do not depend on
experimental form APIs merely to make every mechanism signal-based.

After a mutation, refresh or update affected feature state deliberately, including
forecast freshness. Do not optimistically present an estimate/suggestion as saved
before server acceptance unless rollback and conflict behavior are implemented.

### ZardUI and design system

Use Zard as the primary component source for supported controls and presentation.
Its [upstream project](https://github.com/zard-ui/zardui) distributes source
components through its CLI rather than a runtime component package. The approved
baseline uses Tailwind CSS 4. Verify the Angular/Zard compatibility by running
the CLI against the pinned versions in U0 before feature work; retain required
license notices for copied source.

Centralize shared components, styling tokens, typography, spacing, colors, and
focus styles under one frontend owner. Add only required ZardUI components using
the verified upstream approach; review generated/copied files and retain required
license notices. Do not introduce a competing UI kit.

Compose domain screens from these primitives rather than building unnecessary
wrappers for every component. A thin wrapper is justified for repeated application
policy, accessibility, or API stabilization. For unsupported visualization needs,
choose a focused solution separately; do not assume ZardUI supplies forecast charts.

Verify keyboard interaction, labeling, focus restoration in dialogs, contrast,
responsive layout, and non-color-only uncertainty indicators. Library components
do not remove the application's accessibility responsibility.

## Integration, operations, and verification

The OpenAPI contract freezes units, version tokens, timestamps, pagination,
Problem Details, and insufficient-history responses before parallel development.
Frontend mocks and backend responses must conform to the same revision.

Provide health/readiness checks, structured redacted logs, request correlation,
and timing/failure metrics. Separate product forecast history from operational
telemetry. For the local MVP, verify loopback-only binding and reject untrusted
Host/Origin values and cross-origin mutations. Any future network deployment
requires an approved authentication, CORS, and CSRF design.

Test domain invariants without a database; test EF mappings, migrations,
transactions, graph concurrency, and rowversion conflicts against isolated SQL
Server databases. InMemory/SQLite substitutes are not SQL Server verification.
When scaffolding introduces these tests, extend CI with SQL Server provisioning,
readiness, migrations, and cleanup; no application database exists in this PR.

Test signal derivations, request cancellation/failure handling, and accessible
ZardUI interactions in Angular. Add contract/integration smoke flows at the
planned integration gates. Assign exclusive ownership of shared domain types,
DbContext/migrations, theme tokens, UI primitives, and generated clients so
vertical slices can progress without concurrent edits to shared files.
