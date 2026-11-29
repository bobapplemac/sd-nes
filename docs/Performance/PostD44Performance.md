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
