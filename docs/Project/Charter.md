# PRJ-001 — Project charter
Revision 0.3 | Owner-directed baseline for review

## Vision
Build a deterministic, understandable and inspectable reference implementation of the NES as an idealized digital hardware system. Model registers, functional units, signals, buses, clock relationships and interactions between components. The machine runs while users inspect its signals and internal state. Games demonstrate the collective behavior of the modeled hardware.

The human-readable source code is a primary project deliverable, of equal or greater importance than its compiled executable form. It must serve as a living, executable technical reference for the NES's digital architecture and operation. A reader should be able to learn how the modeled machine works from the source alone, without compiling or running it.

## Priorities
Correctness and readability are primary, followed by simplicity, observability and structural fidelity wherever feasible. Performance is explicitly deferred. No minimum frame rate, throughput budget, performance benchmark gate, optimization prototype or alternate fast path belongs in initial development.

## Requirements
| ID | Requirement |
|---|---|
| PRJ-R001 | Implement the canonical reference in C# on .NET 10 (`net10.0`) with a self-contained, headless-capable library. |
| PRJ-R002 | Model major physical chips as independent components; use logical motherboard wiring and ancillary decoding where equivalent. |
| PRJ-R003 | Reproduce relevant externally observable digital behavior at the required clock-edge resolution for the selected hardware within the declared simulation boundary. |
| PRJ-R004 | Represent architectural state accurately; reconstruct documented internal registers, latches and data paths wherever reasonably practical. |
| PRJ-R005 | Make all modeled signals, clocks, buses, registers and physical memory inspectable without changing hardware behavior. |
| PRJ-R006 | Single-threaded deterministic hardware execution; external inputs applied at defined boundaries. |
| PRJ-R007 | Use a master oscillator, represent every master edge and derive clocks within the appropriate modeled components. |
| PRJ-R008 | Support library-owned run, pause, speed and stepping controls, and independent simultaneous frontends. |
| PRJ-R009 | Expose digital pixel and audio information; do not simulate analog electronics. |
| PRJ-R010 | Deliver human-readable source as an executable technical reference. Use conventional C# and precise hardware-oriented names that make organization, state, interconnections, timing and behavior understandable from source alone. Express the complexity required by the hardware directly and avoid unnecessary software complexity. Acceptance requires functional verification and VAL-012 source review, including naming quality. The project owner gives final source acceptance for major modeled hardware components. |
| PRJ-R011 | Document abstractions, unknowns and validation limits; preserve behavior at the declared boundary. |
| PRJ-R012 | No game-specific patches, ROM-specific workarounds or direct inter-chip shortcuts. |
| PRJ-R013 | Complete and approve the specification package before production coding. |
| PRJ-R014 | Preserve the canonical reference independently of any future performance-oriented derivative. |
| PRJ-R015 | Target the North American NTSC NES-001; omit 10NES authentication and expansion port functionality while preserving required reset behavior. |
| PRJ-R016 | The canonical simulator must execute independently of AI inference or AI services. |

## Scope
The canonical reference is the North American NTSC NES-001 front-loader with the NES-CPU-07 motherboard, RP2A03G CPU and RP2C02G-0 PPU, and standard controllers. 10NES authentication and expansion port support are excluded. Preserve the documented digital CPU and PPU reset behavior under the successful-authentication assumption. P05/P06 define the digital boundary and deterministic defaults for startup and reset.

Initial cartridge scope is NROM-128 and NROM-256 with both fixed nametable mirroring configurations. Donkey Kong (World) (Rev 1) is the first commercial demonstration and Super Mario Bros. (World) is the primary reference console demonstration. Nintendo's Tetris (USA) is a subsequent MMC1 demonstration outside initial reference completion. Commercial demonstrations supplement independent hardware validation. See [cartridge scope and fixture metadata](../Hardware/CartridgeScope.md).

## Non-goals
Physical silicon reconstruction, electrical thresholds and propagation delays, component tolerances, analog startup, analog NTSC or audio synthesis, general-purpose HDL or circuit simulation, broad initial mapper coverage, physical appliance design, optimization, and proprietary ROM redistribution.

## Reference policy
The canonical implementation is maintained as an executable reference, checked against existing hardware evidence, established validation suites and applicable reference implementations. Shared implementation practice can establish an initial baseline where hardware evidence is incomplete. Document its limitations and revisit assumptions if testing exposes discrepancies. Original hardware measurement is outside initial development. Future forks may prioritize speed and may relax accuracy or readability, provided differences are explicit. Optimizations are outside initial development.

## Success
A complete supported configuration has components that interact through defined signals, deterministic clock stepping, verified hardware behavior within the declared scope, transparent internal state, a game frontend and independent diagnostic views. The source itself teaches the reader how the machine is organized and operates. Acceptance requires review of that source alongside the behavioral evidence. Speed is outside the acceptance criteria.

## Executable knowledge
SD-NES is a hand-authored-in-structure digital hardware model on a general-purpose CPU, not an HDL synthesis target or an FPGA implementation. AI may assist research, development and review, but the resulting hardware behavior must be expressed in ordinary deterministic C# and remain independently inspectable and executable. Source should be understandable to a reader familiar with basic C# and digital electronics, without learning a project-specific framework. Prefer hardware terminology, explicit operations and evidence-linked explanations of quirks. After implementation, retain enduring contracts, design rationale, evidence and validation records; do not maintain a redundant prose transcription of the code. This does not remove the pre-development specification approval gate.

## Platform and licensing

PRJ-R017: Original project source and documentation shall be distributed under the MIT license in the repository root. Third-party code, test fixtures and reference materials retain their own licenses; inclusion requires compatible permissions and attribution. Do not assume that the project license grants rights to Nintendo ROMs or third-party material.
