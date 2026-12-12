# ADR-0002: Foundation contract and MVP policies

## Status and provenance

- Status: Accepted by project-owner direction; documentation is pending PR review.
- Recorded date: 2026-12-12
- Decision owner / approver: Project owner
- Approval source: Owner selections in the project session on 2026-12-12; no separate public approval comment exists.
- Requirement / stage / work packages:
  [REQ-001](https://github.com/bjork-dev/AgenticTesting/issues/3),
  [STAGE-F0](https://github.com/bjork-dev/AgenticTesting/issues/4), and
  [WP-F0-01](https://github.com/bjork-dev/AgenticTesting/issues/5)
- Implementation PRs: Pending
- Supersedes / superseded by: None

## Context

F0 must settle the access model, runtime and database baselines, scheduling
policy, and historical-suggestion eligibility before developers implement the
walking skeleton. The API contract is
[`docs/contracts/openapi.yaml`](../contracts/openapi.yaml).

## Options considered

The project plan and architecture describe the alternatives and tradeoffs for
modular-monolith architecture, SQL Server, forecasting, and normalized tags.
The decisions below use the owner's selections; version checks use the upstream
support and package metadata available on the recorded date.

## Decision and rationale

- **Access:** The MVP API is local-only, bound to loopback, with no user
  authentication. It must not be exposed on a network interface. Any network
  access requires a separately approved authenticated access design.
- **Database:** Use SQL Server 2022 Developer in the official SQL Server
  container for local development and CI. It is for non-production use.
- **Backend runtime:** Pin .NET SDK 10.0.405 and use .NET / ASP.NET Core / EF
  Core 10.0.16, retaining the plan's .NET 10 LTS baseline.
- **Frontend runtime:** Pin Node.js 24.24.0 and Angular 22.3.3 with Angular CLI
  22.3.1. Use Tailwind CSS 4.3.5 and Zard CLI 1.13.1. Zard's CLI documentation
  requires Tailwind CSS 4 and describes source-copied components; the Angular
  and Zard combination must pass a scaffold compatibility check in U0 before
  feature work.
- **Scheduling:** Use the project calendar in its required IANA timezone.
  Defaults are Monday through Friday, 09:00–17:00 local time. Schedule one
  dependency-ready task at a time, oldest-created first, breaking ties by task
  ID. Consume effort within available working intervals and the daily capacity;
  work can continue in a later interval or working day. Do not double-book
  capacity.
- **Forecast uncertainty:** Sample each remaining task's effort from a
  triangular distribution bounded by its optimistic and pessimistic estimates,
  with the likely estimate as the mode. Assume independent task effort samples.
  Label the PERT weighted expected effort separately; do not present it as a
  delivery date or as the simulation mean. Report P50, P80, and P95 finish dates
  using nearest-rank quantiles. Persist the effective bounded simulation sample
  count with each snapshot alongside its seed and algorithm version so replay
  uses the same inputs.
- **Historical suggestions:** Consider only completed tasks in the same
  workspace with positive recorded actual effort, captured completion-time tags,
  and no match to the target task. Compare normalized key/value tags with equal
  weights using Jaccard overlap. Return a suggestion only when at least five
  tasks each score at least 0.5; otherwise return an explicit insufficient-data
  result. Suggestions apply to not-started tasks only. Acceptance creates an
  immutable estimate revision using eligible actual-effort P25, median, and P75
  as optimistic, likely, and pessimistic hours; use linear interpolation for
  empirical percentiles, then round to 0.0001 hours with midpoint-away-from-zero
  rounding before returning or persisting the accepted estimate. Suggestions
  never change an estimate without user acceptance.
- **Task lifecycle:** Tasks transition from `notStarted` to `inProgress` or
  `completed`, and from `inProgress` to `completed`. Completed tasks are
  terminal in the MVP; archival preserves their history.
- **Contract conventions:** Use `/api/v1`, decimal hours, UTC RFC 3339
  timestamps, IANA timezone identifiers for calendars, opaque ETags for
  optimistic concurrency, bounded cursor pagination, and RFC 9457 Problem
  Details. Contract examples use loopback and do not authorize network exposure.

## Consequences and verification

The loopback-only design is suitable only for the single-user local MVP. Do not
bind to `0.0.0.0`, publish a network listener, trust arbitrary `Host` or
`Origin` values, or configure permissive CORS. B0 must restrict browser origins
to the local frontend and reject cross-origin mutations. SQL Server container
licensing and terms must be followed; production hosting and licensing are not
decided here. CI must use disposable databases and non-production credentials.
The SQL Server container image should be pinned to a reviewed immutable image
reference when B0 adds provisioning.

The frontend versions are a selected baseline, not a passed compatibility
test. U0 must run the Zard setup against the pinned Angular/Tailwind versions
and document the result before feature work. B0/U0 must implement and test the
contract; Validator must independently verify the integrated walking skeleton
at V0. No application scaffold or runtime verification is claimed by this ADR.

Version source checks on 2026-12-12:

- [.NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
  and [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [Node.js release status](https://nodejs.org/en/about/previous-releases)
- [Angular version compatibility](https://github.com/angular/angular/blob/main/adev/src/content/reference/versions.md)
- npm metadata for `@angular/core`, `@angular/cli`, `tailwindcss`, and `zard-cli`
- [Zard CLI README](https://github.com/zard-ui/zardui/tree/master/packages/cli)
