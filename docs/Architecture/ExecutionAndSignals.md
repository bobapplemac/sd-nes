# ARC-002/003/004 — Execution, clock and digital signals
Revision 0.3 | Architecture intent settled; precise timing semantics open

## Clock
The modeled master oscillator is the timebase. The initial reference advances one master transition at a time, including both edges. A half step means one transition and a full step means two. See P05 for the nominal NTSC ratios, M2 phase table and proposed startup defaults. CPU/PPU step modes must define their boundary precisely.

## Determinism
CLK-R001: Identical initial state and timestamped external inputs yield identical modeled state and output traces.
CLK-R002: All hardware transitions execute on one thread. Host pacing affects only wall-clock speed, not simulated behavior.
CLK-R003: Hardware ordering follows documented dependencies, not accidental registration or C# assignment order.
CLK-R004: Simultaneous sampling and updates must preserve hardware semantics. Use explicit evaluate/commit separation where required; do not impose unnecessary abstractions.
CLK-R005: Observation after an edge sees coherent settled state. No physical propagation delay simulation. Internal evaluation phases, if necessary, do not advance simulated time and are not extra public clock steps.

### Execution ordering
[P08](ExecutionBaseline.md) defines the approved shared connections and chip-owned clock and pin handling. P09–P13 specify local timing and sampling dependencies that require staged visibility or coordinated updates.

## Digital representation
SIG-R001: Independent binary control signals normally use bool. Packed values use byte/ushort/uint/ulong with explicit width. Bit helpers and named properties are allowed. Represent unknown or undriven states where behavior requires them; never collapse them to false without evidence.
SIG-R002: Bidirectional and partially driven buses expose driver values and drive masks, and resolved values and relevant state. A motherboard method can resolve them; a bus class only if it clarifies the real design.
SIG-R003: Model open-bus retention/decay and contention at the digital boundary as required by the reference. Distinguish no driver, agreement, conflicting drivers and observed value. Physical resolution rules are evidence-dependent; no assumed universal wired-AND/OR.
SIG-R004: Pin widths, directions, active polarity, default/reset states, drive conditions and sampling points shall be specified. Explicitly distinguish physical pin names from internal logical signals.

## Host control
A library-owned execution controller may run a single dedicated simulation thread while the host renders UI. Synchronous stepping must be available for tests. Define pause acknowledgment, input timestamps/order, command queue policy, observer isolation, and lifecycle before implementation. Do not let observers read torn state or mutate hardware out of band. Speed control is for experimentation, not an initial throughput goal.

## Verification obligations
Test edge counts, divider phase relationships, simultaneous sampling, dependency order, reset/interrupt timing, bus driver combinations, open bus behavior, repeated runs, and observer noninterference. Use independent expected outcomes for reference behavior and explicit contract expectations for model defaults. See [P07 signal resolution](SignalResolution.md).

## Reference reset boundary
The selected console family is NES-001 NTSC. Preserve normal digital power-on and manual reset at both chips within the successful-authentication boundary. P05/P06 define deterministic defaults for the shared reset pulse, restart phase and cold RAM initialization. Expansion port functionality is outside scope. Preserve relevant unconnected signal behavior in the logical wiring contract.

The approved hardware is NES-CPU-07 / RP2A03G / RP2C02G-0. See [P05 clock evidence](ClockEvidence.md) and [P06 motherboard evidence](../Hardware/MotherboardEvidence.md) for the current findings and approval gaps.
