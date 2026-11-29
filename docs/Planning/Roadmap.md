# PLN-002 — Roadmap and approval gates
Revision 0.3 follow-up | [Provisional G0 authorized](OwnerReview.md#g0-readiness-assessment)

## Phase 0 — Complete specification
S00 Approve charter and index. S01 Audit reference hardware and evidence. S02 Define cross-cutting clock/signal/architecture semantics. S03 Complete detailed component contracts in dependency groups. S04 Define public API, instruments and validation. S05 Write granular implementation work packages and traceability matrix. S06 Conduct independent consistency review and obtain explicit owner approval.

**Gate G0** is specification approval and requires explicit owner approval before production coding or project scaffolding. The specifications must identify mandatory requirements, select reference hardware, cite applicable sources, define interfaces and timing, provide concrete validation plans with expected outcomes and oracles, and order the implementation work packages. Approve the architecture and resolve issues that materially prevent a coherent implementation contract. An actionable default with documented evidence and limits can close a specification item despite residual hardware uncertainty. Implementation test execution and results belong to the implementation gates.

For the current unattended session the owner explicitly delegated conditional authority to record a provisional G0 decision on the owner's behalf. Apply the full G0 criteria above and consult the [temporary delegation](OwnerReview.md#unattended-session-authorization) for the session boundary.

## Phase 1 — Foundations
M01 Library structure and simple bit utilities. M02 Clock, execution and lifecycle. M03 Memory, motherboard interconnects and bus resolution. M04 Headless inspection and deterministic test harness. Gate G1: simple digital components connected and validated at edge resolution.

## Phase 2 — CPU and cartridge
M05 CPU state/ALU/data paths. M06 Sequencing, opcodes, reset/interrupts. M07 2A03 clock/I/O integration. M08 NROM and headless programs. Gate G2: independently verified CPU and memory bus behavior. DMA interfaces must be co-designed with Phase 3, and integrated DMA verification cannot be declared complete prematurely.

## Phase 3 — Complete hardware
M09 PPU timing/registers/rendering. M10 APU digital channels/frame counter. M11 DMA arbitration, controller I/O, full motherboard integration. M12 End-to-end reference validation with both NROM sizes and both fixed nametable wirings. Gate G3: complete initial supported console behavior within declared scope and reviewed evidence limitations.

## Phase 4 — Interfaces and release
M13 Game frontend (no speed requirement). M14 Independent front panel, logic analyzer, explorer and memory inspector. M15 Combined workbench and release review. Diagnostics/CLI needed for earlier validation may be implemented earlier under approved contracts. Gate G4: initial canonical reference release, documentation, tests, and the Donkey Kong and Super Mario Bros. demonstrations.

The owner approved publishing the optimized preview and the subsequent $2004 correction. The repository preserves the original performance baseline, the optimized pre-correction baseline and the corrected 147/147 AccuracyCoin baseline. The owner ended autonomous implementation after the correction preview. Subsequent refinement proceeds through collaborative source review. [Owner review and outstanding G1–G4 decisions](OwnerReview.md#release-review) · [Corrected behavioral baseline](../Validation/AccuracyCoinOamData.md)

Implementation gates assess the implemented behavior, verification results and applicable VAL-012 source review for their milestones. Full reference conformance requires verification of all applicable mandatory requirements. The owner may approve an experimental or incomplete release with documented limitations and qualified claims. [Validation and release rules](../Validation/ValidationStrategy.md#release-rules)

## Beyond initial project
Subsequent cartridge hardware expansion covers the Nintendo Tetris (USA) MMC1 board under its own approved contract and tests. Other future work includes optional performance-oriented forks, additional boards/revisions and physical instrument interfaces. No optimization work in the initial roadmap. A derivative may relax accuracy/readability if documented and separate from canonical implementation.

## Change control
When evidence contradicts a spec, create a decision request with affected requirements, evidence, proposed correction, impact on tasks/tests, and owner approval. Keep prior revisions traceable. Changes after G0 are allowed, not hidden. No agent silently alters the architecture to resolve an implementation problem.

The project owner has final approval authority for architectural decisions, scope changes, permitted fidelity abstractions, and milestone gates.
