# Fault reporting and settled inspection

The audit below describes the checkpointed implementation at `deee8df`. D44 subsequently approved retiring full retrospective acquisition. The revised contract and its validation are recorded separately below.

## Fault boundary

`NesMachine` enters `Faulted` when a hardware consumer requires an eight-bit value and one or more bits are undefined under the modeled bus rules. The fault records the session, attempted transition, access, optional address and known mask. An undriven net can be inspected normally. Qualified contention can expose a conflict mask while delivering a known value. Bad images, invalid commands, and observation overruns have their own errors or diagnostics. Unexpected software exceptions are outside this structured hardware-fault path. [Signal resolution](../Architecture/SignalResolution.md) · [Machine fault handling](../../src/SDNES.Core/NesMachine.cs)

Supported NROM supplies defined PRG and CHR bytes. The CPU bus applies per-bit retention, the board resolves supported NROM writes and the qualified DMA/controller overlaps, and the selected PPU memory drives complete bytes during ordinary reads. The qualified commercial and conformance runs give evidence for those paths. The cartridge family still admits programs that exercise unusual combinations of DMA, rendering-time CPU-port accesses and memory strobes. An undefined required read can expose an unsupported contention case or a model defect. AccuracyCoin's APU Register Activation formerly exposed an unresolved WRAM/controller overlap on an OAM DMA read. Validation also injects an undefined driver at selected boundaries to exercise the fault contract independently of a model defect. [Earlier WRAM DMA diagnostic](../Validation/ValidationStrategy.md#accuracycoin-timing-qualification) · [Directed fault tests](../../tests/SDNES.Core.Tests/NesMachineTests.cs)

## What the contract preserves

API-R005 requires a structured fault, a stop at the attempted transition, and preservation of the successful snapshot. It expressly allows partial internal changes and forbids retrying the failed transition. API-R006 defines a snapshot's boundary metadata and requested signal values, including masks. The fault paragraph under observation makes a fresh selected-signal query available after failure at the preceding edge, even if the lane was never observed. An empty selection requests the whole catalog. API-R008 and API-R009 preserve the bounded trace, video and DAC data through the successful edge. API-R007 physical storage reads require an operational board after a fault. VAL-API-001 and the directed tests cover the stop and recovery behavior. [Machine lifecycle, observation and acceptance](../Architecture/MachineApi.md)

The contract consequently has three outputs. The fault describes the failed sample. The state and retained streams describe the successful execution boundary. A new inspection may ask for any previous settled lane. These are different timestamps and different information. The contract does not preserve all mutable hardware state or permit resuming from the preceding edge. The continuous full-signal projection is an implementation choice driven by the third output. The compact fault report and retained streams are already independent of that projection.

## Mutation before a fault

| Required sample | What can have changed before it fails |
|---|---|
| RP2A03G CPU or DMA read | The oscillator and CPU divider advance before the sample. DMA may record a held core cycle and mark an external transfer. Scheduled controller or reset inputs have already applied. |
| PPU memory read or PPUDATA refill | CPU sampling has already run. The PPU advances its edge bookkeeping and may update an earlier read latch. |
| WRAM or CIRAM closing write | The SRAM closes its write window before checking the old resolved byte. CPU and PPU activity, earlier writes, address decode and pin updates can precede the closing window. |
| PPU CPU-port closing write | The current edge timestamp and decoded CPU pins have changed. WRAM settling precedes the port check. |
| U2 low-address latch | CPU pins, memory and controller settling, PPU advancement, address strobes, PPU bus resolution and earlier memory effects can precede the sample. U2 also samples during held ALE between dots. |

The machine publishes trace, video and audio only after `StepClockEdge` completes. Reading back the live graph in the exception handler could combine an advanced phase or updated register with old pins. A settled snapshot requires the prior boundary even when some of its values still equal the live graph. The runtime keeps the last successful clock and raster fields by value and acquires the catalog before candidate fault transitions. That duplicates a read-only projection of existing hardware state, with a distinct purpose once the hardware moves past it. It neither copies physical storage nor reverses a write. [Motherboard edge order](../../src/SDNES.Core/Hardware/Motherboard.cs) · [Current checkpoint and measured cost](DemandBasedObservation.md)

On the standard authored NROM workload at startup offset 0, 2,543,914 of 4,800,000 transitions (53.0%) met at least one checkpoint condition after warmup. Held ALE with inactive `/RD` accounted for 1,943,914 transitions (40.5% of all transitions and 76.4% of checkpoint calls) by itself. CPU closure is aligned to a PPU dot at this startup offset. The counts describe the checkpoint rule, with no fault on the measured workload. They vary with the program, raster activity and startup alignment.

## Simpler alternatives and approval boundary

The current contract can use less acquisition when a named hardware register group provably holds its value between checkpoints. The existing APU group is one example. Any such change needs to preserve arbitrary post-fault lane selection, masks, and timing, including faults between normal device clocks. It need not change which master edges execute. Wider prediction of safe edges would have to account for failures after new pin drives and resolution, including on the held ALE path. Moving or adding sample validation merely to predict a fault would duplicate hardware behavior.

A fresh replay from cold start and the admitted input schedule can reconstruct a public session in principle. It would require a second board, can take as long as the original run, and cannot reproduce unrecorded fixture interventions. Presenting that replay as an immediate ordinary query would also conflict with short, admitted inspection. Pervasive transaction or rollback machinery would add state ownership and ordering unrelated to the modeled NES. Neither approach is needed for reporting a fault or retaining data an instrument already recorded.

