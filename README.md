# AgenticTesting

## Project system

A general-purpose system for creating, administering, and forecasting projects.
Software delivery is the initial use case, but projects, tasks, and metadata must
not depend on software-specific concepts.

**Status:** F0 foundation contract and decision records are drafted; no backend
or frontend has been scaffolded, and F0 has not passed independent review.
See [the implementation plan](docs/plan.md) for milestones and parallel work,
and [the architecture](docs/architecture.md) for design boundaries.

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
[ADR-0002](docs/decisions/0002-foundation-contract.md). Verify
Zard/Angular/Tailwind compatibility in U0 before feature work. The MVP API must
remain bound to loopback; network exposure requires an approved authenticated
design. Production SQL Server hosting/licensing remains a release decision.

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

The following commands become usable after the foundation milestone creates the
application. They are not installation instructions for an existing application.

Prerequisites: .NET 10 SDK, Node.js 24, npm, and a provisioned Microsoft SQL Server
instance. Local and CI database provisioning is defined during scaffolding.

```bash
dotnet restore backend/ProjectSystem.slnx
dotnet run --project backend/src/ProjectSystem.Api
```

In another terminal:

```bash
cd frontend
npm ci
npm start
```

Before marking this section ready, document the actual local URLs, database
initialization/migration commands, configuration keys, and authentication setup.
Keep secrets outside the repository; provide sanitized configuration examples.

## Build and test

After scaffolding:

```bash
dotnet build backend/ProjectSystem.slnx --configuration Release
dotnet test backend/ProjectSystem.slnx --configuration Release --no-build
cd frontend
npm ci
npm run build -- --configuration production
npm test -- --watch=false
```

The PR workflow runs on PR creation, reopening, and new commits. New runs cancel
older runs for the same PR. During this planning-only stage it reports missing
application directories and skips their jobs; **this is not application
validation**. Once a directory exists, its job requires the planned scaffold and
tests and fails for missing files. Do not treat a skipped job as release evidence.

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
