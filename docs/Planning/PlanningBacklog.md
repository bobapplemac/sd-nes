# PLN-003 — Planning work packages
Revision 0.3 | Initial assignments; no production coding

This is the first actionable backlog for a planning agent. Each row is a planning task, not an implementation authorization. Detailed implementation tasks are produced at P18–P20 after research, not invented now.

| ID | Assignment | Prerequisites | Deliverable / acceptance |
|---|---|---|---|
| P01 | Review seed package | None | Complete. Owner reviewed the baseline and approved the corrections recorded in the revision history. |
| P02 | Select reference board/chips | P03 | Complete. Owner approved NES-CPU-07 / RP2A03G / RP2C02G-0 on 2026-11-27 (D09). |
| P03 | Audit documentation and test sources | P01 | Complete. [Evidence audit](../Research/P03EvidenceAudit.md) records source pins, permissions, applicability, limitations and the recommendation for P02. |
| P04 | Confirm game editions/cartridge boards | P02/P03 | Complete for scope and fixture identification. See [cartridge scope and verified metadata](../Hardware/CartridgeScope.md). The later MMC1 reference specimen remains an expansion decision. |
| P05 | Study oscillator and derived clock timing | P02/P03 | [Planning baseline complete](../Architecture/ClockEvidence.md). Owner accepted the deterministic phase baseline and documented M2 timing under D10. |
| P06 | Study motherboard wiring and memory | P02/P03 | [Planning baseline complete](../Hardware/MotherboardEvidence.md). Owner accepted digital reset and RAM defaults under D10, with hold length provisional pending component contracts. |
| P07 | Define signal resolution | P06 | [Complete](../Architecture/SignalResolution.md). D11 approved for drive, retention, contention and partial drivers. |
| P08 | Define execution semantics | P05/P07 | [Complete](../Architecture/ExecutionBaseline.md). D10/D11 approved, with [targeted SRAM boundary validation](../Validation/ValidationStrategy.md#sram-and-shared-bus-ordering). |
| P09 | Specify CPU core | P05/P08 | [Planning baseline complete](../Hardware/CpuCorePlan.md), including [reset sequencing](../Hardware/CpuResetSequence.md), interrupt polling and entry, undocumented opcode defaults and VAL-CPU-001–007. P10 owns integration of core advancement, sampling and DMA. |
| P10 | Specify 2A03 and DMA | P09/P06 | [Initial contract](../Hardware/Rp2A03Plan.md) covers clocks, I/O, DMA, reset and the earlier RP2A03G stop baseline. |
| P11 | Specify APU | P05/P08 | [Initial contract](../Hardware/ApuPlan.md) covers register and channel state, frame timing, reset and local priorities. P10 identifies shared $4015 and IRQ boundaries. |
| P12 | Specify PPU | P05/P08/P06 | [Initial contract](../Hardware/PpuPlan.md) covers ownership, raster, CPU register and VRAM port timing, rendering, warmup and the vblank race baseline. |
| P13 | Specify cartridges/controllers | P04/P06/P07 | [Initial contract](../Hardware/CartridgeScope.md#nrom-board-wiring) covers physical NROM wiring, image validation and controller pin behavior. |
| P14 | Finalize library ownership and lifecycle | P08–P13 | [Lifecycle and deterministic inputs](../Architecture/MachineApi.md#lifecycle-and-deterministic-execution). |
| P15 | Specify instrumentation/API | P14 | [Machine API and observation](../Architecture/MachineApi.md#public-operations). |
| P16 | Specify frontends | P15 | [Frontend contract](../Frontends/FrontendPlan.md) aligned with the machine API, with directed acceptance. |
| P17 | Finalize validation plan | P09–P16 | [Standard suite and external oracles](../Validation/ValidationStrategy.md#standard-suite-and-external-oracles), plus component-level cases and owner VAL-012 acceptance. |
| P18 | Write implementation tasks | P17 | [I01–I21](ImplementationBacklog.md) with deliverables, prerequisites, validation and source walkthroughs. |
| P19 | Build traceability and dependency graph | P18 | [Requirements traceability](../Validation/RequirementsTraceability.csv) and ordered package graph. |
| P20 | Independent review and readiness gate | P19 | [Provisional G0 authorized](OwnerReview.md#g0-readiness-assessment) under the temporary owner delegation. Proceed to I01. Final owner VAL-012 acceptance is still required for implemented source. |

P10–P12 are a joint review group. Provisional documents can proceed independently and approval is collective. P15 supplies the API draft for P16, then both contracts are reviewed together. Report blockers and evidence gaps for review.

## Implementation task template (future)
- ID, title, status, owning subsystem and milestone.
- Governing requirement IDs, exact source sections and prerequisite task IDs.
- Objective and explicitly excluded behavior.
- Approved interface/state/timing mapping to implement; files affected (if known).
- Verification: fixtures, inputs, expected outputs/traces, independent evidence and coverage.
- Definition of done includes passing tests, applicable VAL-012 source review, documented deviations and a focused change. Identify final owner source review for major modeled hardware components at the applicable gate.
- Output report: changes, tests actually executed, failures, remaining issues.

## Example (not an approved task)
CPU arithmetic unit: implement documented binary add operation, not instruction sequencing; exhaustive operands/carry combinations and independently calculated expected result/carry/overflow. State boundaries, decimal variant behavior and exact flags must be resolved in CPU specification first. Do not begin coding this example.
