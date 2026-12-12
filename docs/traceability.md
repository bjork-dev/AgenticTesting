# Durable planning and traceability

GitHub issues, reviewed repository documents, PRs, and validation reports form the
system of record. Agent conversations and local session state are working context,
not the only copy of a requirement, decision, blocker, or acceptance result.

The traceability chain is:

**Requirement -> decision -> stage -> work package -> PR -> validation -> release**

This is the execution protocol for the agent profiles, not a running automation.
It does not start development, create a backlog, or authorize deployment by itself.

## Published bootstrap artifacts

| Key | GitHub artifact |
| --- | --- |
| REQ-001 | [Project-system requirement](https://github.com/bjork-dev/AgenticTesting/issues/3) |
| STAGE-F0 | [Foundation stage gate](https://github.com/bjork-dev/AgenticTesting/issues/4) |
| WP-F0-01 | [Foundation-planning package](https://github.com/bjork-dev/AgenticTesting/issues/5) |

These are the initial durable planning artifacts, not a complete implementation
backlog. Read their live state before dispatch. The foundation package is proposed
and must resolve approvals/contracts before dependent developer packages are ready.

## Artifact ownership

| Artifact | Owner | Required content |
| --- | --- | --- |
| Requirement issue | Planner; owner approves scope | Stable ID, user need, acceptance criteria, exclusions, linked decisions/stages |
| ADR in `docs/decisions/` | Planner drafts; owner approves material decisions | Context, alternatives, rationale, status, approval, consequences, supersession |
| Stage issue | Planner creates; Orchestrator maintains | Stage ID, work packages, prerequisites, exit criteria, validation reports |
| Work-package issue | Planner | Stable ID, requirement/stage links, dependencies, role/path ownership, contract revision, acceptance and verification |
| Implementation PR | Assigned developer | Work-package link, decision links, contract changes, evidence, rollout/rollback |
| Validation report comment | Orchestrator publishes Validator's result | Exact revision, criteria/results, commands/outcomes, defects, gaps, verdict |
| Remediation issue | Orchestrator | Failed criterion/report, reproduction, expected behavior, owning developer |

Use the templates in `.github/ISSUE_TEMPLATE/`. Each criterion gets a stable ID
such as `AC-1`; refer to it in PR evidence, findings, and validation reports.
Use repository-qualified references for cross-repository links.

## Identity and duplicate prevention

Use stable artifact keys, for example `REQ-001`, `STAGE-V1`, and `WP-B1-01`.
Include the key in the issue title and body. These keys describe identity, not
priority or an invented schedule.

Before creating an artifact, search existing open and closed issues for its key,
then read candidate bodies. Resume/update a matching artifact; do not recreate a
closed package to hide failure or supersession. After an uncertain write result,
reconcile against GitHub before retrying. Report permissions/network failures
explicitly and retain the proposal for authorized publication.

Read live content before updates. Preserve author-written sections, approvals,
and prior evidence. After publication, read back the artifact and record its URL.
Search indexes can lag; when identity is uncertain, inspect recent issues rather
than treating an empty search as proof that creation did not succeed.

## Planning and execution lifecycle

1. Planner creates requirement and stage issues for the approved scope, then
   bounded work-package issues using the templates. Do not publish speculative
   commitments as approved work; mark unresolved assumptions and decisions.
2. Planner links each package to requirements, ADRs, stage, and actual dependency
   issues. Include exclusive paths and the exact contract revision. Stage issues
   link back to their packages; requirements link to implementing packages.
3. Orchestrator dispatches ready packages only after their approvals/prerequisites
   are satisfied. Record role ownership even when an agent has no GitHub account.
   Use assignees only for actual authorized users; do not invent agent usernames.
4. The developer implements the assigned package in its authorized working copy
   and publishes a bounded PR when the assignment explicitly authorizes it.
   Use `Closes #...` for a work package only when the PR completes all of its
   acceptance criteria. Use non-closing links for requirements, stage gates,
   ADRs, and packages that are only partially implemented.
5. Developers record actual verification evidence in the PR. Orchestrator links
   the PR from the work-package issue and records handoffs and material changes.
  After merge, Orchestrator reconciles each linked package issue: mark it
  integrated and close it when all package acceptance criteria are complete;
  otherwise keep it open, reopening it if the merge auto-closed it, and record
  the remaining work and current status.
6. Validator checks the exact integrated revision. Orchestrator publishes its
   report on the stage issue and links it from related packages/PRs. Failed
   criteria produce linked remediation issues; fixes get their own PR evidence.
7. Orchestrator records a stage pass only when all exit criteria and required
   checks pass at the assessed revision. Fail or blocked prevents dependent work
   from advancing. Owner approval is still required for release.

GitHub may close a work package automatically when its PR merges. That records
implementation integration, **not stage acceptance**. Keep stage issues open
until independent validation passes. Reopen or create explicitly linked
remediation work when defects remain; never erase the original implementation.
Do not treat every merged PR as completion: a partial PR must not close its
work-package issue, and a merged package must not close its requirement or stage
issues.

Track package status in the issue body: proposed, ready, in progress, in review,
integrated, or blocked. Track stage status separately: pending, validating, pass,
fail, or blocked. Record timestamped transition comments with actor/role, reason,
relevant revision, and links. Closing an issue alone is not a validation verdict.

Milestones and labels are optional views, not the only copy of stage/dependency
state. Use existing milestones when configured; owner/admin bootstrap creates
new milestones or labels. Do not expand agent administration permissions for
dashboard convenience. GitHub Projects is optional and not required.

## Decisions and changes

Follow [the ADR convention](decisions/README.md). Record material architecture,
domain-rule, API, dependency, access, scope, and release decisions when made.
Small implementation choices can be recorded in their work-package/PR rationale;
do not create an ADR for every local variable or formatting choice.

Only a documented owner approval changes a material ADR from proposed to accepted.
Store an approval URL or reviewed commit when available; do not invent approval
provenance. Supersede accepted decisions through a new ADR and retain the old
context. Link the change issue, affected packages/PRs, and required revalidation.
Never rewrite acceptance criteria merely to turn a failure into a pass.

## Validation report format

Publish each run as a new comment; do not overwrite prior results.

```text
Validation key: VAL-<stage>-<run>
Stage / packages / PRs: <links>
Assessed source revision: <full commit SHA>
Contract revision: <full commit SHA or version>
Validator role and report time: <identity / UTC timestamp>
Environment: <isolated services and relevant versions; no secrets>
Criteria: <AC ID | expected | observed | pass/fail/blocked | evidence link>
Commands: <exact command | outcome | durable log/artifact link when available>
Skipped checks and evidence gaps: <details, or none>
Findings and remediation: <linked issues, or none>
Verdict: <pass / fail / blocked>
```

Orchestrator preserves Validator's results and identifies itself as the publisher,
not as the independent assessor. Link CI runs and artifacts where available, but
retain essential results in the comment because logs/artifacts can expire.
Redact credentials and sensitive task data; traceability is not permission to
publish secrets.

## Permissions and restart behavior

Planner may read/search and create/update planning issues in this repository.
Orchestrator may update execution issues and publish report/status comments.
Neither receives wildcard GitHub access, merge/deployment authority, milestone
administration, or permission to change another repository.

The host must configure compatible GitHub tools and repository-scoped issue-write
credentials. Tool aliases do not grant token scopes; read-only default connectors
will not publish issues. If a required write tool/credential is unavailable, mark
publication blocked rather than bypassing permissions with a shell or other tool.

Developer PR publication must be authorized by the work assignment and scoped to
its branch/repository; no force push or automatic merge. Validator remains without
GitHub write tools. The host enforces source/database/browser isolation.

On restart, read stage issues, dependency issues, ADRs, open PRs, and the latest
validation reports. Reconcile merged/closed state and assessed revisions before
dispatching work. Never infer success from an idle agent or a closed issue alone.
