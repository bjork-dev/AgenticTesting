# Decision records

Use ADRs for material decisions and link them from requirement/work-package
issues and implementation PRs. See [the traceability protocol](../traceability.md).

| ID | Decision | Status |
| --- | --- | --- |
| [ADR-0001](0001-technology-and-architecture.md) | Technology and architecture baseline | Accepted by owner direction; recorded for PR review |
| [ADR-0002](0002-foundation-contract.md) | Foundation contract and MVP policies | Accepted by owner direction; recorded for PR review |

Create new records as `NNNN-short-title.md` using [the template](template.md).
Allocate the next unused number under a single Planner owner. Accepted records
retain their original rationale; a later decision references and supersedes them.
Update the index and the old record's supersession link without erasing history.

Status is proposed, accepted, rejected, or superseded. Record the decision date,
approver, approval source, and relevant issues/PRs. A proposed ADR is not approval
to implement a breaking or materially different design.
