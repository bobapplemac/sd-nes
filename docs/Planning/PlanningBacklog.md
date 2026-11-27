# PLN-003 — Planning work packages
Revision 0.3 | Initial assignments; no production coding

This is the first actionable backlog for a planning agent. Each row is a planning task, not an implementation authorization. Detailed implementation tasks are produced at P18–P20 after research, not invented now.

| ID | Assignment | Prerequisites | Deliverable / acceptance |
|---|---|---|---|
| P01 | Review seed package | None | Owner review, inconsistencies and scope questions recorded; confirm Rev 0.3 decisions and repository context |
| P02 | Select reference board/chips | P01 | Evidence-backed NES-001 board/chip comparison (CPU-06/G/G-0 candidate), owner-approved exact target; do not reopen settled console scope without evidence |
| P03 | Audit documentation and test sources | P01 | Pinned source register, licenses, limitations and conflicts |
| P04 | Confirm game editions/cartridge boards | P02/P03 | Exact supported board configurations and scope approval |
| P05 | Study oscillator and derived clock timing | P02/P03 | Sourced edge/phase table, sampling points and known uncertainty |
| P06 | Study motherboard wiring and memory | P02/P03 | Pin map, decode truth tables, memory contracts, normal CPU/PPU reset behavior without CIC authentication, expansion omission and abstraction evidence |
| P07 | Define signal resolution | P06 | Drive masks, open bus, contention and partial-driver semantics |
| P08 | Define execution semantics | P05/P07 | Explicit edge sequence, simultaneous sampling and settling rules, acceptance cases |
| P09 | Specify CPU core | P05/P08 | State and interface tables, instruction/timing references, opcode coverage, tests |
| P10 | Specify 2A03 and DMA | P09/P06 | Clock/I/O, IRQ and DMA arbitration contract, joint review with P11/P12 |
| P11 | Specify APU | P05/P08 | Channel/state contracts and independently sourced timing tests; joint DMA review |
| P12 | Specify PPU | P05/P08/P06 | Raster, memory, rendering, register/NMI contracts and timing tests; joint DMA review |
| P13 | Specify cartridges/controllers | P04/P06/P07 | Board and controller contracts with tests; PPU and CPU interface review |
| P14 | Finalize library ownership and lifecycle | P08–P13 | Component ownership, reset/power, input determinism and execution control |
| P15 | Specify instrumentation/API | P14 | Coherent snapshots, non-invasive inspection, trace semantics and observer handling |
| P16 | Specify frontends | P15 | Shared contracts and deliverables, review against API |
| P17 | Finalize validation plan | P09–P16 | Concrete fixtures/oracles, coverage and independent test expectations |
| P18 | Write implementation tasks | P17 | Bounded tasks per requirement and interface, no production code |
| P19 | Build traceability and dependency graph | P18 | Every requirement mapped to verification and work package; no cycles among tasks |
| P20 | Independent review and readiness gate | P19 | Gap/contradiction review, corrections, explicit owner approval |

P10–P12 are a joint review group; provisional documents can proceed independently but approval is collective. Similar joint review for P15/P16. Agent should report blockers rather than guess.

## Implementation task template (future)
- ID, title, status, owning subsystem and milestone.
- Governing requirement IDs, exact source sections and prerequisite task IDs.
- Objective and explicitly excluded behavior.
- Approved interface/state/timing mapping to implement; files affected (if known).
- Verification: fixtures, inputs, expected outputs/traces, independent evidence and coverage.
- Definition of done: passing tests, review of readability and architecture, documentation of deviations, no unrelated changes.
- Output report: changes, tests actually executed, failures, remaining issues.

## Example (not an approved task)
CPU arithmetic unit: implement documented binary add operation, not instruction sequencing; exhaustive operands/carry combinations and independently calculated expected result/carry/overflow. State boundaries, decimal variant behavior and exact flags must be resolved in CPU specification first. Do not begin coding this example.
