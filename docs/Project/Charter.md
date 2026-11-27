# PRJ-001 — Project charter
Revision 0.3 | Owner-directed baseline for review

## Vision
Recreate the Nintendo Entertainment System as a deterministic, understandable, inspectable digital hardware system. The experience should resemble a living exploded-view engineering diagram or an Altair-style front panel: the system actually runs while the observer examines its signals and internal state. Games demonstrate the collective behavior of simulated hardware; they are not the reason to bypass it.

## Priorities
Correctness and readability are primary, followed by simplicity, observability and structural fidelity wherever feasible. Performance is explicitly deferred. No minimum frame rate, throughput budget, performance benchmark gate, optimization prototype or alternate fast path belongs in initial development.

## Requirements
| ID | Requirement |
|---|---|
| PRJ-R001 | Implement the canonical reference in C# on .NET 10 (`net10.0`) with a self-contained, headless-capable library. |
| PRJ-R002 | Model major physical chips as independent components; use logical motherboard wiring and ancillary decoding where equivalent. |
| PRJ-R003 | Reproduce externally observable digital behavior at the required clock-edge resolution for the selected hardware. |
| PRJ-R004 | Represent architectural state accurately; reconstruct documented internal registers, latches and data paths wherever reasonably practical. |
| PRJ-R005 | Make all modeled signals, clocks, buses, registers and physical memory inspectable without changing hardware behavior. |
| PRJ-R006 | Single-threaded deterministic hardware execution; external inputs applied at defined boundaries. |
| PRJ-R007 | Use a master oscillator, represent every master edge and derive clocks within the appropriate modeled components. |
| PRJ-R008 | Support library-owned run, pause, speed and stepping controls, and independent simultaneous frontends. |
| PRJ-R009 | Expose digital pixel and audio information; do not simulate analog electronics. |
| PRJ-R010 | Use simple, conventional C# and hardware terminology; code is living documentation. |
| PRJ-R011 | Document abstractions, unknowns and validation limits; preserve behavior at the declared boundary. |
| PRJ-R012 | No game-specific patches, ROM-specific workarounds or direct inter-chip shortcuts. |
| PRJ-R013 | Complete and approve the specification package before production coding. |
| PRJ-R014 | Preserve the canonical reference independently of any future performance-oriented derivative. |
| PRJ-R015 | Target the North American NTSC NES-001; omit 10NES authentication and expansion port functionality while preserving required reset behavior. |
| PRJ-R016 | The canonical simulator must execute independently of AI inference or AI services. |

## Scope
Initial reference target: North American NTSC NES-001 front-loader (nominal 60 Hz), standard controllers, NROM cartridge and later the cartridge configuration required by the selected Tetris edition. NES-CPU-06 with RP2A03G and RP2C02G-0 is a provisional candidate, not an approved exact configuration. Exact board/chip variants and game editions remain open. 10NES authentication and expansion port support are excluded. Model normal authenticated-operation reset behavior, including the applicable CPU and PPU reset signals, without simulating CIC authentication. Verify exact wiring and timing during P02/P05/P06. Super Mario Bros. and Tetris are desired system demonstrations; neither establishes universal correctness. Compatibility is conditional on supported hardware, evidence and the digital boundary. No claim of universal compatibility.

## Non-goals
Transistor/gate-level reconstruction of every circuit, analog NTSC synthesis, analog audio circuits, general-purpose HDL or circuit simulator, broad mapper coverage at first release, physical appliance design, optimization, and proprietary ROM redistribution.

## Reference policy
The canonical implementation is maintained as an executable reference, independently validated against hardware evidence. Future forks may prioritize speed and may relax accuracy or readability, provided differences are explicit and they are not represented as canonical. Optimizations are not part of initial development. Fixes to established hardware behavior remain welcome in the reference after review.

## Success
A complete supported configuration whose components interact through defined signals; deterministic clock stepping; verified hardware behavior within declared scope; transparent internal state; understandable source; a game frontend and independent diagnostic views. Speed is not an acceptance criterion.

## Executable knowledge
SD-NES is a hand-authored-in-structure digital hardware model on a general-purpose CPU, not an HDL synthesis target or an FPGA implementation. AI may assist research, development and review, but the resulting hardware behavior must be expressed in ordinary deterministic C# and remain independently inspectable and executable. Source should be understandable to a reader familiar with basic C# and digital electronics, without learning a project-specific framework. Prefer hardware terminology, explicit operations and evidence-linked explanations of quirks. After implementation, retain enduring contracts, design rationale, evidence and validation records; do not maintain a redundant prose transcription of the code. This does not remove the pre-development specification approval gate.

## Platform and licensing

PRJ-R017: Original project source and documentation shall be distributed under the MIT license in the repository root. Third-party code, test fixtures and reference materials retain their own licenses; inclusion requires compatible permissions and attribution. Do not assume that the project license grants rights to Nintendo ROMs or third-party material.