**Owner decision proposed.** Amend API-R005 and the fault observation paragraph to retain the exact settled edge and clock/raster fields, the structured failed-sample report, all previously delivered immutable snapshots and the existing trace/A/V close behavior. Where available, include the failed sample's value, driven mask and conflict mask alongside its existing known mask. Capture those fields at the failing hardware sample. Report newly requested settled signal values as unavailable after a fault, with a status distinct from a bus bit that was physically undriven or unknown. A user investigating an intermittent failure can start a bounded immediate trace of the relevant signals before reproducing it. This retains the context of the failed sample and any previously captured evidence. It sacrifices retrospective inspection of arbitrary, previously unobserved lanes and removes the corresponding continuous checkpoint requirement. Update API-R006 fault handling, VAL-API-001 and the workbench/CLI display contracts together if approved. Until that decision, the existing requirement and tests remain authoritative.

## D44 approved refinement

The owner approved the reduced fault contract and specifically requested inspection of the stopped live board where safe. The machine retains the prior settled clock and raster, tags the fault with both edges, and copies bus masks directly at the failing sample. Earlier snapshot objects and buffered reader records retain their evidence. A post-fault settled request can reuse a lane the normal observation path already acquired at the preceding edge. It lists other lanes as unavailable. Separate explicit commands read current pins, registers and physical arrays with a potentially partially settled disposition. Neither command advances or re-resolves hardware, publishes an event, or feeds the settled cache.

The retired guarantee is tested separately from successful execution. The expected post-fault differences are unavailable historical lanes, richer fault and reader-end metadata, and a separate live inspection surface. The successful replay harness remains keyed to the same published snapshot, trace, video and WAV digests. [Revised API](../Architecture/MachineApi.md) · [D44](../Planning/Decisions.md) · [CLI and workbench](../Frontends/FrontendPlan.md#headless-cli)

### Validation

The manual and paced CPU tests retain exact acquired readings at edge 47 and fault at edge 48. They exercise a trace-only lane, a previously acquired stale lane, a never-acquired lane, and an explicitly live lane. A live read leaves the historical result unchanged. Trace, video and audio closed batches retain their end edge and contain no failed-edge records. The four startup alignments exercise a held-ALE failure at a sub-dot transition without observers. The closing SRAM test checks a known byte fragment, one contended bit and one undefined driven bit from the old bus resolution after the driver changes.

The full Release suite passed 392 cases with zero skips. This includes all pinned AccuracyCoin qualification, all 2,560,000 CPU vectors, eight Blargg cases, and the local NROM frame hashes. The strengthened seven-case fault run also passed. All 16 successful replay digests remain identical to the published revision. The native ROM transcript and complete result page match the published 146/147 run with SHA-256 `8F2531F73F29249ADABE8AB448DC15120FE04F50DA558ECB7195C3121EE162A3`. [Replay procedure](DemandBasedObservation.md#reproduce-the-equivalence-check) · [Unchanged OAMDATA finding](../Validation/AccuracyCoinOamData.md)

### Full Release JIT matrix

Three fresh-process trials per scenario use 2.2 million warmup transitions and 8.4 million measured transitions on the same host. The board and catalog cases remain controls. Headless allocation is 0.02 B/transition and triggers no collections. WAV allocation is 5.56 B/transition. [Benchmark procedure](DemandBasedObservation.md#reproduce-the-controlled-timings)

| Scenario | D44 transitions/s | Native speed |
|---|---:|---:|
| Bare motherboard | 15,169,067 | 35.31% |
| Motherboard + full catalog | 867,859 | 2.02% |
| Headless machine | 12,229,217 | 28.47% |
| Headless video | 10,831,471 | 25.22% |
| Headless A/V | 9,903,109 | 23.05% |
| Headless runner | 12,001,776 | 27.94% |
| Graphical game | 8,489,376 | 19.76% |
| Graphical WAV | 6,536,402 | 15.22% |
| Workbench | 8,278,281 | 19.27% |
| Active analyzer | 5,473,114 | 12.74% |

Three interleaved 24 million-transition trials per workload compared `deee8df` with D44. The headless median rose from 2,897,145 to 12,672,095 transitions/s (4.37×). The graphical game median rose from 2,697,653 to 9,038,283 (3.35×). The wider matrix above uses the established shorter interval and includes functional video, audio, WAV recording and active diagnostic capture.

### After D44

The separate 96 million-transition headless profile attributed 66.25% inclusive to the motherboard step. `AdvanceOneEdge` accounted for 26.60% exclusive, including its inlined housekeeping, and settled publication for 7.08% inclusive. No hot catalog acquisition remained in this observer-free scenario. The worker used 7.91 CPU seconds in 8.04 wall seconds. A 150 million-transition bare-board profile measured 14.89 million transitions/s and attributed 11.80% exclusive to PPU memory settling and 8.85% to resolving shared data buses. These are CPU sample proportions, with inlined work attributed to the available frame.

## Exact-contract sprite-output experiment

The current profile assigns 71.35% of headless samples to bulk catalog acquisition. Forty-eight of the catalog lanes belong to the PPU sprite output units. Pattern-byte latching, attribute and X loading, prioritization flags and shifting are driven by the PPU dot. Reset can also clear activation at a CPU boundary. Mark that one named group for refresh after either boundary and retain its values in intervening checkpoints. Leave the other PPU registers on their existing acquisition schedule because some can respond to CPU-port actions or master-transition timestamps. Live observation remains master-edge accurate. The change adds one checkpoint-validity flag with no machinery for tracking individual fields or changes to chip execution. Compare with `42cd403` in interleaved Release trials and retain it only if the existing fault contract and measured throughput support it. [Sprite output units](../../src/SDNES.Core/Hardware/Ppu/Rp2C02G.Sprites.cs) · [Pattern loading](../../src/SDNES.Core/Hardware/Ppu/Rp2C02G.Background.cs)
