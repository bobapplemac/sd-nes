# Performance after D44

The owner-approved D44 revision, `2f4cee46ddcf3fd3de61b2d7b0b69ee288845627`, removes anticipatory fault checkpoints. Its intentional API differences, successful replay checks, full matrix and profiles are in the [D44 report](FaultCheckpointReview.md#d44-approved-refinement). The published baseline and its historical measurements remain in the [original performance report](README.md).

## Audio and video reader cleanup

The D44 WAV profile recorded 48.18 million transitions and used 5.84 worker CPU seconds in 5.93 wall seconds. The managed stack export still gives unreliable exclusive attribution to the monitor slow path. `List.RemoveAll` and the video reader's lock-protected `Closed` getter appear together in about 9% of the selected samples. The current publisher calls that scan even on transitions with no output.

Test pruning closed readers when a reader attaches and when its stream publishes a record. `Dispose` still closes the buffer immediately, and `Publish` checks closure under the same buffer lock. Closed readers keep their unread evidence. A closed reference can remain registered until the next publication, attachment or session closure. No scan runs solely to discover closure on a transition without output. Compare paired headless, live game and WAV trials. The hardware clock, video counters and effective DAC levels use the existing contract.

Three interleaved trials per scenario improved headless median from 12,535,424 to 12,868,806 transitions/s (+2.7%), live game from 9,272,820 to 11,440,669 (+23.4%), and WAV from 8,535,287 to 10,002,232 (+17.2%). Headless trials measured 96 million transitions and the desktop trials measured 48 million. Each pair favored the change. The directed test leaves a disposed reader's data unread, advances with a second reader attached, and verifies that only the active reader receives later records. All standard tests and the 16 successful replay digests passed before full qualification.

The full Release suite passed 392 cases with zero skips. In the shorter three-trial matrix, medians were 12,185,021 headless, 10,262,045 in live gameplay, 9,409,336 with WAV, and 6,618,818 with active analysis. The gameplay run varied from 7.48 to 10.77 million transitions/s in that short matrix. The longer paired trials are the stronger comparison. A subsequent WAV capture measured 10.08 million transitions/s and 4.69 worker CPU seconds in 4.78 wall seconds. Exclusive monitor attribution remained unreliable. This package changes only the observation layer and uses the same hardware as the native D44 run.

## Shared data bus resolution experiment

`DataBus8.Resolve` accounted for 8.85% exclusive in the D44 bare-board profile. Test keeping its existing resolved pins while every driver contribution, retained byte and low-dominance rule stays equal. Mark pending resolution when one of those inputs changes and recompute on the ordinary `Resolve` call. This preserves earlier settled pins until their explicit resolution boundary and leaves closing SRAM writes and U2 sampling in the original order. The candidate adds one flag and a cached resolved rule per bus, and the paired trials must account for the cost of checking contributions on each drive.

Three interleaved Release trials per scenario used 96 million measured board and headless transitions and approximately 48 million game transitions. Every pair favored the candidate.

| Scenario | Reader cleanup transitions/s | Shared bus transitions/s | Change |
| --- | ---: | ---: | ---: |
| Bare motherboard | 14,665,489 | 17,016,305 | +16.0% |
| Headless machine | 12,598,666 | 14,099,858 | +11.9% |
| Live game window | 11,449,943 | 11,942,527 | +4.3% |

The board still invokes each settle operation at the original boundary. A directed test changes low dominance with the drivers held and verifies the known and conflict masks. Existing tests exercise the old resolved sample before settling a changed driver, per-bit retention, undefined sources, and closing SRAM writes. The full Release suite passed all 392 cases, all 16 successful replay digests match the published reference, and the native AccuracyCoin transcript and entire 146/147 result page have the same SHA-256 as the published run.

## CPU pin publication experiment

After bus resolution reuse, the bare-board CPU profile attributes 6.09% exclusively to RP2A03G pin publication, 2.47% to shared data resolution, and 16.32% to PPU memory settling. The PPU path handles both raster and CPU-port strobes, including held ALE and asynchronous write closure. This experiment instead targets the CPU's three existing output strobes.

The newly created wires already carry the cold-reset CPU pin levels. The RP2A03G can next change its address, R/W, bus owner, and controller outputs at phase 0, raise M2 at phase 9, and begin driving write data at phase 12. Sampling NMI at phase 17 only updates the interrupt input latch. The board retains its explicit re-drive when the shared reset changes, after the natural strobe has settled. Test a chip-owned guard around ordinary pin publication while retaining both motherboard settle passes and all master-clock sampling. The WRAM test will check the data drive through the whole write cycle, including held output phases.

Three interleaved trials used the same workloads and transition counts as the bus comparison. Each board and headless trial improved. The desktop median increased, with one of three pairs slower. The simulated CPU always uses the same address, ownership and data strobe schedule regardless of attached observations.

| Scenario | Shared bus transitions/s | CPU strobes transitions/s | Change |
| --- | ---: | ---: | ---: |
| Bare motherboard | 17,027,991 | 18,168,718 | +6.7% |
| Headless machine | 13,790,698 | 14,670,180 | +6.4% |
| Live game window | 12,362,594 | 12,742,664 | +3.1% |

All 392 Release cases passed, and all 16 successful replay digests match the published reference. The native result page and transition transcript again match the published 146/147 run exactly.

## Fault handler placement experiment

`AdvanceOneEdge` accounted for 31.02% of exclusive headless samples after bus reuse. Tier 1 disassembly after the CPU pin change shows one inlined empty-input-queue check, board advancement, scalar clock capture and settled publication. The normal path also saves five registers and reserves 112 stack bytes while the cold catch block constructs and publishes the fault. Test extracting fault reporting to its own named method while keeping the exact catch boundary, earlier settled state and stream close order. Compare disassembly and paired headless timings. Keep the change only if the code stays straightforward and the gain is repeatable.

The extraction reduced the frame to three saved registers and 48 stack bytes. The 367 standard tests and all 16 replay digests passed. Four interleaved 96 million-transition trials found a headless median of 14,755,647 transitions/s for the original and 14,634,627 for the extraction. The ranges overlapped and two of four pairs favored each build. Reverted the candidate. The size of the generated frame alone did not predict throughput.

## DAC publication after CPU cycle closure

Revisit the [earlier DAC experiment](DemandBasedObservation.md#dac-publication-experiment) now that checkpoints and idle reader scans are gone. The RP2A03G changes channel levels through register writes, APU clocks and reset at CPU cycle closure. DMC fetch delivery also occurs there. Seed the first sample at session start as before, and inspect DAC changes on each completed CPU boundary after video publication. Traces still read the authoritative hardware when requested. Reader attachment and recording closure still use the exact settled edge even at sub-cycle boundaries. Compare observer-free headless, live game and WAV runs.

Four interleaved trials at 96 million transitions each improved the headless median from 14,864,550 to 15,317,207 transitions/s (+3.0%). Each headless pair improved. At roughly 48 million transitions, the game median was 12,602,320 before and 12,703,323 after. The WAV median was 10,793,720 before and 10,579,285 after. Two longer 96 million-transition WAV pairs split, with one improving 7.7% and one slowing 2.7%. The desktop results do not establish an effect.

The directed test checks the settled DAC transition on a CPU boundary and attachment and closure at distinct sub-cycle edges. All 392 Release cases passed. All 16 replay digests still match, including the exact WAV bytes in all four alignments. This alters the audio publisher and uses the same hardware as the CPU strobe qualification.

## PPU memory pin publication experiment

The bare-board profile after the CPU pin change assigns 5.32% exclusive to driving the PPU memory port and 16.21% to settling the connected memory circuit. Try holding the PPU's output pins between its raster dot and the CPU cycle closing edge. The RP2C02G computes its memory phase, address and strobes at the raster dot. Closing a selected CPU-port read can also restart the rendering PPUDATA strobe. Motherboard U3 deasserts the select at CPU phase 0, which may be between dots. The existing reset handling still drives idle outputs at the same place.

The motherboard must still resolve the shared AD bus, evaluate SRAM strobes and let the transparent U2 latch sample on each master transition. Exercise a valid held address and then inject an undefined drive on a following sub-dot edge, with neither device clocking, to verify both the held pins and the original fault boundary in all four alignments.

Using the same three-trial method, all board and game pairs improved. Two headless pairs improved. The host reported a wider throughput range in this run than in the prior CPU strobe comparison.

| Scenario | DAC boundary transitions/s | PPU strobes transitions/s | Change |
| --- | ---: | ---: | ---: |
| Bare motherboard | 16,216,446 | 17,202,250 | +6.1% |
| Headless machine | 13,994,287 | 14,850,103 | +6.1% |
| Live game window | 11,642,530 | 12,707,592 | +9.1% |

The full Release run passed all 392 cases. The 16 replay digests and the complete native AccuracyCoin 146/147 transcript and result page again matched the published baseline.

## Audio and video reader publication experiment

In the 72 million-transition WAV profile, the worker used 5.92 CPU seconds in 5.97 wall seconds. The monitor slow-path attribution remains unreliable. About 4.95% of selected stacks include the scan checking each video reader's locked `Closed` property, followed by a second lock acquisition to publish the record. Use the reader's existing locked publication to check closure once and let the publisher remove rejected readers while preserving registration order. Disposed readers keep their unread records and their existing end metadata. Trace publication continues to hold one lock across all records for a settled edge. Compare live game and WAV throughput, with observer-free headless as a control.

Three interleaved 72 million-transition desktop trials moved the game median from 13,363,771 to 13,069,035 transitions/s and WAV from 10,701,054 to 11,128,038. Each had one pair opposite to the direction of its median. The 96 million-transition headless control changed from 16,224,186 to 16,332,084. Standard and replay tests passed. Reverted the change because the intended desktop improvement was inconsistent.

## Single-record trace publication experiment

The active two-lane analyzer profile achieved 6.96 million transitions/s with 5.08 worker CPU seconds in 5.19 wall seconds. Trace publishing appears on 18.14% of selected stacks. Managed monitor attribution is still unreliable. If only one trace record changed, try the existing scalar publication instead of preparing a span for the batch overload. Both overloads already hold the same lock and enforce the same overflow policy. Keep simultaneous multi-lane changes in one locked batch and compare the active analyzer and headless control in interleaved trials.

Three interleaved analyzer pairs at approximately 48 million transitions each all favored the existing batch publication. Its median was 8,413,783 transitions/s versus 7,979,969 for the candidate (−5.2%). The headless control changed from 16,327,084 to 16,442,082 and had a low outlier. Standard and replay tests passed. Reverted single-record publication.

## Combined Release results

The final executable source is `d5a4f2b`. The same host, authored NROM, Release JIT configuration and 2.2 million-transition warmup from the original report were used. Each row represents three fresh processes targeting 24 million measured transitions. Desktop and runner rates use the actual measured transition count, including polling overshoot.

| Scenario | Median transitions/s | Observed range | Managed B/transition |
| --- | ---: | ---: | ---: |
| Bare motherboard | 19,296,271 | 18,715,470–19,672,238 | <0.01 |
| Headless machine | 16,873,157 | 16,766,890–16,986,829 | 0.02 |
| Headless video | 15,875,607 | 15,518,727–16,040,027 | 4.67 |
| Headless audio and video | 15,844,778 | 15,503,454–16,034,745 | 4.70 |
| Headless runner | 14,946,834 | 14,874,690–16,476,807 | <0.01 |
| Game window | 11,639,090 | 11,484,737–12,218,037 | 5.18 |
| Game window with WAV | 8,572,987 | 7,597,784–10,898,473 | 5.34 |
| Game window and workbench | 8,879,404 | 8,815,772–9,110,909 | 7.05 |
| Active analyzer | 8,131,227 | 7,920,283–8,328,429 | 7.72 |

Observer-free headless execution retained zero collections and achieved 87% of the board-only rate. The longer controls on the same executable reached 13.36 million transitions/s in the game window and 10.70 million with WAV over approximately 72 million transitions. The 48 million-transition analyzer control reached 8.41 million/s. These controls show the variation across measurement windows. The active analyzer deliberately captures a clock lane that changes every master transition and reports its bounded capture and presentation drops.

The separate 120 million-transition headless profile measured 7.23 worker CPU seconds in 7.29 wall seconds. The board was 66.23% inclusive, `AdvanceOneEdge` was 31.40% exclusive including inlined work, and PPU memory settling was 11.32% exclusive. Per-edge catalog acquisition was absent. The direct timing gap between the board and headless medians is about 7.5 ns per transition. Registered readers and instrument data add their own measured overhead. [Original environment and methodology](README.md#host-and-workload)

The 144 million-transition bare-board profile sustained 18.72 million transitions/s, with 7.64 worker CPU seconds in 7.69 wall seconds. PPU memory settling was the largest named subroutine at 18.28% exclusive. This path still services transparent address sampling and SRAM write closure at sub-dot boundaries. The headless wrapper still admits queued inputs and records the last completed clock and raster. The final profiles and the reverted trials do not identify a further isolated change with a demonstrated gain. Future comparisons should use `d5a4f2b` for the optimized local source and retain `54fcb02` for published behavioral replay.

```powershell
$build = 'artifacts/post-d44/reproduction'
dotnet build docs/Performance/Desktop/Desktop.csproj -c Release --artifacts-path $build
& docs/Performance/Run-Benchmarks.ps1 -Repeats 3 -Edges 24000000 `
    -Scenarios @('board','machine','video','av','runner','game','wav','workbench','analyzer') `
    -BuildPath $build -Output artifacts/post-d44/reproduction-matrix.csv
python docs/Performance/Summarize-Benchmarks.py artifacts/post-d44/reproduction-matrix.csv
& docs/Performance/Run-ManagedTrace.ps1 -Scenario machine -Edges 120000000 `
    -BuildPath $build -OutputDirectory artifacts/post-d44/reproduction-profile
& docs/Performance/Run-ManagedTrace.ps1 -Scenario board -Edges 144000000 `
    -BuildPath $build -OutputDirectory artifacts/post-d44/reproduction-profile
```
