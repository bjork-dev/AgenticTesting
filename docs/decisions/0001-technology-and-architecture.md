# ADR-0001: Technology and architecture baseline

## Status and provenance

- Status: Accepted by project-owner direction; documentation is pending PR review.
- Recorded date: 2026-12-12
- Decision owner / approver: Project owner
- Approval source: Owner's setup requests in the project session. No separate
  public approval comment exists yet; do not treat this as a recorded GitHub review.
- Requirement / stage / work packages:
  [REQ-001](https://github.com/bjork-dev/AgenticTesting/issues/3),
  [STAGE-F0](https://github.com/bjork-dev/AgenticTesting/issues/4), and
  [WP-F0-01](https://github.com/bjork-dev/AgenticTesting/issues/5).
- Implementation PRs: [Blueprint PR](https://github.com/bjork-dev/AgenticTesting/pull/2);
  no application implementation PR exists yet.
- Supersedes / superseded by: None

## Context

The owner wants a general-purpose personal project system with effort estimates,
observable delivery forecasts, and suggestions from similarly tagged completed
tasks. The owner selected the backend/frontend technologies and later specified
SQL Server and architectural/UI conventions.

## Options considered

The initial plan proposed SQLite and left the database open; owner direction
replaced that proposal with Microsoft SQL Server. No comparative database,
framework, or UI-library benchmark was performed. Other technologies are not
approved alternatives merely because they could satisfy the requirements.

## Decision and rationale

Use C# / ASP.NET Core, DDD, use-case-oriented vertical slices, and Entity Framework
Core with Microsoft SQL Server. Use Angular with signal-based reactivity and
ZardUI components. These choices implement explicit owner preferences.

[The architecture](../architecture.md) describes the planned modular monolith,
aggregate boundaries, persistence mappings, and UI composition. Detailed host,
access-model, version, and algorithm choices remain foundation decisions; this
record does not claim those proposals have been approved.

## Consequences and verification

SQL Server requires explicit local/CI provisioning, compatible EF mappings,
concurrency verification, and backup/restore planning. ZardUI requires checking
Angular/Tailwind compatibility and reviewing included component sources.
DDD/vertical-slice boundaries and shared-file ownership constrain parallel work.

Verify these choices through the F0 foundation decisions, scaffold/CI checks,
and independent stage validation. No application has yet been built or evaluated.
