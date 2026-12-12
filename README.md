# AgenticTesting

## Project system

A general-purpose system for creating, administering, and forecasting projects.
Software delivery is the initial use case, but projects, tasks, and metadata must
not depend on software-specific concepts.

**Status:** B0/U0/C0 implementation is underway against the merged draft
contract; F0 remains formally open pending its review and independent
reconciliation. See [the implementation plan](docs/plan.md) for milestones and
[the architecture](docs/architecture.md) for design boundaries.

## Goals

- Manage projects, tasks, dependencies, status, metadata tags, and capacity.
- Estimate remaining effort and forecast delivery dates with uncertainty.
- Observe how forecasts change over time as scope, estimates, and actuals change.
- Suggest estimates using similar completed tasks and their metadata.
- Explain suggestions and forecasts rather than presenting false precision.

The MVP supports a personal workspace. Multi-user collaboration, external issue
tracker synchronization, billing, and automatic machine-learning training are
outside the MVP.

## Planned technology

| Area | Technology |
| --- | --- |
| Backend | C#, ASP.NET Core 10.0.16 on .NET SDK 10.0.405, DDD and vertical slices |
| Frontend | Angular 22.3.3 / CLI 22.3.1, signals, Zard CLI 1.13.1, Tailwind CSS 4.3.5, Node.js 24.24.0 |
| Persistence | EF Core 10.0.16 with SQL Server 2022 Developer for local/CI |
| API contract | Versioned OpenAPI 3.1 contract at `docs/contracts/openapi.yaml` |
| Verification | .NET test project; Angular CLI with Vitest |
| CI | GitHub Actions, independent backend and frontend jobs |

The F0 baseline and owner-approved policies are recorded in
[ADR-0002](docs/decisions/0002-foundation-contract.md). The initial
Zard/Angular/Tailwind scaffold passes a production build; no U0 stage pass is
claimed. The MVP API must remain bound to loopback; network exposure requires
an approved authenticated design. Production SQL Server hosting/licensing
remains a release decision.

## Core concepts

**Projects** group tasks and define a working calendar and available capacity.
**Tasks** carry status, dependencies, tags, estimate revisions, and actual effort.
**Tags** describe comparable work (for example activity, domain, complexity, or
delivery channel), without assuming that every project is software.

Effort is measured in hours, not elapsed calendar time. Delivery forecasts apply
capacity, dependencies, and non-working days to remaining effort. Forecast
snapshots preserve the inputs and algorithm version, allowing users to see why
the expected delivery date changed.

Historical suggestions use eligible completed tasks and actual effort, show
sample size and dispersion, and remain manually overridable. With insufficient
history, the system states that it cannot suggest an estimate.

## Planned repository layout

```text
backend/
  ProjectSystem.slnx
  src/ProjectSystem.Api/
  src/ProjectSystem.Domain/
  src/ProjectSystem.Infrastructure/
  tests/ProjectSystem.Tests/
frontend/
  package.json
  package-lock.json
docs/
  plan.md
  architecture.md
  contracts/                 # OpenAPI contract created in the foundation phase
.github/
  agents/
  workflows/
  pull_request_template.md
```

## Getting started

Prerequisites: .NET SDK 10.0.405, Node.js 24.24.0, npm 11.20.0, Docker,
OpenSSL, and a strong local SQL Server password. The SQL Server 2022 Developer
image is pinned by immutable digest and published only on loopback.

```bash
read -r -s -p "SQL Server SA password (reuse it for this data volume): " MSSQL_SA_PASSWORD
printf '\n'
export MSSQL_SA_PASSWORD
docker run --detach --rm --name project-system-sqlserver \
  --publish 127.0.0.1:1433:1433 \
  --mount source=project-system-sql-data,target=/var/opt/mssql \
  --env ACCEPT_EULA=Y \
  --env MSSQL_SA_PASSWORD="$MSSQL_SA_PASSWORD" \
  mcr.microsoft.com/mssql/server@sha256:aa8b3d8c1fcfbc2613c30c9f47df4cdb83cca7d1af3793809be23d9268dc8aff
for attempt in $(seq 1 60); do
  if docker logs project-system-sqlserver 2>&1 | grep -q 'SQL Server is now ready for client connections'; then break; fi
  sleep 2
done
docker logs project-system-sqlserver 2>&1 | grep -q 'SQL Server is now ready for client connections'
export ConnectionStrings__ProjectSystem="Server=127.0.0.1,1433;Database=ProjectSystem;User Id=sa;Password=${MSSQL_SA_PASSWORD};Encrypt=False;TrustServerCertificate=True"

dotnet tool restore --tool-manifest backend/dotnet-tools.json
dotnet restore backend/ProjectSystem.slnx
dotnet build backend/ProjectSystem.slnx --configuration Release --no-restore
(
  cd backend
  dotnet tool run dotnet-ef database update \
    --project src/ProjectSystem.Infrastructure \
    --startup-project src/ProjectSystem.Api \
    --context ProjectSystemDbContext
)
dotnet run --no-launch-profile --project backend/src/ProjectSystem.Api
```

