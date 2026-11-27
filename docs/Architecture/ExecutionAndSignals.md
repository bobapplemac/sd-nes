# ARC-002/003/004 — Execution, clock and digital signals
Revision 0.3 | Architecture intent settled; precise timing semantics open

## Clock
The physical master oscillator is the timebase. Initial reference advances one master transition at a time, including both edges. NTSC nominal figures (approximately 21.477 MHz master, 1.790 MHz CPU, 5.369 MHz PPU) are planning context, not an approved timing table. Verify selected revisions, divider phases, M2 timing and reset behavior in hardware research. Every edge is represented; no edge skipping or batching in the reference design for performance. A half step means one transition; full step means two. CPU/PPU step modes must define boundary precisely.

## Determinism
CLK-R001: Identical initial state and timestamped external inputs yield identical modeled state and output traces.
CLK-R002: All hardware transitions execute on one thread. Host pacing affects only wall-clock speed, not simulated behavior.
CLK-R003: Hardware ordering follows documented dependencies, not accidental registration or C# assignment order.
CLK-R004: Simultaneous sampling and updates must preserve hardware semantics. Use explicit evaluate/commit separation where required; do not impose unnecessary abstractions.
CLK-R005: Observation after an edge sees coherent settled state. No physical propagation delay simulation. Internal evaluation phases, if necessary, do not advance simulated time and are not extra public clock steps.

### Open timing design
Research required: master-to-derived clock phases; asynchronous reset/interrupt and memory control signals; latch transparency; combinational feedback; changes between sampling points; when CPU/PPU sample pins; how logical decoding and bus resolution settle. Design the simplest explicit call sequence that preserves these behaviors. If a fixed sequence is insufficient, document why and define limited settling rules, convergence/failure semantics and tests before implementing. Do not silently impose a global all-chips-update-at-once rule.

## Digital representation
SIG-R001: Independent binary control signals normally use bool. Packed values use byte/ushort/uint/ulong with explicit width. Bit helpers and named properties are allowed. Represent unknown or undriven states where behavior requires them; never collapse them to false without evidence.
SIG-R002: Bidirectional and partially driven buses expose driver values and drive masks, and resolved values and relevant state. A motherboard method can resolve them; a bus class only if it clarifies the real design.
SIG-R003: Model open-bus retention/decay and contention at the digital boundary as required by the reference. Distinguish no driver, agreement, conflicting drivers and observed value. Physical resolution rules are evidence-dependent; no assumed universal wired-AND/OR.
SIG-R004: Pin widths, directions, active polarity, default/reset states, drive conditions and sampling points shall be specified. Explicitly distinguish physical pin names from internal logical signals.

## Host control
A library-owned execution controller may run a single dedicated simulation thread while the host renders UI. Synchronous stepping must be available for tests. Define pause acknowledgment, input timestamps/order, command queue policy, observer isolation, and lifecycle before implementation. Do not let observers read torn state or mutate hardware out of band. Speed control is for experimentation, not an initial throughput goal.

## Verification obligations
Test edge counts, divider phase relationships, simultaneous sampling, dependency order, reset/interrupt timing, bus driver combinations, open bus behavior, repeated runs, and observer noninterference. Expected timing must be independently sourced. These are required categories, not complete test cases.

## Reference reset boundary
The selected console family is NES-001 NTSC. CIC authentication is intentionally excluded, but normal successful-authentication power-on and manual reset behavior must be preserved at the modeled CPU and PPU pins. Research the exact board's reset circuitry, timing and initialization semantics rather than adopting NES-101 reset behavior or assuming all registers clear. Expansion port functionality is excluded; account for any relevant normal unconnected signal behavior in the logical wiring contract.
