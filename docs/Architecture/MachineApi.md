# ARC-005–007 — Machine lifecycle and observation

Planning baseline for the .NET 10 portable library. Public member spelling is illustrative. Ownership, operation boundaries, result contents and failure semantics are contractual. The core and instruments share one machine instance. [Charter](../Project/Charter.md) · [System architecture](SystemArchitecture.md)

## Lifecycle and deterministic execution

| Requirement | Contract |
|---|---|
| API-R001 | One execution controller owns the hardware graph and lifecycle. The machine starts off and paused. A cartridge can be inserted or ejected only while off. A cold power-on requires a supported cartridge. Construct and wire a fresh hardware graph, apply cold state and enter paused at edge 0 with reset asserted. Advance the qualified hold and release through normal edges. Power-off stops the runner at an edge boundary and ends the session. Previously returned snapshots remain readable. |
| API-R002 | Warm reset is an explicit boundary input on a powered machine. Preserve RAM and other retained component state under their reset contracts. Preserve the session edge index and queued inputs. Apply reset assertion and release through ordinary modeled edges. A repeated reset request while active coalesces with the current reset. Invalid lifecycle operations fail before changing state. |
| API-R003 | The same single-threaded edge method serves synchronous and paced execution. Serialize public control requests in admission order. The runner finishes its current edge before pause returns. Pause is idempotent. Manual stepping requires paused power. With no concurrent commands, replaying identical initial configuration and accepted input events produces identical settled state at the same edge. Host speed affects only spacing between edges. |
| API-R004 | Controller inputs and reset requests have a target master edge strictly greater than the last settled edge. The controller admits them under its synchronization boundary and returns the accepted edge and insertion order. Apply inputs before that edge, in order of admission for shared timestamps. Reject elapsed targets. Disallow inserting work into an already executing edge. Record the resolved schedule for replay. |
| API-R005 | Hardware and inspection never call client code on the execution thread. An invalid required hardware sample yields a structured fault with attempted edge, access and signal context. Stop at that boundary and preserve the last successfully published snapshot. The attempted edge can have internal changes and must never be silently retried. Power cycling starts a new clean session. |

One front-panel action may request reset for the next available edge without moving time. Explicit stepping or the runner advances the reset sequence. The runner does not advance while powered off, paused or faulted. On disposal, pause and detach the runner and reject subsequent machine operations. No mutable hardware object escapes through the public API. [Reset and clock defaults](ClockEvidence.md) · [Motherboard](../Hardware/MotherboardEvidence.md) · [Hardware fault diagnosis](SignalResolution.md)

## Public operations

| Surface | Inputs and result |
|---|---|
| Cartridge loader | Read an image stream or an immutable byte sequence at the caller boundary, or construct from explicit NROM kind, mirroring and chip bytes. Return an immutable cartridge description or a categorized error. Stream lifetime remains caller-owned. Insertion builds fresh per-machine hardware from the description. |
| Power and pause | `InsertCartridge`, `EjectCartridge`, `PowerOn`, `PowerOff`, `Start`, `Pause`, `SetPacing`. Start requires powered paused state. Positive finite pacing is optional and can change while running. Return only after the serialized request applies. Off and pause state is visible through the latest snapshot. |
| Step | `StepEdges(count)` advances exactly the requested positive number unless a fault interrupts it. `StepCpuCycle` advances to the next CPU divider boundary. `StepPpuDot` advances to the next PPU dot boundary. Reset hold still consumes time. Report end timestamp and fault if applicable. |
| Deterministic input | `QueueControllerButtons(port, buttons, targetEdge?)` and `QueueReset(targetEdge?)`. Omitted timestamps target the next available edge. Reject invalid port or mask and elapsed targets without mutating the queue. |
| Observation | `GetSnapshot(selection)`, `InspectPhysicalMemory(region, offset, length)`, `CreateTraceCapture(selection, capacity, trigger?)` and bounded pixel/audio sinks. Each returns immutable data or an independent reader. Public controls and observation do not expose mutable wires or arrays. |

