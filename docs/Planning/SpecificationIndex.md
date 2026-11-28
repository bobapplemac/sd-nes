# PLN-001 — Master specification index and documentation plan
Revision 0.3 | Proposed coverage inventory

This index describes coverage units, not a quota of files. Consolidate coherent topics; split only when a document becomes hard to review or a task cannot be bounded. Detailed hardware references are incorporated by reference, not rewritten. Keep enduring contracts and rationale in docs; source eventually becomes the detailed executable explanation.

| Coverage ID | Deliverable | Depends on | Completion condition |
|---|---|---|---|
| PRJ-001 | Charter / requirements / reference policy | Owner discussion | Approved scope and priorities |
| PRJ-002 | Coding standards and agent rules | PRJ-001 | Readability criteria, change control and examples |
| PRJ-003 | Reference hardware definition | RES-001 | Exact board, chips, peripherals, game targets |
| RES-001 | Source catalog and findings | PRJ-001 | Audited pinned sources and gaps |
| ARC-001 | Ownership / module boundaries | PRJ-001, PRJ-003 | Component interfaces and responsibility diagram |
| ARC-002 | Clock and timing | PRJ-003, RES-001 | Verified phases and stepping semantics |
| ARC-003 | Signals and bus model | PRJ-003, RES-001 | Widths, drive and resolution contracts |
| ARC-004 | Execution and propagation | ARC-002/003 | Explicit sampling/update/settling semantics |
| ARC-005 | Motherboard / power / reset | ARC-002/003/004, HW-001 | [Logical wiring](../Hardware/MotherboardEvidence.md) and [lifecycle](../Architecture/MachineApi.md) |
| ARC-006 | Determinism / input handling | ARC-004 | [Ordered timestamped inputs and initial state](../Architecture/MachineApi.md#lifecycle-and-deterministic-execution) |
| ARC-007 | Library API / observation / frontend integration | ARC-001/004/006 | [Operations and consumer isolation](../Architecture/MachineApi.md#public-operations) |
| HW/CPU/SOC/APU/PPU/CART/IO | All rows in docs/Hardware/SubsystemPlan.md | PRJ-003, RES-001, relevant ARC | Approved component contracts and verification |
| UI-001–008 | All frontend contracts | ARC-007 draft | Defined features, input/output and tests |
| VAL-001–012 | Validation coverage | Relevant hardware/ARC/UI | Concrete tests, independent evidence, pass criteria and owner source review |
| PLN-002 | Roadmap and dependencies | All specs | Ordered milestones and gates |
| PLN-003 | [Implementation work packages](ImplementationBacklog.md) | All specs and validation | Bounded tasks with prerequisites and acceptance |
| PLN-004 | Decision and uncertainty register | Continuous | All blockers resolved or scoped explicitly |
| PLN-005 | Readiness review | All above | Owner approval before production development |

## Dependency management
Some specs must be co-designed (e.g. API and frontend, DMA and CPU/APU, PPU and cartridge). Treat such groups as joint review units, not cyclic task dependencies. Detailed requirements are authoritative in their owning spec; other specs reference IDs. Do not duplicate requirements just to fill a template.

P15 produces the ARC-007 draft for P16. P16 applies it to the frontend contracts and feeds back any interface gaps. Approve ARC-007 and UI-001–008 together after reconciling both drafts.

## Definition of a complete detailed spec
Identity/revision/status, scope, evidence, numbered requirements, interfaces, state mapping, execution semantics, abstractions, validation, dependencies, open issues and change history. For UI or governance omit irrelevant hardware fields. A separate task catalog must map requirements to tasks and tests, and an independent review must identify gaps/contradictions. The current documents are seed baselines, not completed versions of the rows above.
