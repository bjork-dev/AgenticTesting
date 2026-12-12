# Project system implementation plan

## Outcome and scope

Deliver a general-purpose personal project administration system with a C# /
ASP.NET Core backend and Angular frontend. Users can estimate delivery effort,
observe delivery forecasts over time, and get explainable estimate suggestions
from similarly tagged completed tasks.

Use [the architecture](architecture.md) as the implementation baseline: DDD and
vertical slices with EF Core / Microsoft SQL Server on the backend, and
signal-based Angular reactivity with ZardUI components on the frontend.

This is a plan, not an implemented application. Phase estimates are intentionally
not invented: size each work package after discovery and revise it using actuals.
Multi-user collaboration, external tracker synchronization, billing, and trained
ML models are deferred.

## Foundation decisions

The orchestrator records owner-approved decisions before implementation:

| Decision | Proposed starting point | Gate |
| --- | --- | --- |
| Runtime | .NET SDK 10.0.405 / runtime 10.0.16; Node.js 24.24.0; Angular 22.3.3 / CLI 22.3.1; Tailwind CSS 4.3.5; Zard CLI 1.13.1 | Owner-approved baseline; Zard/Angular scaffold compatibility must pass at U0 |
| Backend architecture | DDD domain model and use-case-oriented vertical slices | Define aggregate boundaries and shared persistence ownership |
| Storage | SQL Server 2022 Developer container for local and CI; EF Core 10.0.16 SQL Server provider | Owner-approved non-production provisioning; pin reviewed immutable image reference in B0 and decide production hosting/licensing at R0 |
| Frontend architecture | Angular signals and Zard components installed from Zard CLI; Tailwind CSS 4 | Owner-approved baseline; verify tool compatibility before feature work and establish shared UI ownership |
| Access | Single personal workspace; loopback-only API without authentication | Owner-approved local-only MVP; network access requires a separately approved authenticated design |
| Estimation | Hours of effort with optimistic, likely, and pessimistic inputs | Define remaining effort separately from original total and actuals |
| Forecasting | Triangular effort sampling; serial oldest-created dependency-ready scheduling; P50/P80/P95 finish dates | Owner-approved policy; default calendar is weekdays 09:00–17:00 in required IANA timezone |
| Tags | User-managed normalized key/value metadata | Owner-approved equal-weight Jaccard overlap; suggestions require five eligible tasks scoring at least 0.5 |

## Domain and behavioral contracts

- Project: identity, name, description, status, calendar, capacity, archive state.
- Task: project, title, description, status, dependencies, tags, estimate revisions,
  actual-effort entries, completion timestamp, and archive state.
- Estimate revision: optimistic/likely/pessimistic hours, reason, author/source,
  timestamp, and manually accepted or overridden suggestion reference.
- Forecast snapshot: input revision, capture time, algorithm version, random seed,
  scope, remaining effort, assumptions, and P50/P80/P95 finish dates.
- Historical suggestion: eligible task references, similarity scores, sample
  size, effort distribution, explanation, and insufficient-data state.

Reject negative/non-finite effort, unordered three-point estimates, dependency
cycles, cross-project dependencies in the MVP, invalid status transitions, and
zero/invalid capacity. Require `If-Match` for conditional mutations and reject
stale writes with HTTP 412 (HTTP 428 when the token is missing), reserving HTTP
409 for domain conflicts.
Actual effort is append-only or corrected through an auditable adjustment.
Revisions and snapshots must not be overwritten when current data changes.

Keep effort and duration distinct. Completed tasks contribute actual effort to
history and no remaining effort to the current forecast. In-progress tasks use an
explicit revised remaining estimate; do not silently subtract actuals from an
estimate that already describes remaining work.

## Parallel development protocol

