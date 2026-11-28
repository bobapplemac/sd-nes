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
- ARC-R001: Each major modeled physical chip is represented by a class with explicit pin-facing interfaces. The CPU core is internal to the 2A03. Ancillary motherboard circuitry may use a documented, evidence-backed abstraction approved by the project owner when it preserves the required observable behavior (ARC-R003).
- ARC-R002: Chips communicate through modeled pins/signals; no direct CPU-to-RAM read call or PPU-to-cartridge shortcut. Motherboard wiring and combinational logic may be expressed as direct assignments and Boolean expressions.
- ARC-R003: Ancillary circuitry may be abstracted only if its required observable behavior is preserved. Cartridge board logic must follow the same rule.
- ARC-R004: Prefer primitives and straightforward code. No generic simulation framework or object-per-bit architecture by default.
- ARC-R005: One authoritative execution controller. Any frontend may request operations; the library serializes them. Observation is distinct from bus transactions.
- ARC-R006: Do not maintain duplicate packed/unpacked state. Named properties or helpers derive individual bits from packed fields where appropriate.

## Public API contracts

[ARC-005–007 machine contracts](MachineApi.md) specify operations, serialization, lifecycle and pull-based observation.

## Internal connections
The motherboard wires shared signal and packed bus objects during construction. Clocked chips sample pins and own their dividers and internal state. Explicit wire dependencies order output visibility where necessary. The execution controller owns host operations and hands settled state to the instrumentation layer after each edge. [Approved signal rules](SignalResolution.md) · [Approved execution ordering](ExecutionBaseline.md)

## Tooling boundary

Use .NET 10 (`net10.0`) for the core library. The initial implementation plan selects the core test tooling. Frontend packages own their toolkit and platform dependencies. [Implementation packages](../Planning/ImplementationBacklog.md)

## Acceptance
A design review can trace every interaction to a signal or declared nonhardware boundary. All frontend operations work through a shared machine contract. No dependence of hardware results on observer presence or host UI refresh. Detailed contracts must be approved before coding.

The source must expose that same hardware organization to a reader. A reviewer can identify the owner of registers, latches and memory, trace shared connections from board construction to component pins, and follow the order of clock sampling, internal updates and output visibility. Use explicit names and control flow to explain the hardware. Where the behavior requires subtle ordering or an approved abstraction, keep the rationale and its evidence close to the code. [PRJ-R010 source review](../Validation/ValidationStrategy.md#source-review-val-012)

## Project identity and independence
Use `SDNES` as the root namespace and `SDNES.Core` as the intended core assembly name; exact project layout remains to be approved. Hardware behavior is implemented in conventional deterministic C#, with no runtime LLM or inference dependency. The physical front panel concept is a future external adapter only, not part of the core contract beyond ordinary observation/control capabilities.
