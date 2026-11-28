# Demand-based observation

## Package 1 design

The signal catalog continues to expose all IDs and descriptions. Discovery reads metadata. A snapshot acquires only its requested signals while holding the machine's existing admission lock at a settled edge. Audio, video and throughput continue to use their own settled hardware inputs.

A trace acquires its lanes on attachment and after it starts capturing. While armed it acquires the trigger signal on each settled edge, including a trigger outside the captured lanes. It retains the preceding trigger reading for edge comparison. On the qualifying edge it acquires all lanes and publishes a complete trigger sample. Change records, lane order, atomic per-edge publication, reader closure, and drop counters use the existing rules.

Attach, replace and detach use the machine's existing admission order. Replacing a capture closes the old trace and seeds the new trace at the same settled edge. Stopping capture detaches it while the analyzer stays open. The closed batch reports its final settled edge and retains unread records. Live snapshots and traces share a reading for a signal at the same edge through indexed scratch storage. An inactive view has no registration and acquires no lanes. Registration starts trigger history when the capture is armed.

The workbench's **Start capture** applies the selected lanes and trigger. Editing controls prepares a selection for the next capture. **Stop capture** detaches the current trace while leaving its records available to the view.

A faulted machine can receive a request for any signal after an attempted edge has modified live state. This requires a full checkpoint before a transition that can fault, even with no attached readers. Acquire that checkpoint at the preceding settled boundary. Snapshot and trace reads at that boundary may reuse it. Keep the checkpoint through a fault and discard it on cold power-on. It is observation data and has no effect on execution.

| Possible undefined sample | Checkpoint before |
|---|---|
| RP2A03G external read, a closing WRAM or PPU CPU-port write, and reset-driven pin changes | The CPU cycle boundary. Its divider runs through reset and DMA. |
| PPU memory read, PPUDATA refill, CIRAM write closure, or newly asserted PPU ALE | A PPU dot boundary. The CPU-boundary rule also covers strobes changed by a closing CPU access or reset. With the qualified alignments, CPU reset release falls on a multiple of eight transitions and PPU dots follow the session offset modulo eight. |
| U2 address sample while ALE stays high and `/RD` stays high | Each transition while those levels are held. U2 settles on intervening edges as well as at the dot boundary. |

Only successful transitions publish trace, video and audio records. A fault retains all values from the preceding successful transition, including lanes never read before the fault. If a later hardware change adds an undefined-sample path, review the checkpoint conditions beside the fault contract. [Machine API and fault contract](../Architecture/MachineApi.md#observation-and-event-delivery) · [Board edge order](../../src/SDNES.Core/Hardware/Motherboard.cs)

## Reproduce the equivalence check

Build the replay harness once against the published source and again against the current worktree. It hashes full snapshots, selected settled traces with a hidden trigger and overflow, digital pixels, and a complete PCM WAV for four startup alignments. It excludes random session IDs and uses the same authored NROM and scheduled inputs for both builds.

```powershell
git worktree add --detach artifacts/demand-observation-baseline 54fcb02655010b2f675c7319f50f0c0eb76c06df
$baseline = (Resolve-Path artifacts/demand-observation-baseline).Path
$project = 'docs/Performance/ObservationReplay/ObservationReplay.csproj'
dotnet build $project -c Release --artifacts-path artifacts/demand-observation/replay-baseline -p:SourceRoot=$baseline
dotnet build $project -c Release --artifacts-path artifacts/demand-observation/replay-current
dotnet artifacts/demand-observation/replay-baseline/bin/ObservationReplay/release/ObservationReplay.dll | Set-Content artifacts/demand-observation/replay-baseline.txt
dotnet artifacts/demand-observation/replay-current/bin/ObservationReplay/release/ObservationReplay.dll | Set-Content artifacts/demand-observation/replay-current.txt
Compare-Object (Get-Content artifacts/demand-observation/replay-baseline.txt) (Get-Content artifacts/demand-observation/replay-current.txt)
```

The hash comparisons are distinct from the pinned AccuracyCoin, Blargg, CPU-vector, and local commercial NROM qualifications. [Validation inputs](../Validation/ValidationStrategy.md#full-local-release-regression) · [Original timing and profiling baseline](README.md)

### Package 1 validation

The exact replay matched published `54fcb02655010b2f675c7319f50f0c0eb76c06df` for all 16 digests across offsets 0, 2, 4 and 6. Directed tests cover observer attachment, atomic replacement, arming, disarming and detachment under paced execution. They compare a full settled snapshot and DAC events with an uninstrumented replay. An injected U2 fault on a non-dot transition preserves every prior reading even though no observer was attached. The existing manual and paced CPU-read fault cases also pass.

The full Release run passed 391 cases with no skips. It includes 366 standard cases, all 12 pinned AccuracyCoin qualifications, eight Blargg cases, four local cartridge cases, and the one case for all 2,560,000 CPU vectors. The Donkey Kong and Super Mario Bros. recorded ARGB SHA-256 values matched. The fixtures and raw results remain local. [Pinned fixture contracts and frame hashes](../Validation/ValidationStrategy.md#optional-fixture-run-results)

### Package 1 measurements

The same host, Release JIT, fixture and 2.2 million-transition warmup as the historical baseline were used. Package 1 used three trials of 4.8 million measured transitions per scenario, twice the original measured interval. The table gives medians and the observed package 1 range. Bare motherboard and motherboard-plus-catalog are unchanged controls. Their movement between batches illustrates runtime variation. [Benchmark method and host](README.md#host-and-workload)

| Scenario | Published transitions/s | Package 1 transitions/s | Package 1 range | Native speed | Managed B/transition |
|---|---:|---:|---:|---:|---:|
| Bare motherboard | 11,583,526 | 15,083,094 | 14,285,298–15,478,004 | 35.11% | <0.01 |
| Motherboard + full catalog | 641,719 | 782,861 | 665,415–980,671 | 1.82% | <0.01 |
| Headless machine | 496,311 | 1,168,235 | 1,060,024–1,202,550 | 2.72% | 72.01 |
| Headless video | 602,748 | 1,039,921 | 1,028,016–1,043,606 | 2.42% | 76.65 |
| Headless A/V | 570,987 | 1,021,894 | 968,146–1,069,501 | 2.38% | 76.67 |
| Headless runner | 663,858 | 1,240,286 | 1,081,411–1,247,224 | 2.89% | 71.99 |
| Graphical game | 662,708 | 1,102,105 | 997,008–1,104,460 | 2.57% | 78.07 |
| Graphical WAV | 551,777 | 975,728 | 943,065–1,124,666 | 2.27% | 78.03 |
| Workbench | 645,688 | 1,092,102 | 866,358–1,132,339 | 2.54% | 93.02 |
| Active analyzer | 552,926 | 992,726 | 984,802–1,040,196 | 2.31% | 98.28 |

The headless median was 2.35× the published rate. Graphical game, WAV and active analyzer medians were 1.66×, 1.77× and 1.80× respectively. The observed execution thread still used approximately one logical processor. A 4.8 million-transition headless trial triggered 21 generation-0 collections. WAV trials recorded 27–28 generation-0, 6–7 generation-1 and 6–7 generation-2 collections. The per-edge `MachineState` allocation remains visible in the 72 bytes per headless transition and is the subject of package 2. Acquiring full fault checkpoints remains a deliberate cost of exact post-fault inspection.
