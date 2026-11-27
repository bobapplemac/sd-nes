# UI-001 — Frontend contracts and instrument plan
Revision 0.3 | Scope baseline, UI details proposed

All frontends consume a shared library instance; none simulates hardware independently. The library owns clock/execution and supports control requests from multiple views. A UI may be closed or attached without changing simulation state except explicit user input. Initial scope is in-process; remote transport and physical front panels are future possibilities. Select toolkit later, preferably cross-platform if practical.

| ID | Module | Capabilities / acceptance |
|---|---|---|
| UI-002 | Game | Consume timestamped digital pixel indices/raster and emphasis information; palette conversion external; assemble display; receive channel levels and provide audio playback; timestamp controller input. Slow execution is acceptable. |
| UI-003 | Front panel | LEDs for bus bits, clock/control and registers; hex values; start/stop, speed, step and reset. At slow speed show actual state; any brightness/activity visualization is clearly separate. |
| UI-004 | Digital logic analyzer | Select any exposed signal or packed bit; record transitions by simulated timestamp; inspect waveforms and bus values; define trigger/export features and bounded capture policy. Not an analog oscilloscope. |
| UI-005 | Hardware explorer | Logical motherboard and chip view, pin names and values, internal modeled registers and latches; clearly distinguish abstracted circuitry. |
| UI-006 | Memory inspector | Non-invasive physical memory access; distinguish logical addresses and bus transactions; inspection must not trigger read side effects. |
| UI-007 | CLI | Headless scripted power/reset/step/input, inspect and capture; repeatable experiments and test harness. |
| UI-008 | Workbench | Host reusable instrument views together; coordinate one simulation state and control surface. No requirement to build all views as separate executables. |

## Shared API questions before coding
Specify command completion, paused and running snapshots, observation callbacks/buffers, trace subscription, timestamped inputs, disposal, error isolation, reset and power state, video raster boundaries and audio output encoding. Optional experiments such as forcing pins or memory edits are explicit mutation operations; do not mix with inspection. Save-state/replay functionality beyond deterministic tests is proposed, not a settled v1 requirement. Define exact frontend deliverables and acceptance tests in planning.

## Future physical instrumentation
A physical retro front panel or repurposed vintage operator console could attach through a future transport adapter. This is an optional stretch goal after the reference system and virtual instruments exist. Do not design electronics, remote protocols or physical enclosures during initial planning merely to accommodate it.
