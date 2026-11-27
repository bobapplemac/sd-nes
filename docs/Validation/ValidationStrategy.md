# VAL-001 — Validation baseline
Revision 0.3 | Strategy, not an executed test suite

Every mandatory requirement must have a verification method and an assigned work package before implementation. External digital behavior is required; internal structural claims must have evidence or be explicitly described as equivalent abstractions. Tests should be independently derived, not replicate implementation equations as their sole oracle. A reference implementation is not automatically correct.

| ID | Coverage | Acceptance approach |
|---|---|---|
| VAL-002 | Primitives and memory | Exhaustive small truth tables; width/masking, all drive combinations, read/write timing and boundary addresses |
| VAL-003 | Clock and scheduling | Expected phases and edge traces; simultaneous sampling; reset; repeated input replay; ordering independence where applicable |
| VAL-004 | CPU | All opcode values and addressing modes, normal and conditional paths, bus transactions, flags, interrupts, RMW, dummy accesses; exhaustive arithmetic combinations where tractable |
| VAL-005 | 2A03/DMA/APU | Clock sequencing, DMA arbitration and stalls, channel state/output, IRQ and cross-unit interactions |
| VAL-006 | PPU | Registers and side effects, fetch sequences, raster timing, scrolling, sprites, palette and NMI timing |
| VAL-007 | Cartridge and controller | Selected board decode/mirroring, partial drivers, serial input and mapper interactions |
| VAL-008 | Integration | CPU/PPU/APU interactions, reset, bus ownership, memory mapping, test programs and ROM suites |
| VAL-009 | Determinism/inspection | Same initial state and input events produce equivalent traces; observers never change behavior; run vs synchronous stepping |
| VAL-010 | Frontends | Pixel/audio event handling, pause/step and shared state, inspection and trace correctness, simultaneous consumers |
| VAL-011 | Reference release | Required coverage complete, unresolved gaps reviewed, selected games demonstrated without hacks; no speed requirement |

## Test design
Use focused unit tests, edge-by-edge traces, known test programs, reference comparisons and physical captures where feasible. Record exact source/fixture, hardware applicability, initial state, inputs and expected results. Distinguish CPU-cycle validation from master-edge validation: a cycle-level dataset alone does not establish half-cycle behavior. Likewise a video screenshot is not proof of correct fetch timing. Use legal user-supplied game images; no bundled proprietary ROMs.

## Trace format to specify
Master-edge index, signal names/widths, drive/unknown masks as needed, value, sampling convention, source/hardware revision and input events. Decide stable trace encoding and comparison policy before coding. Diagnostic traces record selected signals rather than requiring unconditional capture. No performance targets.

## Release rules
Every mandatory requirement verified or explicitly marked unverified and approved as a release limitation; no claim of validated completeness while mandatory blockers remain. Known mismatches are tracked, not hidden. Preserve tests as the basis for later derivatives. A failed comparison triggers investigation of both reference and implementation.

## Additional scope acceptance
Verify reset behavior at the CPU and PPU interfaces under the declared successful-authentication assumption; do not claim authentication or expansion-port compatibility. Include a design/dependency review and headless execution check demonstrating that no AI service is needed to operate the simulator. Include source readability and hardware correspondence in acceptance review; test results alone do not establish internal structural fidelity.
