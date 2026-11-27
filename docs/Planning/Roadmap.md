# PLN-002 — Roadmap and approval gates
Revision 0.3 | Planning only

## Phase 0 — Complete specification (current)
S00 Approve charter and index. S01 Audit reference hardware and evidence. S02 Define cross-cutting clock/signal/architecture semantics. S03 Complete detailed component contracts in dependency groups. S04 Define public API, instruments and validation. S05 Write granular implementation work packages and traceability matrix. S06 Conduct independent consistency review and obtain explicit owner approval.

**Gate G0:** No production code before approval. All mandatory requirements identified; exact hardware selected; evidence pinned; clock semantics and inter-component contracts approved; all required subsystem specs and test plans complete; work packages ordered; unknowns documented and blockers dispositioned; no unresolved architectural blockers. Unknowns requiring future experiments are explicitly bounded and approved, not silently guessed.

## Phase 1 — Foundations (future, provisional ordering)
M01 Library structure and simple bit utilities. M02 Clock, execution and lifecycle. M03 Memory, motherboard interconnects and bus resolution. M04 Headless inspection and deterministic test harness. Gate G1: simple digital components connected and validated at edge resolution.

## Phase 2 — CPU and cartridge
M05 CPU state/ALU/data paths. M06 Sequencing, opcodes, reset/interrupts. M07 2A03 clock/I/O integration. M08 NROM and headless programs. Gate G2: independently verified CPU and memory bus behavior. DMA interfaces must be co-designed with Phase 3, and integrated DMA verification cannot be declared complete prematurely.

## Phase 3 — Complete hardware
M09 PPU timing/registers/rendering. M10 APU digital channels/frame counter. M11 DMA arbitration, controller I/O, full motherboard integration. M12 End-to-end reference validation and any required selected Tetris cartridge board. Gate G3: complete supported console behavior within declared scope and reviewed evidence limitations.

## Phase 4 — Interfaces and release
M13 Game frontend (no speed requirement). M14 Independent front panel, logic analyzer, explorer and memory inspector. M15 Combined workbench and release review. Diagnostics/CLI needed for earlier validation may be implemented earlier under approved contracts. Gate G4: canonical reference release, documentation, tests and selected game demonstrations.

## Beyond initial project
Optional performance-oriented forks, additional boards/revisions and physical instrument interfaces. No optimization work in the initial roadmap. A derivative may relax accuracy/readability if documented and separate from canonical implementation.

## Change control
When evidence contradicts a spec, create a decision request with affected requirements, evidence, proposed correction, impact on tasks/tests, and owner approval. Keep prior revisions traceable. Changes after G0 are allowed, not hidden. No agent silently alters the architecture to resolve an implementation problem.
