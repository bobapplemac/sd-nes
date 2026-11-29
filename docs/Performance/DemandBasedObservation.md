# Demand-based observation

D44 subsequently retired anticipatory fault checkpoints. The checkpoint designs and measurements below describe the historical revisions. [Approved API change, equivalence and new benchmarks](FaultCheckpointReview.md#d44-approved-refinement)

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

## Reproduce the controlled timings

Run the tests and timers separately. Use the same build settings and fixture for every revision. On Windows with a graphical desktop, build both Release JIT harnesses and run the full scenario matrix.

```powershell
$build = 'artifacts/demand-observation/bench-current'
dotnet build docs/Performance/Headless/Headless.csproj -c Release --artifacts-path $build
dotnet build docs/Performance/Desktop/Desktop.csproj -c Release --artifacts-path $build
& docs/Performance/Run-Benchmarks.ps1 -Edges 4800000 -BuildPath $build -Output artifacts/demand-observation/current.csv
python docs/Performance/Summarize-Benchmarks.py artifacts/demand-observation/current.csv
```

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

## Package 2 design

Package 2 starts at `9be02c1`. The machine records clock and raster fields as a small value after a successful hardware edge. The machine separately owns session identity, power and fault state under the same lock. Only admitted state queries, snapshot queries and the return from a manual step construct the existing immutable `MachineState` record. Trace, video, audio, input admission and pacing consume the settled timestamp directly. A failed edge leaves the previous clock fields and signal checkpoint intact. A cold restart changes the session and clears the fault. Earlier returned snapshots keep their original values.

### Package 2 validation

The retained-state regression keeps earlier snapshots through master-clock steps, warm reset, power-off and a new power session. The full Release suite passed 392 cases with no skips, including all 12 pinned AccuracyCoin qualifications, the eight Blargg cases, the 2,560,000 CPU vectors and the local NROM fixtures. Both recorded commercial frame hashes matched. Full snapshots, traces, digital video and PCM WAV replay matched all 16 published-baseline digests across the four startup alignments.

### Package 2 measurements

These three-trial medians use the same 4.8 million measured transitions and 2.2 million warmup as package 1. Native speed is relative to 472,500,000/11 master transitions/s.

| Scenario | Package 1 transitions/s | Package 2 transitions/s | Package 2 range | Native speed | Managed B/transition |
|---|---:|---:|---:|---:|---:|
| Bare motherboard | 15,083,094 | 14,145,510 | 13,196,417–14,796,657 | 32.93% | <0.01 |
| Motherboard + full catalog | 782,861 | 652,110 | 637,968–762,515 | 1.52% | <0.01 |
| Headless machine | 1,168,235 | 1,102,053 | 1,004,372–1,205,868 | 2.57% | 0.02 |
| Headless video | 1,039,921 | 1,001,979 | 996,580–1,109,824 | 2.33% | 4.66 |
| Headless A/V | 1,021,894 | 1,065,363 | 995,909–1,082,520 | 2.48% | 4.68 |
| Headless runner | 1,240,286 | 1,076,756 | 1,022,041–1,179,338 | 2.51% | 0.01 |
| Graphical game | 1,102,105 | 1,135,370 | 1,010,135–1,327,348 | 2.64% | 5.48 |
| Graphical WAV | 975,728 | 1,055,786 | 974,110–1,066,070 | 2.46% | 5.56 |
| Workbench | 1,092,102 | 1,031,001 | 984,737–1,110,342 | 2.40% | 21.15 |
| Active analyzer | 992,726 | 1,056,310 | 989,177–1,060,937 | 2.46% | 23.95 |

Stepping without observers went from 72.01 to 0.02 allocated bytes per transition and from 21 to zero generation-0 collections in a trial. WAV went from 78.03 to 5.56 B/transition and from 27–28 to 6–7 generation-0 collections. Generation-1 and generation-2 counts in WAV remained at 6–7. The uncapped worker continued to use approximately one logical processor.

Three additional interleaved package 1 and package 2 trials per scenario used 12 million measured transitions with the same warmup. Headless medians were 1,054,213 and 1,011,576 transitions/s respectively. WAV medians were 974,418 and 950,477. Individual pairs favored both versions. Together with movement in the unchanged controls, these measurements leave throughput impact unresolved. The demonstrated benefit of package 2 is lower allocation and collection frequency. Relative to the published benchmark medians, cumulative headless, game and WAV throughput were 2.22×, 1.71× and 1.91× respectively in the full matrix.

## Profile after package 2

Package 2 is `5730625`. A 16 million-transition managed headless trial attributed 85.26% inclusive and 1.97% exclusive to settled publication, 83.06% inclusive and 80.01% exclusive to full catalog acquisition, and 10.69% inclusive and 2.86% exclusive to the motherboard step. These percentages describe CPU-classified stacks rooted in `AdvanceOneEdge` across the capture, including warmup. Optimized frames can be attributed to their visible callers. The worker used 13.84 CPU seconds in 14.02 wall seconds during the measured interval. Full catalog acquisition serves conservative fault checkpoints and explicitly requested full snapshots.

The WAV allocation capture recorded 65.68 MB in 12.05 million transitions. Allocation ticks primarily pointed to `VideoEvent[]`, `UInt32[]`, and `DisplayPixel[]`. The sampled leading types did not include `MachineState`. Complete GC suspensions totaled 5.14 ms in 10.77 s. The separate managed contention run measured 3.55 ms on the worker over 11.59 s. The WAV Speedscope export again attributed nearly all exclusive worker samples to the runtime monitor slow-path label. Measured worker CPU utilization and contention duration leave that exclusive attribution unresolved. The original Windows kernel tracing limitation still applies.

```powershell
$profile = 'artifacts/demand-observation/profile-current'
& docs/Performance/Run-ManagedTrace.ps1 -Scenario machine -Edges 16000000 -BuildPath $build -OutputDirectory $profile
& docs/Performance/Run-ManagedTrace.ps1 -Scenario wav -Edges 12000000 -BuildPath $build -OutputDirectory $profile -AllocationEvents
& docs/Performance/Run-ManagedTrace.ps1 -Scenario wav -Edges 12000000 -BuildPath $build -OutputDirectory $profile -ContentionOnly
```

The [original profiling instructions](README.md#reproduce) describe summarizing the Speedscope export and restricting allocation and contention metrics to the measured interval.

## Catalog dispatch experiment

Read always-known register and counter values with one callback and form the existing reading from the entry's constant known mask. Keep the complete reading callbacks for pins and registers with dynamic masks. Both selective reads and bulk fault capture use the same catalog path. The checkpoint gate and hardware code remain unchanged. The experiment tests whether fewer callback indirections improve the measured hotspot enough to justify the small catalog change.

The experiment used three interleaved Release JIT trials per version and scenario at 12 million measured transitions. The isolated board-plus-catalog median fell from 719,174 to 565,899 transitions/s. Headless machine medians were 973,113 and 1,067,007 respectively. The variant gave opposite results in the full machine and the isolated acquisition control. The added dispatch branch and the 21% isolated regression outweigh that mixed evidence. The variant was reverted.

A second candidate stores the private catalog entries directly in the existing array as immutable values. This preserves the single read callback and all catalog ordering, with no change to sampled data or checkpoint timing. The comparison tests whether removing one metadata indirection helps the same acquisition hotspot.

### Package 3 results

The one-line catalog entry change improved all three interleaved trials at 8.4 million measured transitions per scenario. Isolated catalog throughput rose from a median of 660,780 to 697,516 transitions/s (+5.6%). Observer-free machine throughput rose from 1,021,950 to 1,067,125 (+4.4%). The retained source uses one catalog and one sampling implementation.

The four-alignment directed fault test checks the bulk checkpoint against separate single-lane reads. All 367 standard Release tests passed, and all 16 replay digests matched the published baseline. The independent package 3 matrix used the same three 4.8 million-transition trials as packages 1 and 2.

| Scenario | Package 3 transitions/s | Range | Native speed | Managed B/transition |
|---|---:|---:|---:|---:|
| Bare motherboard | 12,710,016 | 11,807,918–14,109,974 | 29.59% | <0.01 |
| Motherboard + full catalog | 714,081 | 706,971–741,772 | 1.66% | <0.01 |
| Headless machine | 1,202,663 | 1,080,479–1,260,580 | 2.80% | 0.02 |
| Headless video | 1,085,687 | 1,016,248–1,146,729 | 2.53% | 4.66 |
| Headless A/V | 1,081,966 | 990,001–1,170,477 | 2.52% | 4.68 |
| Headless runner | 1,278,914 | 1,108,436–1,284,660 | 2.98% | 0.01 |
| Graphical game | 1,118,587 | 1,114,295–1,216,261 | 2.60% | 5.45 |
| Graphical WAV | 1,075,243 | 976,973–1,094,186 | 2.50% | 5.42 |
| Workbench | 1,259,986 | 1,158,873–1,348,528 | 2.93% | 18.09 |
| Active analyzer | 1,108,292 | 1,054,761–1,110,902 | 2.58% | 23.38 |

The observer-free headless trials still had zero collections. The WAV trials had 6–7 collections of each generation. The bare motherboard path was unchanged and illustrates variation across separate batches. The interleaved comparison is the stronger evidence for the catalog change.

## Reader-status experiment

On `37e6ec1`, test whether the settled publisher spends meaningful CPU time acquiring the reader buffer lock just to check closure. The package 2 WAV capture exposed `List.RemoveAll` and `ObservationReader.Closed` together on about 9% of sampled stacks, with unresolved exclusive runtime attribution. Compare equivalent uncapped headless A/V and graphical WAV workloads. An internal volatile closure flag would let the simulation skip the status locks. Publication, buffer drains, final timestamps and closure would still use the same lock, and publication would still check closure while holding it.

Three interleaved 12 million-transition trials per workload put the headless A/V medians at 1,108,346 with the lock and 1,107,430 with the volatile flag. WAV medians were 1,026,105 and 1,057,732, with individual pairs favoring both versions. The evidence did not justify changing synchronization, and the experiment was reverted.

## Execution-lock experiment

Test holding the execution lock across successive runner edges until a control request or configured pacing requires `Monitor.Wait`. The existing wait releases the monitor. Each master edge still checks the pending admission ticket before advancing, so there is no change to the earliest boundary at which a command can take effect. This removes an uncontended acquire/release pair per edge in the continuous runner. Compare uncapped runner and graphical WAV to measure whether that work is significant beside fault-checkpoint acquisition.

Three interleaved 8.4 million-transition trials per workload put the runner medians at 1,149,020 with per-edge acquisition and 1,129,794 with the longer hold. WAV medians were 1,001,738 and 1,014,808. The small WAV gain and mixed runner results did not support a longer monitor hold, and the experiment was reverted.

## Package 4 design

The follow-up headless profile at `37e6ec1` still attributed 81.24% inclusive and 77.72% exclusive to full catalog acquisition. The worker used 12.23 CPU seconds in 12.30 wall seconds. The largest remaining candidate is repeated acquisition of the APU register group inside one CPU cycle.

The RP2A03G changes APU diagnostic state at CPU-cycle closure. This includes APU register writes, status reads, frame and channel clocks, completed DMC reads, and shared reset sampling. Those paths do not change APU register readings between CPU boundaries. A fault checkpoint can retain that group within the same completed CPU-cycle index and acquire it afresh at the first checkpoint in a new cycle. Other lanes retain the existing full acquisition schedule. Keep one CPU-cycle marker for the checkpoint as a whole and clear it on cold power-on. Live snapshots and selected trace acquisition still use the settled-edge path. No extra hardware cadence, deferred execution, or observer history is introduced. [CPU clock and register accesses](../../src/SDNES.Core/Hardware/Cpu/Rp2A03G.cs) · [DMA completion](../../src/SDNES.Core/Hardware/Cpu/Rp2A03G.Dma.cs)

### Package 4 validation

The directed U2 fault fixture programs `$4011` before a non-dot fault and compares every preserved reading with a separate single-lane read, across all four startup alignments. Both package 3 and package 4 passed the full 392-case Release suite with no skips, including commercial frame hashes, the 12 pinned AccuracyCoin qualifications, eight pinned Blargg cases, and all CPU vectors. All 16 published-baseline replay digests also match package 4.

### Package 4 measurements

Three interleaved 12 million-transition trials per workload improved the observer-free machine median from 1,038,212 to 1,981,629 transitions/s (+90.9%) and the graphical WAV median from 1,016,969 to 1,859,048 (+82.8%). Each headless and WAV pair favored the package 4 change.

The full 4.8 million-transition matrix contains three successful fresh-process trials in each scenario. One WAV launch was excluded when Windows reused a process ID with an existing file name. The harness now uses a unique file name before timing begins, and the remaining trials used that fix. The failed start produced no benchmark sample.

| Scenario | Package 4 transitions/s | Range | Native speed | Managed B/transition |
|---|---:|---:|---:|---:|
| Bare motherboard | 12,548,846 | 11,977,004–12,806,523 | 29.21% | <0.01 |
| Motherboard + full catalog | 727,974 | 662,288–781,606 | 1.69% | <0.01 |
| Headless machine | 1,949,751 | 1,904,446–2,123,412 | 4.54% | 0.02 |
| Headless video | 2,161,395 | 2,018,007–2,163,014 | 5.03% | 4.66 |
| Headless A/V | 2,036,135 | 1,966,711–2,204,133 | 4.74% | 4.68 |
| Headless runner | 2,187,095 | 2,089,877–2,244,994 | 5.09% | 0.01 |
| Graphical game | 2,047,828 | 2,024,149–2,137,194 | 4.77% | 5.30 |
| Graphical WAV | 1,690,786 | 1,671,575–1,780,388 | 3.94% | 5.45 |
| Workbench | 2,051,113 | 2,001,705–2,053,192 | 4.78% | 13.20 |
| Active analyzer | 1,823,376 | 1,810,832–1,872,661 | 4.24% | 15.92 |

Compared with the published matrix, the cumulative medians were 3.93× for headless stepping, 3.09× for graphical gameplay, 3.06× for graphical WAV, and 3.30× for the active logic analyzer. Headless trials still had zero collections. The WAV trials had seven collections of each generation. The uncapped simulation worker used approximately one logical processor.

In the final headless profile, bulk catalog acquisition accounted for 71.35% inclusive and 66.81% exclusive. The motherboard step accounted for 16.45% inclusive and 4.91% exclusive. The worker used 7.53 CPU seconds in 7.57 wall seconds during 16 million measured transitions. The core checkpoint remains the largest cost. Extending cross-edge reuse to CPU or PPU readings would require tracking additional timing conditions such as the PPU CPU port, reset and in-flight bus changes.

## DAC publication experiment

From package 4 (`42cd403`), test sampling DAC changes only after CPU-cycle closure. The package 4 audit established that writes, channel clocks, DMC completion, and reset can change DAC levels at those boundaries. Reader attachment still receives the current initial level, and video still publishes before audio on coincident boundaries. The candidate also moves closed audio-reader cleanup to those same boundaries. It leaves the public record timestamps and recording stop edge intact. Compare observer-free headless and graphical WAV execution to measure how much work the candidate removes.

Across three interleaved 12 million-transition trials per workload, headless medians were 1,874,068 with per-edge sampling and 1,831,457 with CPU-boundary sampling. WAV medians were 1,983,434 and 1,863,704 respectively. The candidate was reverted. The lower cost of retained APU fault checkpoints in package 4 does not depend on a change to functional audio delivery.

## Native AccuracyCoin menu run

The pinned ROM at `fa5e13463e497626cc3c460662f9d56a08d75603` reported **146/147** with zero skipped on both the published motherboard and package 4. The two direct motherboard replays used the same default startup alignment and stepped every transition. They matched every recorded CPU, raster and tally checkpoint. The transcript SHA-256 was `164151CC56D17C754904D1EA60534C138A4A22573EE56553B1E2ACED21CDF952` for each run. The result was first observed at edge 2,960,059,440 and remained stable 20 million transitions later. The run used the ROM's own menu and tally. This is separate from the 12 pinned automated qualification cases, all of which passed.

For reproduction, power on the fixture and step 28,589,440 transitions. Hold controller 1 Start from the next edge for 1,470,000 transitions, then release it. Continue executing and inspect the fixture's physical WRAM at `$0035`, `$0037`, `$0038`, `$003F` and `$0700`. These hold the running flag, result count, pass count, skipped count and result-screen NMI entry respectively. Around edge 470 million the busy flag and tally temporarily clear inside the run. Continue until the ROM produces a stable positive tally and installs the result-screen NMI jump. [Pinned menu and tally code](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L836-L1150)

## Owner review

| Revision | Change |
|---|---|
| `54fcb02655010b2f675c7319f50f0c0eb76c06df` | Published reference and pre-optimization baseline |
| `9be02c11aa7c4521661fd0c7936927a238897685` | Demand-based settled signal acquisition and runtime trace registration |
| `5730625ebb330d093787d0099a25532bc5c171aa` | Demand-based immutable machine state materialization |
| `37e6ec1ff1e57b5ce9d011978711d111e2928a84` | Compact immutable catalog entries |
| `42cd4034fe2439d6128969334a0b0f9a132a7243` | Reuse APU readings within a CPU cycle for fault checkpoints |
| `bafdb92a1d882c8f4473d4bf70b30436cd1c9b93` | Reuse settled sprite output readings between chip clock boundaries |
| `aa38660a2b8887044e3dc7d0525d57ae8290df62` | Store connected bus drivers directly in wiring order |
| `a23ebf614b48f325360984586875119a12265f84` | Read CPU pin inputs once during publication |
| `3b77a9add571a609a78ac88026732be93587c65e` | Validate catalog source and destination ranges once per bulk read |

The implementation retains the ability to inspect the complete successful boundary after an undefined sample. Further reductions in checkpoint frequency would need to cover faults after bus resolution and partial chip state changes. Reusing other chip groups across transitions would need their own timing proof. The experiments give no basis for changing the runner or reader lock architecture, or for changing functional DAC sampling. Keep the current Release JIT configuration. [Source review paths](../Planning/OwnerReview.md#demand-based-observation-review)

## Package 5 sprite-output checkpoints

The [fault contract audit](FaultCheckpointReview.md) records the purpose of the full preceding-edge checkpoint and a proposal for owner review. This package preserves the current contract by retaining the 48 sprite-output readings until the next PPU dot or a CPU-cycle boundary that could assert reset. The directed sprite trace checks a newly shifted byte and its retention across all seven following sub-dot transitions. The four-alignment U2 fault fixture continues to compare every post-fault lane against an independent direct reading.

Three interleaved 12 million-transition trials per workload improved headless median from 1,979,656 to 2,698,999 transitions/s (+36.3%) and graphical WAV from 1,820,097 to 2,243,062 (+23.2%). Each measured pair favored the candidate. All 367 standard Release cases and all 16 published replay digests matched before the full qualification.

The full 392-case Release qualification then passed with zero skips. The standard matrix used three successful 4.8 million-transition trials in each scenario. Idle headless execution remained at 0.02 managed B/transition with zero collections. WAV used 5.33 B/transition and recorded six to seven collections of each generation. The board source was unchanged in this package.

| Scenario | Package 5 transitions/s | Native speed |
|---|---:|---:|
| Bare motherboard | 12,570,595 | 29.26% |
| Motherboard + full catalog | 859,229 | 2.00% |
| Headless machine | 2,738,808 | 6.38% |
| Headless video | 2,760,040 | 6.43% |
| Headless A/V | 2,629,392 | 6.12% |
| Headless runner | 2,844,907 | 6.62% |
| Graphical game | 2,461,498 | 5.73% |
| Graphical WAV | 2,033,126 | 4.73% |
| Workbench | 2,429,833 | 5.66% |
| Active analyzer | 2,214,545 | 5.16% |

## Shared bus driver experiment

The bare board is identical in `42cd403` and `bafdb92`. A separate 150 million-transition profile of that board reached 14,100,091 transitions/s. CPU samples attributed 9.23% exclusive to `DataBus8.Resolve`, 11.14% to `SettlePpuMemoryPins` and 9.13% to `DriveCpuBusPins`. The worker used 10.55 CPU seconds in 10.64 wall seconds. Test storing the connected bus drivers directly in an array expanded at connection time. This keeps the same explicit `foreach` at each resolution and removes the `List<T>` enumerator from the settled path. Every driver still contributes at each resolution. Driver attachment, masks, retention, register effects and fault timing use the existing contract.

Four interleaved trials per version put bare-board medians at 14,678,643 and 14,619,490 transitions/s over 96 million measured transitions. This does not establish a bare-board gain. Headless medians over 12 million transitions were 2,499,917 and 2,754,351 (+10.2%), with all four pairs favoring the array. Three further interleaved desktop pairs put gameplay at 2,489,731 and 2,530,153 (+1.6%) and WAV at 2,264,992 and 2,263,317 (−0.1%). The separate short matrix gave 2,579,635 headless, 2,344,132 game and 1,991,903 WAV transitions/s for the array. Its bare control also moved materially between batches. The paired trials show a headless benefit and broadly unchanged desktop throughput. Managed bytes per headless transition stayed at 0.02 with zero collections.

The directed bus case confirms that connecting and driving another source leaves the published pins alone until resolution and that the prior driver still contributes. All 392 Release cases, all 16 published replay digests, and the byte-for-byte native AccuracyCoin transcript including its complete result page matched. The retained change is limited to how the existing bus stores its connected driver references.

## CPU pin publication experiment

`DriveCpuBusPins` was about 9% exclusive in the bare-board profile. The paired baseline for this experiment is `aa38660`. Read reset level, current read/write direction and the internal controller-read address once during pin publication. Reuse those local values for the dependent outputs. Keep external DMA address generation separate from internal controller decode and keep every pin assignment on the same edge. This uses the existing combination of chip-owned state and shared output pins.

Four interleaved bare-board pairs of 96 million transitions improved the median from 14,787,127 to 15,314,028 transitions/s (+3.6%). Each pair favored reading the pin inputs once. Four interleaved 12 million-transition pairs put headless medians at 2,760,012 and 2,762,535. Desktop game medians were 2,563,620 and 2,521,994. The experiment establishes a bare-board improvement with little overall change in the complete machine. The directed controller trace checks both active-low read-select pins together. All standard Release tests and all 16 published replay digests matched before full qualification.

All 392 full Release cases passed with zero skips. The native AccuracyCoin transcript and result page again matched the published run byte for byte. The follow-up headless profile over 24 million measured transitions attributed 68.43% inclusive to `SampleSettledSignals` and 19.34% to the motherboard step. The worker used 8.95 CPU seconds over 9.06 wall seconds. The snapshot proposal remains pending owner review.

## Catalog reader layout experiment

At `a23ebf6`, catalog acquisition remains the largest measured cost. Compare reading the existing callbacks from one array built from the catalog at initialization. This keeps a single definition of each signal and preserves public IDs, ordering and checkpoint masks. Both sparse and bulk reads use the same callbacks. It adds one small static array of references and does not track new per-device or per-edge state.

Three interleaved 12 million-transition trials per workload put the isolated catalog medians at 802,779 and 789,576 transitions/s. Headless medians were 2,673,668 and 2,699,401. Graphical gameplay medians were 2,579,979 and 2,551,440. The standard suite and exact replay passed. The isolated catalog was slower and the complete machine results were mixed. The added array was reverted.

## Catalog range experiment

The local .NET 10 Release Tier 1 listing for `SampleRange` shows one range check on the destination and one on the source for each reading. Test forming equal-sized source and destination spans once before iterating. The two spans describe the requested range directly, reusing the existing catalog and readers with no new state or changes to acquisition decisions.

The candidate's Tier 1 listing validates the two ranges before the loop. The separate bounds check inside an inlined sprite-register accessor remains. Three interleaved 12 million-transition trials per workload put catalog medians at 811,754 and 827,199 transitions/s (+1.9%), headless at 2,759,088 and 2,898,077 (+5.0%), and desktop gameplay at 2,479,096 and 2,531,886 (+2.1%). All 367 standard Release cases and all 16 published replay digests matched before full qualification.

The full 392-case Release qualification passed with zero skips. The matrix below uses three trials of 8.4 million measured transitions after the same 2.2 million-transition warmup. The headless machine used 0.02 managed B/transition and zero collections, while WAV used 5.25 managed B/transition and 11 collections of each generation. The motherboard source here is unchanged from the previous native AccuracyCoin verification at `a23ebf6`.

| Scenario | Transitions/s | Native speed |
|---|---:|---:|
| Bare motherboard | 14,885,448 | 34.65% |
| Motherboard + full catalog | 831,533 | 1.94% |
| Headless machine | 3,007,931 | 7.00% |
| Headless video | 2,840,514 | 6.61% |
| Headless A/V | 2,819,519 | 6.56% |
| Headless runner | 2,942,357 | 6.85% |
| Graphical game | 2,652,774 | 6.18% |
| Graphical WAV | 2,360,205 | 5.49% |
| Workbench | 2,702,491 | 6.29% |
| Active analyzer | 2,323,876 | 5.41% |

## Divider rollover experiment

The post-pin-publication bare-board capture attributed 6.34% exclusive to the PPU clock method and 1.97% to the CPU clock method. Test expressing rollover as a counter reaching its hardware divider period, with the incoming Boolean edge qualification, first-dot delay, reset handling and all later operations in the original order. The CPU repeats after 24 master transitions and the PPU repeats after eight. Compare paired board, headless and game workloads against `3b77a9a`.

Four interleaved pairs put bare-board medians at 15,074,295 and 15,207,220 transitions/s (+0.9%), headless at 2,984,693 and 2,970,635 (−0.5%), and gameplay at 2,667,421 and 2,709,486 (+1.6%). Board trials used 96 million transitions and machine and game trials used 12 million. The candidate passed the standard suite, including four divider cases, and all 16 replay digests matched. The throughput results were small and mixed, so the change was reverted.

## PPU memory strobe experiment

The post-pin-publication bare-board profile attributed 11.72% exclusive to `SettlePpuMemoryPins`. Test reading ALE and `/RD` once per call and using their levels to select the ordinary data, overlap or address path. Keep the same U2 sample, the old-address data drive on a newly asserted read, and both evaluations where the overlap can present a different address. The experiment changes the shape of the branch, with no deferred settling or new pin cache across transitions.

Four interleaved pairs put bare-board medians at 15,277,612 and 15,136,717 transitions/s (−0.9%), headless at 2,968,315 and 2,949,977 (−0.6%), and gameplay at 2,655,462 and 2,704,358 (+1.8%). Board trials used 96 million transitions and machine and game trials used 12 million. All 367 standard Release cases and all 16 replay digests matched. The mixed throughput results did not support replacing the existing strobe order and branching, and the candidate was reverted.

## Remaining measured cost

A 24 million-transition managed headless capture of retained `3b77a9a` attributed 67.53% inclusive to catalog acquisition and 19.44% to the motherboard step. The worker used 8.41 CPU seconds in 8.39 wall seconds, within the resolution of the Windows thread accounting. The experiment captured 2.86 million transitions/s. A caller asking for an unobserved pin after failure still has a settled result under the current contract. Larger savings would require reducing retrospective acquisition or adding more timing-dependent state reuse. The former is a documented owner decision, and the latter needs a new timing proof and a complexity tradeoff that the remaining local experiments do not justify. [Fault contract proposal](FaultCheckpointReview.md#simpler-alternatives-and-approval-boundary)
