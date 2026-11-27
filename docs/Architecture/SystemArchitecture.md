# ARC-001 — System architecture baseline
Revision 0.3 | Proposed detail under settled charter

## Boundaries
```
Game UI / Front panel / Logic analyzer / Explorer / CLI / Workbench
                | control, inputs, coherent observation |
                  Self-contained NES library (.dll)
                  Execution controller (host pacing)
                  Master oscillator (simulated time)
                  Logical motherboard (wiring/decoding)
            2A03             2C02             cartridge
          CPU/APU/DMA         PPU              PRG/CHR
             CPU SRAM       PPU SRAM        controllers
```
The drawing is ownership-oriented, not a schematic. The library owns the machine and its execution controller. No graphical, audio-device, or platform-specific UI dependency in core. A single instance may be consumed by several in-process views; separate-process transport is not initially required. Multiple assemblies are not required merely because logical modules exist.

## Requirements
- ARC-R001: A physical chip is modeled as a class with explicit pin-facing interfaces. Internal subsystems may be classes or methods if helpful; CPU core is within 2A03, not a separate motherboard chip.
- ARC-R002: Chips communicate through modeled pins/signals; no direct CPU-to-RAM read call or PPU-to-cartridge shortcut. Motherboard wiring and combinational logic may be expressed as direct assignments and Boolean expressions.
- ARC-R003: Ancillary circuitry may be abstracted only if its required observable behavior is preserved. Cartridge board logic must follow the same rule.
- ARC-R004: Prefer primitives and straightforward code. No generic simulation framework or object-per-bit architecture by default.
- ARC-R005: One authoritative execution controller. Any frontend may request operations; the library serializes them. Observation is distinct from bus transactions.
- ARC-R006: Do not maintain duplicate packed/unpacked state. Named properties or helpers derive individual bits from packed fields where appropriate.

## Proposed public API shape (not binding signatures)
`Nes` exposes `Clock`, component inspection, cartridge insertion/removal policy, power/reset, controller input, optional trace capture, digital video and audio. Clock supports start/stop, step edge, step cycle, speed, and larger hardware stepping conveniences if defined. Inspection is read-only by default. Mutating experiments require a separate explicit interface, not ordinary property getters. No events drive chip behavior; observation callbacks or buffers may notify consumers of committed state.

## Design decisions required before approval
Define class ownership, interfaces with directions/widths/polarities, state access, exception semantics, lifecycle, allowed control operations, execution command arbitration, thread ownership, publication of snapshots/trace records, observer failures and reentrancy. Use .NET 10 (`net10.0`) for the core library. Select the test framework and any UI-specific target framework during planning; do not introduce platform-specific dependencies into the core. Avoid speculative generic abstractions.

## Acceptance
A design review can trace every interaction to a signal or declared nonhardware boundary. All frontend operations work through a shared machine contract. No dependence of hardware results on observer presence or host UI refresh. Detailed contracts must be approved before coding.

## Project identity and independence
Use `SDNES` as the root namespace and `SDNES.Core` as the intended core assembly name; exact project layout remains to be approved. Hardware behavior is implemented in conventional deterministic C#, with no runtime LLM or inference dependency. The physical front panel concept is a future external adapter only, not part of the core contract beyond ordinary observation/control capabilities.