Use a short synchronization boundary around admission, the hardware edge and snapshot publication. Running inspection picks the last settled boundary under the same synchronization and returns copies. A reading frontend can work independently after receiving the result. Host presentation and pacing never enter signal handling.

## Observation and event delivery

| Requirement | Contract |
|---|---|
| API-R006 | A snapshot carries session ID, settled edge, reset/power/runner state, clock phases, and requested values from one boundary. Discovery names identify component and local hardware name, value width and direction where applicable. Resolved bus snapshots expose value, driven, known and conflict masks. IDs are stable within a machine configuration and source names remain understandable without generated lookup tables. |
| API-R007 | Physical reads identify storage region/chip and chip-local offset. Use the authoritative array directly within the observation boundary. Return a copied range with the same session and edge stamp. Reject invalid regions or ranges. Inspection never strobes a bus, refills a latch, increments an address, acknowledges an IRQ or shifts a controller. |
| API-R008 | Trace capture takes an initial selected-signal snapshot and subsequent changes at settled edges, with explicit polarity and the masks above. A simple rising/falling edge or masked equality trigger may start capture. All reads are pull-based. Each trace has a bounded record capacity and signals overflow explicitly. Record session and reference configuration for export. |
| API-R009 | Pixel events carry session, settled master edge, scanline, dot, visible coordinates, six-bit palette code and emphasis. Serialize the applicable frame boundary with the pixel stream. Audio events contain the five digital channel levels and timestamps, including a first level and subsequent changes. Each frontend has an independent bounded buffer with explicit overrun information. An overrun drops observations and never changes the modeled machine. |

Trace stores the boundary convention explicitly. Same-timestamp transient sampling needed for a specific validation is observed through a directed fixture at the documented local boundary. Instrumentation uses settled values for general captures. The initial version exposes read-only observation, deterministic input and the named controls. Save states, reverse stepping, artificial signal forcing and remote transport are deferred. [Frontend consumers](../Frontends/FrontendPlan.md)

The bounded readers keep the newest records and report the cumulative number dropped since attachment. Triggered traces include the attachment sample and a fresh sample at the trigger edge. A powered-off or faulted session closes its readers so existing records can be drained. After a fault, selected-signal snapshots retain the last successful edge. New physical reads require an operational board because the failed edge may have already partially changed chip storage.

Trace DMA with `Board.CpuAddress`, `Rp2A03G.CoreBusAddress` and `Rp2A03G.InternalReadAddress`. These expose the external pins, the pending core address and the address presented to internal read decode. The read decode address is meaningful for read cycles. `Rp2A03G.CoreReadHeld` and the OAM and DMC read/write indicators distinguish DMA cycles and held-core repeats. `Rp2A03G.InternalRetainedData` exposes the CPU-side byte latch independently of the external bus.

Trace controller reads with `Rp2A03G.Out0`, `Rp2A03G.ControllerRead1N` and `Rp2A03G.ControllerRead2N`. `Board.ControllerSerial1N` and `Board.ControllerSerial2N` expose the active-low serial inputs before the board buffers invert them onto CPU D0. `Controller1.ShiftRegister` and `Controller2.ShiftRegister` show the raw 4021 bits. When a board fixture omits a pad, its serial wire stays pulled high and its shift register reports no known bits. Inspection leaves the select and clock signals untouched.

Trace the DMC timer with `Apu.DmcReloadPeriodCpuCycles`, `Apu.DmcTimerCyclesRemaining` and `Apu.DmcBitsRemaining`. The first value follows the programmed $4010 rate. The second and third show the live divider and where the output unit is in its eight-bit sequence. They are read-only views of APU state and use the same settled edge indices as the bus observations.

The `Apu.Dmc` observations show the programmed `SampleStartAddress` and `SampleLength`, then the live `ReaderAddress` and `BytesRemaining`. `SampleBuffer` has all eight bits known when occupied and a zero known mask when empty. Follow a fetched byte into `OutputShiftRegister`, use `OutputSilent` to see whether the DAC responds to its bits, and compare the resulting `Apu.DmcLevel` and `Apu.DmcIrqRequested` transitions.

