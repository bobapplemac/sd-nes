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