Follow [the durable traceability protocol](traceability.md). Planner publishes
approved requirements, stage gates, and bounded work packages using the issue
templates, and records material decisions in [ADRs](decisions/README.md).
Search/read existing artifacts before creation; do not duplicate work on restart.
The initial requirement, F0 stage, and proposed foundation package are linked in
[the bootstrap registry](traceability.md#published-bootstrap-artifacts); the
remaining implementation backlog must be published after foundation discovery.

1. Planner produces dependency-linked work packages with requirement, acceptance
   criteria, owned paths, inputs, outputs, and verification commands.
2. Orchestrator assigns one owner per shared artifact, records blocking decisions,
   and schedules only dependency-ready packages.
3. Foundation owner publishes `docs/contracts/openapi.yaml`, including DTOs,
   examples, errors, pagination, concurrency, and timestamp/unit conventions.
   Frontend and backend developers approve the contract before parallel work.
4. Backend owns `backend/**`; frontend owns `frontend/**`. Frontend uses local mock
   fixtures based on the contract while API implementation proceeds.
5. Planner owns `docs/plan.md`; orchestrator coordinates `docs/architecture.md`,
   shared documentation, contracts, and `.github/**`. Developers propose shared
   changes rather than modifying those files concurrently.
   Planner drafts ADRs; material acceptance/supersession requires owner approval.
6. A breaking contract change pauses dependent work, gets a versioned contract
   update, and creates explicit follow-up packages for both developers.
7. Integration starts only when both sides meet the same acceptance criteria.
8. Validator independently checks the integrated revision against the stage's
   contract and acceptance criteria. Orchestrator routes findings to developers
   and schedules revalidation after fixes; fail or blocked prevents advancement.

Separate working copies/branches should be used by the execution host for
concurrent agents; path ownership alone does not prevent checkout or process
conflicts. Do not let two agents modify the same lockfile, migration, contract, or
generated client. If a frontend client is generated, the frontend owner alone
generates and commits it from the frozen contract. Assign explicit owners for
shared domain types, EF mappings/migrations, signal stores, ZardUI primitives,
and theme tokens before splitting work into feature slices.

External issue/PR context is read-only by default. An external write or additional
connector requires owner authorization and a narrowly scoped host credential.
The orchestrator tracks external identifiers and reports failures explicitly.
Approved GitHub issue/comment writes and assigned developer PR publication are
the exceptions defined in traceability.md; they require repository-scoped host
credentials, not wildcard permissions or shell bypasses.

## Milestones and dependency graph

| Package | Owner | Depends on | Output / acceptance |
| --- | --- | --- | --- |
| F0: decisions and contracts | Planner + orchestrator | None | Approved scope, access model, architecture boundaries, SQL Server provisioning, API contract, examples, work packages |
| B0: backend scaffold | Backend | F0 | Domain/API/infrastructure projects, first vertical slice, EF SQL Server configuration/migration, test project, health endpoint, error handling |
| U0: frontend scaffold | Frontend | F0 | Angular app, signal-state conventions, ZardUI/Tailwind setup, routes, typed API boundary, contract-mocked smoke flow, mock fixtures, build/test scripts |
| V0: walking-skeleton validation | Validator | B0, U0 | Real frontend/API/SQL Server smoke flow, application CI executed, bootstrap detection removed |
| B1: administration API | Backend | V0 | Project/task/tag persistence, dependencies, actuals, estimate revisions |
| U1: administration UI | Frontend | V0 | Project/task forms, tags, dependencies, estimates, actuals using mocks |
| I1: administration integration | Both, disjoint paths | B1, U1 | End-to-end administration against real API |
| V1: administration validation | Validator | I1 | Independent acceptance, contract, SQL Server concurrency/history, and UI evidence |
| B2: forecasting engine/API | Backend | V1 | Validated scheduling, persisted forecast snapshots and history endpoints |
| U2: forecast UI | Frontend | V1 | Current forecast, uncertainty, trend chart, assumption/scope annotations |
| I2: forecast integration | Both, disjoint paths | I1, B2, U2 | Forecast changes remain explainable and historical snapshots immutable |
| V2: forecast validation | Validator | I2 | Reproducibility, capacity/calendar scheduling, immutable snapshots, and real UI flow verified |
| B3: similarity suggestions | Backend | V1 | Deterministic tag-based baseline, eligible history query, explanation API |
| U3: suggestions UI | Frontend | U2 | Sample/explanation view, insufficient-data state, accept/override flow |
| I3: suggestion integration | Both, disjoint paths | V2, B3, U3 | Suggestion acceptance creates an auditable estimate revision |
| V3: suggestion validation | Validator | I3 | Eligible-history, insufficient-data, accept/override, and regression flows independently verified |
| R0: release readiness | Orchestrator + developers | V3 | Access, backup/restore, operational docs, verification and rollout approval |

B0/U0, B1/U1, and B2/U2 run in parallel. B3 can proceed alongside B2 after V1;
the backend developer must split them into exclusive files and separate workers
only if additional backend capacity is explicitly available. With the requested
single backend developer, schedule those packages sequentially rather than
claiming extra parallel capacity. Integration changes retain path ownership.
Developers may prepare independent work while validation runs, but packages
depending on that gate must wait for a pass. Planner records actual prerequisites
rather than treating every earlier stage as a dependency.

### F0: foundation

The owner-approved foundation baseline is recorded in
[ADR-0002](decisions/0002-foundation-contract.md). The first versioned API
contract is [openapi.yaml](contracts/openapi.yaml), covering projects, tasks,
tags, dependencies, effort entries, estimate revisions, forecast
creation/history, and suggestions.

Keep F0 open until the contract and decision record receive review, the runtime
and SQL Server details are confirmed in the B0/U0 packages, and all exit criteria
in STAGE-F0 are independently reconciled. The current contract is the proposed
v1 baseline; no application implementation, compatibility test, or stage pass is
claimed.

Apply the aggregate and dependency boundaries in [architecture.md](architecture.md).
Plan backend use-case slices and Angular route/feature boundaries. Define migration
ownership, stable issue/criterion identities, GitHub issue/PR publication
permissions, test data, logging redaction, and API versioning. Verify Zard
component integration against the approved Angular/Tailwind baseline in U0.
Complete the README's actual setup details when B0/U0 become runnable.

### B0/U0 and B1/U1: administration

Create `backend/ProjectSystem.slnx`, `backend/src/ProjectSystem.Api`,
`backend/src/ProjectSystem.Domain`, `backend/src/ProjectSystem.Infrastructure`, and
`backend/tests/ProjectSystem.Tests/ProjectSystem.Tests.csproj`. The test project
must be included in the solution so solution builds also build its tests.
Use ASP.NET Core validation, Problem Details, dependency injection, cancellation,
structured logging, and EF Core migrations with
`Microsoft.EntityFrameworkCore.SqlServer`. Keep domain invariants independent
of EF/HTTP; group endpoints, requests, handlers, and responses by use case.
Configure SQL Server `rowversion` concurrency, explicit effort precision, and
isolated SQL Server integration-test databases. Add database provisioning to CI
when the backend scaffold is introduced; the current planning-only workflow does
not provide a running database.

Create the Angular app in `frontend/`, pin dependencies, commit
`package-lock.json`, and provide `start`, `build`, and `test` scripts. Use the
Angular CLI Vitest runner, with non-watch tests runnable without a browser service.
Use standalone components, strict types, accessible forms, and explicit
loading/empty/error states. Use writable signals for owned state, computed signals
for derived state, and readonly state exposed to views. Keep HTTP cancellation
and stream composition at the RxJS boundary. Establish ZardUI components and
shared Tailwind/theme tokens before feature work; do not add a competing UI kit.

Implement project/task administration, tag assignment, dependency editing,
estimate revisions, actual effort recording, completion, and archival. Preserve
historical data when archiving. Agree deletion/retention behavior before adding
destructive operations.

### B2/U2: forecasting and observable history

Start with a transparent three-point baseline: expected effort is
`(optimistic + 4 * likely + pessimistic) / 6`. Do not equate that scalar with a
delivery date or claim it supplies confidence percentiles.

Choose and document a bounded effort distribution (initial proposal: triangular
using the three inputs), then simulate dependency-ready scheduling against
capacity and working calendars. PERT expectation and triangular simulation mean
are different; label them separately rather than mixing them. Document the MVP
assumption that effort samples are independent and its limitations.

Use deterministic seeds for replay, a bounded configurable sample count, and an
explicit resource allocation policy to prevent simultaneous tasks from
double-booking capacity. Persist the effective sample count, seed, algorithm
version, and all captured inputs in each snapshot; replay uses those exact
values. Select and document the configured sample-count bound in B2. Define
partial working days and timezone handling. Persist snapshots after material
estimate/scope/capacity changes and on explicit refresh; make retries idempotent
and do not overwrite old snapshots.

Show forecast percentiles and a time-series of snapshots. Annotate changes in
scope, capacity, estimates, and actuals; these are product forecast history, not
just infrastructure telemetry. Separately add structured logs, health checks,
and timing/failure metrics without logging sensitive task descriptions.

### B3/U3: historical suggestions

Use completed tasks in the same workspace with positive, recorded actual effort.
Exclude the target task, incomplete tasks, and records that violate the selected
data-quality/retention policy. Capture tag metadata at completion so later tag
edits do not silently rewrite historical comparisons.

Begin with an explainable equal-weight Jaccard overlap over normalized key/value
tags, not a trained model. Eligible matches are completed same-workspace tasks
with positive actual effort and completion-time tag snapshots; exclude the
target task. Require at least five eligible tasks with similarity >= 0.5 or
return a named insufficient-data result. Suggestions are for not-started tasks;
acceptance maps eligible actual-effort P25/median/P75 to
optimistic/likely/pessimistic estimates. Show matched tasks, weights, median
actual effort, spread, sample count, and applicable limitations.

Suggestions never mutate an estimate without user acceptance. Acceptance and
manual overrides create revisions with provenance. Backtest chronologically:
each prediction may only use history available at that time. Compare median
absolute error and interval coverage to a simple historical-median baseline;
avoid percentage-error division by zero. Do not claim accuracy before measuring.

## Verification and CI

The planning PR adds CI wiring, not an application scaffold. The workflow reports
absent application directories and skips those jobs. Once `backend/` or
`frontend/` exists, missing required solution/test/manifest files are errors.
Both jobs must execute successfully before application release; remove bootstrap
detection once both scaffolds exist so directory deletion cannot bypass checks.

| Area | Focused evidence required |
| --- | --- |
| Administration | Domain invariants, SQL Server persistence/migrations, rowversion conflicts, status transitions, concurrent cycle prevention, archival/history |
| Forecasting | Known dependency schedules, shared-capacity limits, calendars/timezones, deterministic replay, immutable snapshots, percentile ordering |
| Suggestions | Eligibility, tag matching, thresholds, no-history result, historical leakage exclusion, accept/override provenance |
| Frontend | Signal-derived state, cancelled/stale HTTP responses, ZardUI form/dialog accessibility, error/loading/empty states, forecast/suggestion rendering |
| Integration | Real API CRUD, estimate revision to snapshot, actuals to eligible history, contract/error compatibility |

Use .NET domain unit tests and API integration tests against isolated SQL Server
databases in the planned test project; do not substitute EF InMemory/SQLite for
SQL Server behavior. Use Angular component/service tests in the app. Add a small
end-to-end smoke suite during integration and document its runner then; do not
invent passing evidence now.

GitHub Actions uses `pull_request` with `opened`, `synchronize`, and `reopened`,
read-only repository permissions, and per-PR cancellation. Backend and frontend
build/test jobs are independent. Never use `pull_request_target` to execute
untrusted PR code or give CI deployment credentials.

### Independent stage validation

Developers verify their packages; Validator verifies the integrated capability
without modifying source or writing tests. It has read/search/execute tools and
selected localhost browser tools, but no edit, delegation, push, merge, or
deployment authority. The host must enforce source protection, credential scope,
browser-target restrictions, and disposable SQL Server databases: a shell tool
allowlist is not a read-only sandbox.

For each V gate, Orchestrator supplies the exact source and contract revisions,
acceptance criteria, developer evidence, required commands, approved local URLs,
and isolated test environment. Validator reports pass, fail, or blocked with
per-criterion expected/observed results, exact command outcomes, reproducible
findings, skipped checks, and material evidence gaps. Missing infrastructure,
missing tests, or unavailable required checks cannot count as a pass.

Orchestrator publishes append-only stage-issue report comments using
[the report format](traceability.md#validation-report-format), links PRs and full
assessed revisions, and sends defects
and test gaps to the responsible developer, and requests revalidation of the
changed revision with impacted regression checks. Define retry/time budgets per
package; escalate persistent blockers rather than looping indefinitely. A pass
applies only to the assessed revision; subsequent material changes require
revalidation. Validator supplements mandatory CI and cannot approve release.

## Release gate

Confirm MVP acceptance with a representative non-software project as well as a
software project. Verify the configured access model, SQL Server migrations,
backup and restore, least-privilege runtime/database-migration credentials,
retention, configuration/secrets documentation, and forecast limitations.
Record build/test evidence and unresolved risks in the PR template. Link
requirements, ADRs, work-package/fix PRs, and final validation/approval evidence
from the release stage issue. Define a
rollout and rollback procedure that accounts for irreversible database changes;
Have Validator independently verify the final integrated revision against the
release criteria. Release only with owner approval, a passing validation report,
and no bootstrap-skipped application checks.