For either pulse channel, select `TimerPeriod`, `TimerDivider`, `DutyIndex` and `LengthCounter` under `Apu.Pulse1` or `Apu.Pulse2`. Compare them with the corresponding `Apu.Pulse1Level` or `Apu.Pulse2Level` output. Frame-counter traces expose the active mode, inhibit control, readable status and CPU request through `Apu.FrameFiveStepMode`, `Apu.FrameIrqInhibited`, `Apu.FrameIrqStatus` and `Apu.FrameIrqRequested`. Observing status leaves it available to a later $4015 read.

Each pulse channel also publishes `DutyHigh`, the sweep target and mute decision, and the live sweep divider and reload request. `EnvelopeLevel` is the selected output volume. The envelope divider, decay level and restart request show the quarter-frame path that can produce that volume. A high duty bit can coexist with a muted output when the sweep gate is closed.

The `Apu.Triangle` observations show the programmed timer period, live CPU-cycle divider, linear reload value and request, both gate counters, and the 32-position `SequenceIndex` that drives `Apu.TriangleLevel`. The `Apu.Noise` observations show the period index, divider in APU GET clocks, selected feedback mode, 15-bit `ShiftRegister`, envelope level and length counter. Compare the shift register's bit 0 and the length gate with `Apu.NoiseLevel`. All counters reflect their existing hardware state at the same settled boundary.

Trace PPU register accesses with `Rp2C02G.SecondScrollWrite`, `Rp2C02G.CpuIoLatchValue` and `Rp2C02G.VramReadBuffer`. The I/O latch reports the value after applying the existing retention interval without refreshing it. The VRAM read buffer changes when memory supplies a byte. The raster observations include `Rp2C02G.DotPhase`, `Rp2C02G.OddFrame`, `Rp2C02G.RenderingEnabled` and `Rp2C02G.RegisterWarmupComplete`. `RenderingEnabled` exposes the effective renderer state alongside the written PPUMASK bits.

To follow the PPU memory port, select `Rp2C02G.A8ToA13`, `Rp2C02G.AddressData`, `Board.LatchedPpuLowAddress` and `Rp2C02G.MemoryAddress`. Bit 0 of the six-bit upper address represents A8. The low address shows U2's output as AD changes from address to data. `Nrom.ChrChipEnableN` and `Board.CiramChipEnableN` show the two select levels, and `Board.CiramAddress` includes the fixed mirroring connection to CIRAM A10.

For a background fetch group, follow `Rp2C02G.FetchedTileIndex`, `FetchedAttributePalette`, and `FetchedPatternLow` and `FetchedPatternHigh` on the same component. `FetchedAttributeQuadrantShift` records which pair of bits the attribute byte contributes. At tile reload, the two fetched pattern bytes and expanded attribute bits feed the low bytes of `BackgroundPatternLow`, `BackgroundPatternHigh`, `BackgroundAttributeLow` and `BackgroundAttributeHigh`. Compare the resulting visible palette code in the video stream.

Trace sprite evaluation with `Rp2C02G.OamDataLatch` and `Rp2C02G.SecondaryOamEvaluationWriteIndex`. The latch records the sprite unit's OAM byte. The six-bit index is the evaluator's next secondary write position, with 32 denoting a full buffer. Use `InspectPhysicalMemory` to read the stored primary or secondary bytes at the same settled boundary.

## Acceptance

- **VAL-API-001** powers on and traces reset release, runs two identical schedules via synchronous and paced paths, compares settled states, tests same-edge input order and rejects late or invalid commands. Inserting while powered fails without altering the cartridge. Faults leave a readable successful snapshot and require a new session.
- **VAL-API-002** inspects a machine during active rendering and while paused, including PPU VRAM and controller state. Compare a later trace with a run that has no observers. Exercise read-only copies, immutable snapshots and invalid physical ranges.
- **VAL-API-003** attaches two independent consumers, changes pacing, lets one consumer overrun, triggers a bounded trace and pauses. Verify trace order and masks, isolated overrun reporting, no additional edges after pause and no change to the hardware trace or other consumers.