The API listens on `http://127.0.0.1:5000`. Check
`/health/live` and `/api/v1/health/ready`. It requires
`ConnectionStrings__ProjectSystem`; no database credentials are committed or
configured by default. Keep the API on loopback because this MVP has no
authentication. In a separate terminal, start the Angular app:

```bash
cd frontend
npm ci
npm start
```

Open `http://localhost:4200/projects`. The **Demo / Local API** selector switches
between contract-shaped fixtures and the live project-list endpoint. Live mode
requires the API and SQL Server to be ready. Stop the local SQL container with
`docker stop project-system-sqlserver`; the named data volume is preserved.

## Build and test

```bash
dotnet tool restore --tool-manifest backend/dotnet-tools.json
dotnet build backend/ProjectSystem.slnx --configuration Release
dotnet test backend/tests/ProjectSystem.Tests/ProjectSystem.Tests.csproj --configuration Release
cd frontend
npm ci
npm run build -- --configuration production
npm test -- --watch=false
```

The PR workflow requires both applications, provisions SQL Server, applies EF
migrations, runs backend/frontend builds and tests, and smoke-tests the live API
readiness and project-list endpoints. Missing application files fail the job;
there is no scaffold-detection skip.

## Agent collaboration

| Agent | Responsibility | Tool allowlist |
| --- | --- | --- |
| [Orchestrator](.github/agents/orchestrator.agent.md) | Coordinate assignments, handoffs, and durable execution evidence | Read, search, edit, delegate; selected GitHub issue/PR reads and issue/comment writes |
| [Planner](.github/agents/planner.agent.md) | Dependency-aware plans, decision records, and work-package issues | Read, search, edit; selected GitHub issue read/search/create/update |
| [Frontend developer](.github/agents/frontend-dev.agent.md) | Angular UI, accessibility, frontend tests, assigned PRs | Read, search, edit, execute; issue read and authorized PR creation |
| [Backend developer](.github/agents/backend-dev.agent.md) | C#, API, persistence, backend tests, assigned PRs | Read, search, edit, execute; issue read and authorized PR creation |
| [Validator](.github/agents/validator.agent.md) | Independent integrated-stage acceptance and verification | Read, search, execute; selected localhost browser tools |

The Orchestrator, Planner, and Validator use GPT-6 Sol for complex coordination,
planning, and verification; the frontend and backend developers use GPT-6.1 Terra
for everyday agentic implementation.

No agent gets wildcard tool access, merge, deployment, or repository-administration
authority. GitHub writes are limited to planning/execution issues, evidence
comments, and explicitly authorized developer branch/PR publication in this
repository. The host must configure compatible tools and scoped credentials;
allowlists alone do not grant write access.
Validator has no edit/delegation tools and reports pass, fail, or blocked; its
shell/browser access requires host-enforced source protection, localhost
restrictions, and disposable test databases.
File ownership and command restrictions are instructions, **not a sandbox**;
enforce isolation, credential scope, and approval controls in the agent host.

The planner freezes contracts first and assigns separate backend and frontend
files. Developers work against the same contract in parallel; shared-file changes
return to the planner/orchestrator for a coordinated handoff.
After integration, the orchestrator invokes Validator and routes findings to
developers. Required checks must pass at the assessed revision before dependent
stages advance. CI remains mandatory; release still requires owner approval.

## Durable traceability

Follow [the traceability protocol](docs/traceability.md):
**requirement -> decision -> stage -> work package -> PR -> validation -> release**.
Planner publishes issues using the [issue templates](.github/ISSUE_TEMPLATE/)
and drafts [decision records](docs/decisions/README.md). Orchestrator records
status changes, links PRs, and publishes independent validation reports.
Accepted decisions retain their history; later decisions explicitly supersede
them. Issue closure on PR merge is not a stage-validation pass.

The initial requirement, F0 stage, and foundation-planning package are linked in
[the bootstrap registry](docs/traceability.md#published-bootstrap-artifacts).
They do not start an automation or represent a complete implementation backlog.
`docs/plan.md` remains the roadmap, while GitHub issues and reviewed decisions
provide durable execution state.

## Contribution and SDLC

Use the [PR template](.github/pull_request_template.md) to record requirements,
design decisions, verification, operational impact, and rollout/rollback.
Keep changes scoped to one planned work package. Do not merge unresolved contract
changes or claim tests passed when they were skipped.

## License

To be selected by the project owner before distribution.
