# Pre-optimization performance baseline

## Published revision and verification

The public development preview is [54fcb02655010b2f675c7319f50f0c0eb76c06df](https://github.com/bobapplemac/sd-nes/commit/54fcb02655010b2f675c7319f50f0c0eb76c06df). GitHub `main` fast-forwarded from `329994e0e77b9e2386b0844b004348506f195b94`. The push published only `main` and retained the prior history. The owner authorized a preview and approved D30 for the current frontend. Component-level VAL-012, acceptance gates, and release approval remain open. [Owner integration and limitations](../Planning/OwnerReview.md#owner-integration-demonstration)

The fresh Release gate passed 361 standard tests. A broader run of the same source passed 373 cases with no skips, covering the standard suite, eight pinned Blargg cases, and four local cartridge checks. It finished after publication. The separate pinned CPU-vector case passed all 2,560,000 scenarios. The two local NROM frame hashes matched the recorded baselines. The AccuracyCoin pages were outside this rerun and retain their prior qualification record. Tracked paths and outgoing history were inspected for generated output, excluded assets, fixture binaries, and common credential signatures. The only binary data in the preview is the two licensed Persune `.pal` tables, scoped under MIT-0. The source and Windows publish notices were checked against restored dependency metadata and the bundled palette digests. Tests, benchmark outputs, and third-party fixtures stayed local. [Fixture contracts and previous results](../Validation/ValidationStrategy.md#full-local-release-regression) · [Palette provenance](../Frontends/FrontendPlan.md#game-window-color-palettes)

## Host and workload

- AMD Ryzen 9 5950X with 16 physical cores and 32 logical processors, ASRock X570 Pro4, NVIDIA GeForce RTX 3070, and the AMD Ryzen High Performance power plan. No process affinity override was used.
- Windows 11 25H2 build 26200.8037 x64, .NET SDK 10.0.401, host runtime 10.0.12, Avalonia Desktop 12.1.6, Release configuration with the existing JIT and GC defaults.
- One authored NROM-128 fixture initializes the PPU, enables background and sprite rendering, starts a steady pulse-channel tone and executes a fixed CPU loop. It is generated in memory from source. No commercial ROM or game interactions enter the benchmark. Timing uses startup offset 0 and the baseline's normal cold boot.
- Each trial uses a fresh process and advances 2.2 million master transitions before timing 2.4 million more. Bare and step-driven headless runs execute exact counts. Headless runner and desktop cases use the unchanged uncapped background runner and a threshold checked every 10 and 40 ms respectively. The CSV records the actual edge delta, including threshold overshoot. The Windows desktop uses native Avalonia windows and the existing render, audio, and control timers. The headless A/V cases drain every 15,000 transitions. Profile captures are separate runs from the reported throughput trials.
- `board` executes the motherboard directly. `catalog` adds one call to the existing settled signal sampler per edge without a machine or observer. `machine` steps the complete machine with no attached observers. `video` drains and assembles video. `av` also resamples portable PCM, with no device or file sink. `runner` is the uncapped machine without readers. `game` opens the desktop with live audio. `wav` replaces live audio with the recorder and writes to local disk. `workbench` adds the instrument window with no capture. `analyzer` starts the default immediate `Board.MasterClock` and `Rp2A03G.M2` capture on the workbench. This high-rate analyzer configuration exercises the bounded buffers and may overrun.

The trial timer uses `Stopwatch`. Process GC bytes and collection deltas come from the runtime. Windows reports user plus kernel CPU time per OS thread, aggregated across logical-processor migrations. The headless synchronous runner knows its calling OS thread ID. The continuous runner uses the highest-CPU thread, cross-checked against the managed recording's `NesMachine.RunMasterClock` stack. Tick resolution makes sub-second thread percentages unreliable. UTC timestamps align diagnostics to the measured interval and are separate from the monotonic throughput timer.

## Release JIT throughput

Each row uses three trials. The earlier exploratory trials that overlapped with the independent regression were excluded. Rates and costs below are medians. Whole-process CPU time includes threads that can run in parallel with simulation.

| Scenario | Transitions/s | Observed range | Wall ns/transition | Process CPU ns/transition | Managed B/transition | Gen 0 / 1 / 2 collections per trial |
|---|---:|---:|---:|---:|---:|---|
| Bare motherboard | 11,583,526 | 10,682,134–13,393,246 | 86.3 | 104 | <0.01 | 0 / 0 / 0 |
| Motherboard + settled signal catalog | 641,719 | 629,390–874,750 | 1,558.3 | 1,563 | <0.01 | 0 / 0 / 0 |
| Complete headless machine | 496,311 | 472,629–570,813 | 2,014.9 | 2,018 | 72.02 | 10 / 0 / 0 |
| Headless video | 602,748 | 500,699–603,614 | 1,659.1 | 1,654 | 76.66 | 10 / 0 / 0 |
| Headless audio and video | 570,987 | 564,327–596,953 | 1,751.4 | 1,758 | 76.68 | 10 / 0 / 0 |
| Headless continuous runner | 663,858 | 514,357–675,740 | 1,506.3 | 1,514 | 72.00 | 10 / 0 / 0 |
| Graphical game, live audio | 662,708 | 609,999–663,037 | 1,509.0 | 1,560 | 78.65 | 14–15 / 3–4 / 3–4 |
| Graphical game, WAV recording | 551,777 | 532,068–558,014 | 1,812.3 | 1,906 | 78.49 | 13–14 / 2–3 / 2–3 |
| Game with workbench | 645,688 | 583,430–655,170 | 1,548.7 | 1,761 | 103.75 | 17–18 / 17–18 / 2–3 |
| Game with workbench and analyzer | 552,926 | 534,125–604,754 | 1,808.6 | 2,019 | 114.04 | 20–21 / 20–21 / 4–5 |

Three additional 24-million-transition bare-board trials reached a median of 14.19 million transitions/s, ranging from 13.65 to 14.70 million. That is about one-third of the native 42.95 million transitions/s on this host, even before the machine and presentation layers. The ordinary stepped board trial is short enough that process and thread CPU accounting ticks are coarse.

### Layer costs

- **Settled diagnostics.** Invoking the existing 241-reading signal catalog on the same bare board added about **1.47 µs/transition** between medians and almost no allocation. This is a large CPU cost before any attached view, audio, queuing, or per-edge allocation. It accounts for roughly three-quarters of the median complete headless cost in this comparison. Ratios across separately JIT-compiled processes are approximate.
- **Machine and headless outputs.** The no-observer machine allocated about **72 B/transition**. Video raised that by 4.64 B/transition and produced three completed frames per interval without drops. Adding portable PCM produced 2,682 samples per interval with no dropped DAC records, adding about 0.02 B/transition and **92 ns/transition** between median wall costs. Video alone and the continuous runner sometimes finished faster than the stepped no-observer case. Run-to-run variation prevents assigning a reliable positive CPU delta to those two comparisons. The allocation deltas are consistent.
- **Game window and recording.** The live game and the observer-free runner had similar median wall cost. The game added about **46 ns/transition** of whole-process CPU and **6.65 B/transition**. WAV mode measured **303 ns/transition** more wall cost than the live game in these trials, delivering 1.28% of native speed. This is the difference between complete output modes and includes their effect on the GUI and worker. The experiment does not isolate the cost of disk I/O.
- **Workbench and analyzer.** Compared with the game window, the workbench added about **201 ns/transition** of whole-process CPU and **25.10 B/transition**. Compared with the idle workbench, the active analyzer added about **260 ns/transition** of wall cost and **10.29 B/transition**. The default high-rate capture dropped about 4.66 million records across one full warmup and trial, with that loss visibly reported. These results characterize the current bounded analyzer under overload.

## CPU and thread waits

The uncapped simulation worker used essentially one logical processor's worth of CPU time in every multi-second JIT trial. The separate WAV wait probe measured **14.91 s of worker CPU in 14.97 s wall time** (99.6%). All 435 sampled worker states were `Running`. This uses time charged to the thread across processor migrations. It is compatible with individual logical-processor graphs showing lower utilization. Short waits can fall between polls.

The **350,000 transitions/s paced control** achieved 350,130 transitions/s. Its worker used 5.42 CPU seconds in 8.57 wall seconds (63.2%). The state probe observed 223 `Running`, 26 `Wait/UserRequest`, one `Wait/EventPairLow`, and one `Standby` samples. The script requests a 10 ms sleep. The effective poll rate was about 29 samples/s, and the sampled states are a coarse indicator. The CPU-time ratio is the stronger quantitative measure. The separate managed contention trace found 95 completed monitor contentions totaling 3.09 ms process-wide and 71 totaling **1.93 ms on the worker during a 17.26 s trial**. This measures reported managed contention and leaves uncontended synchronization cost in the CPU totals.

Windows Performance Recorder 10.0.26100 refused to start `CPU.Verbose.File` with `0xc5585011`, “Failed to enable the policy to profile system performance.” Exact kernel context-switch stacks and ready/wait durations are unavailable from this session. Windows thread-time accounting, state sampling, and the managed contention events still establish that the uncapped worker was compute-saturated in the measured runs. The WAV mode adds some measured cost, and these results give no evidence that the simulation spent a substantial share of its time blocked on disk, pacing, or synchronization in that mode.

### Managed CPU samples

These are CPU-classified weights from .NET trace 10.0.750501, filtered to the benchmark's execution root on the matching OS thread. The selected stacks include warmup. Percentages within the inclusive column overlap. Optimized inlining can place work on a visible caller.

| Capture | Method or frame | Inclusive | Exclusive |
|---|---|---:|---:|
| Board + catalog | Benchmark `StepBoard` loop | 100.00% | 81.64% |
| Board + catalog | `Motherboard.StepClockEdge` | 12.02% | 3.06% |
| Board + catalog | `Motherboard.SettlePpuMemoryPins` | 2.93% | 2.32% |
| Board + catalog | `DataBus8.Resolve` | 1.54% | 1.54% |
| Headless machine | `NesMachine.PublishSettledEdge` | 93.69% | 90.62% |
| Headless machine | `Motherboard.StepClockEdge` | 4.32% | 0.81% |
| WAV desktop | `NesMachine.AdvanceOneEdge` | 98.71% | 0.01% |
| WAV desktop | `NesMachine.PublishSettledEdge` | 98.70% | 0.06% |
| WAV desktop | Runtime `Monitor.Enter_Slowpath` label | 99.87% | 99.87% |

The desktop trace's almost uniform `Monitor.Enter_Slowpath` leaf is unresolved attribution. The measured wait durations are far too small to interpret that label as blocked time. The independently timed board-plus-catalog case reproduces most of the machine's per-edge cost with no machine lock or readers. The headless samples and the controlled benchmark both point to settled publication and its all-signal sampling. Fine-grained exclusive attribution within that path remains unresolved.

## Allocation and garbage collection

The process allocated **330.38 MB** over **4.21 million transitions** in a separate WAV allocation trace. The largest allocation-tick attribution was `SDNES.MachineState` at 302.01 MB across 2,833 ticks. The next three were `VideoEvent[]` at 18.63 MB, `UInt32[]` at 2.95 MB, and `DisplayPixel[]` at 1.11 MB. Tick weights are sampled attribution to the object that crossed an allocation threshold. Exact aggregate bytes come from the runtime counter. The 72.02 B/transition in the observer-free trial and the dominant `MachineState` attribution both support examining snapshot materialization.

The allocation trace counted 17 depth-0, two depth-1, and four depth-2 collections. The complete intervals attributed to collection or preparation for collection totaled **7.32 ms** in **7.23 s** (about 0.10%) in this capture. Collection frequency and allocation volume rise with frontend activity. The measured stop-the-world pauses were a small share of elapsed time in this run. [Runtime GC events and allocation ticks](https://learn.microsoft.com/en-us/dotnet/fundamentals/diagnostics/runtime-garbage-collection-events)

## Native AOT experiment

The standalone headless harness and the unchanged CLI published as `win-x64` Native AOT with the installed Visual Studio C++ workload. The CLI executable ran `--help`. Its executable was 1,908,736 bytes before counting symbols or notices. These are deployment experiments. The desktop deployment and the existing JIT configuration remain as published. [Native AOT prerequisites](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/)

| Native AOT workload | Median transitions/s | Range in three trials | Managed B/transition |
|---|---:|---:|---:|
| Bare motherboard | 7,918,427 | 7,911,343–7,927,288 | 0.01 |
| Headless machine | 471,412 | 434,095–473,333 | 72.02 |
| Headless video | 465,239 | 444,666–468,834 | 76.66 |
| Headless A/V | 466,872 | 445,580–468,797 | 76.69 |

Native AOT was slower for these steady-state workloads. It remains a potential deployment configuration, and the headless build demonstrates feasibility independent of the graphical toolkit. Startup latency and GUI AOT compatibility were outside this comparison. No build defaults were changed.

## Recommendations for review

| Priority | Class | Evidence and next investigation |
|---|---|---|
| 1 | B · Canonical readability | Prototype demand-based settled signal acquisition only after approval. The catalog-only increment is about 1.47 µs per edge. Examine which sampling is required for enabled trace lanes, ordinary reads, and the last settled snapshot on a fault. Preserve exact timestamps, values, masks, and fault-boundary results. Compare signal and trace output byte for byte with the baseline. |
| 2 | B · Canonical readability | Review why `MachineState` is materialized on each edge and whether the machine can expose the same immutable snapshots with less per-edge allocation. The observer-free machine spends about 72 B per transition, and frontend runs increase GC frequency. Preserve state ownership and the admitted boundary. |
| 3 | B · Canonical readability | Isolate the cost of workbench projections, the analyzer's high-frequency capture and WAV writes only if the first two investigations leave those costs significant. Separate acquisition, drain and render costs in the benchmarks. Keep drop diagnostics and the completeness requirements for WAV. |
| 4 | A · Compiler, build and runtime | Retain Release JIT as the main benchmark and deployable configuration. Native AOT built successfully for headless use and ran slower in these samples. Keep it as an optional deployment experiment. Compare startup and supported deployment behavior before choosing a shipping AOT target. |
| 5 | C · Equivalent alternate compile-time path | Consider a separately benchmarked signal projection implementation only if a simpler demand-based design leaves measured dispatch cost. Keep the readable path canonical and require equivalence across all alignment, contention, reset, trace, and fault tests before considering a separate compilation path. |
| 6 | D · Future SD-NES-Turbo | Instruction-, dot-, or scanline-level batching that changes which transitions and interactions are observable belongs in a derivative. The bare board's approximately one-third-native throughput provides context for the scale of a real-time target. |

This investigation changed the benchmark tools and documentation. Production architecture, build defaults and hardware execution remain at the published revision. The recommendations require collaborative review before substantive optimization.

## Reproduce

Run from the repository root. The benchmark projects alongside this report are standalone. Check that `git diff 54fcb02655010b2f675c7319f50f0c0eb76c06df -- src SD-NES.slnx global.json` is empty before benchmarking the published implementation. Stop unrelated jobs for the throughput runs. Desktop trials briefly open and close real windows automatically.

```powershell
dotnet build docs/Performance/Desktop/Desktop.csproj -c Release --artifacts-path artifacts/performance/jit-build
& docs/Performance/Run-Benchmarks.ps1
python docs/Performance/Summarize-Benchmarks.py artifacts/performance/raw/jit.csv

dotnet publish docs/Performance/Headless/Headless.csproj -c Release -r win-x64 -p:PublishAot=true --artifacts-path artifacts/performance/aot-build -o artifacts/performance/aot
& docs/Performance/Run-Benchmarks.ps1 -NativeAot -Scenarios board,machine,video,av -Output artifacts/performance/raw/aot.csv
python docs/Performance/Summarize-Benchmarks.py artifacts/performance/raw/aot.csv
```

Profiling uses .NET trace 10.0.750501, the TraceEvent reader below, and Python 3.9.5 for summaries. Use the worker ID and UTC timestamps from the corresponding trial line. The Speedscope script recognizes CPU-classified stacks and removes the `CPU_TIME` marker when identifying exclusive leaves. Optimized and inlined frames can be attributed to their visible caller. Use Windows Performance Analyzer's CPU Usage (Precise) view with WPR's CPU profile when the host permits kernel sampling. The fallback wait probe samples Windows scheduler state and wait reason after requesting a 10 ms sleep. Sampling resolution and Windows scheduling limit attribution of short waits. Managed monitor events and per-thread CPU time provide separate checks. [Managed profiling](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-trace) · [Windows CPU analysis](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/cpu-analysis)

```powershell
dotnet tool install dotnet-trace --version 10.0.750501 --tool-path artifacts/performance/tools
dotnet build docs/Performance/TraceReport/TraceReport.csproj -c Release --artifacts-path artifacts/performance/analysis-build
& docs/Performance/Run-ManagedTrace.ps1 -Scenario wav
& docs/Performance/Run-ManagedTrace.ps1 -Scenario machine -Edges 6000000
& docs/Performance/Run-ManagedTrace.ps1 -Scenario catalog -Edges 6000000
& docs/Performance/Run-ManagedTrace.ps1 -Scenario wav -ContentionOnly
& docs/Performance/Run-ManagedTrace.ps1 -Scenario wav -AllocationEvents
& docs/Performance/Run-WaitProbe.ps1 -Scenario wav
& docs/Performance/Run-WaitProbe.ps1 -Scenario wav -Edges 3000000 -TargetEdgesPerSecond 350000
python docs/Performance/Summarize-Speedscope.py artifacts/performance/raw/wav-managed.speedscope.json <thread-id> --root NesMachine.RunMasterClock --cpu
dotnet artifacts/performance/analysis-build/bin/TraceReport/release/TraceReport.dll artifacts/performance/raw/wav-managed.nettrace <start-utc> <end-utc> <thread-id>
```

Raw allocations, trace files, benchmark WAVs and build output belong under ignored `artifacts/performance/`.
