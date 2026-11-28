# UI-001 — Frontend contracts and instrument plan
Revision 0.3 follow-up | Initial frontend contracts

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

## Shared API and acceptance

Use the [ARC-005–007 contract](../Architecture/MachineApi.md). Initial views operate in-process. Use one executable graphical workbench with attachable views and an independent CLI. Presentation code owns palette mapping, scaling, audio mixing and resampling. It may hold the last displayed frame on pause. The CLI consumes the same observable data. Individual view lifetime affects only resources owned by that view. Accept explicit input and controls only through the shared controller. A view unable to keep up reports dropped data and recovers at a fresh snapshot or complete frame.

| Case | Expected result |
|---|---|
| VAL-UI-001 | Render a known 256×240 digital pixel fixture and timestamp sequence using a documented 64-entry palette mapping and emphasis transform. Compare selected raster coordinates and frame boundaries. Map a pad press/release to admitted input events. Compare the audio adapter's output against a fixed channel-level fixture. |
| VAL-UI-002 | Attach front panel and explorer to a paused machine. Verify exact pin level, hex register and driven/unknown bus indications before and after one manual edge. Verify lifecycle controls, shared pacing changes and rejection of manual stepping while running. |
| VAL-UI-003 | Trigger a capture on an exposed rising edge. Export records as UTF-8 CSV with session and edge, signal ID, width, value and applicable masks. Display dropped records or overrun explicitly. Inspection of physical OAM and WRAM leaves counters and latches unchanged. |
| VAL-UI-004 | Run identical CLI input scripts twice with exact edge targets and compare trace data after excluding session identity. Attach multiple workbench views, close one during execution and compare the remaining view and hardware sequence with a run without that view. |

PRJ-R008/009 and API-R006–009 govern the initial views and their tests. Toolkit and platform packaging remain at the applicable UI package because they need no core API changes. The first UI package evaluates the platform requirements and selects a supported toolkit before graphical implementation.

## Graphical toolkit owner decision

D15 reserves owner selection before graphical implementation. I19 recommends **Avalonia Desktop** for the game view and in-process workbench. It gives C# and XAML control composition with documented desktop support on Windows, macOS and Linux. Develop and qualify on Windows first, then verify other platforms before making platform-specific support claims. Avalonia's native display dependencies and the device PCM backend need build, runtime and license checks before distribution. No package is pinned until the owner selects the toolkit. [Avalonia platform support](https://docs.avaloniaui.net/docs/supported-platforms) · [Avalonia license](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md)

WPF is the practical Windows-specific option if the owner prefers an SDK-included desktop UI and a narrower graphical target. The installed .NET 10 environment has its targeting pack. Either option uses the existing portable machine and observation API. [WPF platform and controls](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/overview)

### Portable presentation

I19's independent presentation library assembles complete 256×240 frames from ordered video records. It drops an incomplete frame after a missing pixel or stream overrun and resumes at a new frame marker. The project-authored display mapping uses four brightness levels and twelve hues, with per-channel attenuation for the three NTSC emphasis bits. This is a display approximation with no composite-voltage, display-calibration or analog PPU claim. The six-bit codes in the core and traces remain unchanged. [NES NTSC reference](https://www.nesdev.org/wiki/NTSC_video)

The audio adapter applies the published nonlinear pulse and triangle/noise/DMC mix and samples held levels on a rational NTSC timestamp grid. The adapter emits normalized unipolar mono samples. A device backend will own gain, DC blocking if used, buffering, underruns and device recovery. Tests check one full timestamped raster and that audio samples are identical across batch boundaries. [APU mixer derivation](https://www.nesdev.org/wiki/APU_Mixer)

Video batch consumption discards a partial frame when the cumulative drop count changes and resumes at the next surviving frame marker. The portable audio playback adapter samples the settled edge before draining its own reader. With an overrun, it starts a new sample grid at the first surviving complete DAC state and reports a discontinuity so the device can clear queued PCM. A closed audio reader yields no further playback samples. A new machine session opens a new playback reader. [Video batch recovery](../../src/SDNES.Presentation/VideoFrameAssembler.cs) · [Audio playback](../../src/SDNES.Presentation/NtscAudioPlayback.cs) · [Recovery tests](../../tests/SDNES.Core.Tests/Frontend/PresentationTests.cs)

Live playback also bounds the number of due PCM samples in a drain. A steady DAC can accumulate a backlog after a long step even when the observation reader drops no events. If the configurable limit is exceeded, playback reports the skipped sample count separately from dropped DAC records and starts a fresh sample grid at the settled edge using the latest complete DAC levels. The default limit is 12,000 samples, or 250 ms at 48 kHz. The device clears queued PCM on this discontinuity as well. The core DAC stream and the standalone resampler remain available for callers that need the full emulated interval. [Backlog recovery test](../../tests/SDNES.Core.Tests/Frontend/PresentationTests.cs)

The portable game input adapter keeps the held-button mask for one port. A press or release forwards the complete mask, and the machine admits it at the next edge with its shared admission order. An adapter created during a session stays bound to it across warm reset. An adapter created while off binds on its first accepted input. At cold power-on, create fresh adapters for the new session. The machine checks the expected session at admission so a late press or release from an older view cannot alter the new pads. The game view sends an explicit release-all when its input source loses focus during an active session. Host key bindings, event dispatch and view lifetime belong to the toolkit. [Input adapter](../../src/SDNES.Presentation/GameControllerInput.cs) · [Serial read and restart tests](../../tests/SDNES.Core.Tests/Frontend/GameControllerInputTests.cs)

The logic analyzer projects a trace onto a whole signal or one packed bus bit. Waveform segments use inclusive settled edges and preserve the value, driven, known and conflict masks. A `LogicAnalyzerCapture` owns one view's trace and gives each selected lane the same settled edge and batch. Whole-bus and bit lanes share captured records. The trace publishes each edge together, so a drain may provide a newer settled edge than the machine snapshot. Constant levels extend across empty drains. The attachment sample before a trigger occupies a single edge. After an overrun, each lane leaves a gap until its first surviving sample. A closed drain adds no coverage beyond the last recorded edge. [Portable analyzer](../../src/SDNES.Presentation/LogicAnalyzerCapture.cs) · [Live lane projection](../../src/SDNES.Presentation/DigitalWaveformLane.cs)

The analyzer keeps recent segments per lane and recent raw records under separate capacity limits. It reports unread capture records lost to overflow, raw records retired from export history, and whether waveform history has been trimmed. Export writes the retained raw records from completed reads. It uses the same CSV format as the CLI, and `dropped_total` includes capture loss and records retired from the analyzer export. The view can display those counts separately, including when no rows are available. Closing a view closes its own capture and leaves its final history readable. [CSV writer](../../src/SDNES.Presentation/TraceCsv.cs) · [Analyzer tests](../../tests/SDNES.Core.Tests/Frontend/LogicAnalyzerCaptureTests.cs)

A trigger may use a signal outside the displayed lanes. It samples the selected lanes at the first qualifying edge and exports those selected signals. The directed test shows a masked equality on M2 waiting for a known low level at reset release, then recording the selected CPU data bus. A cold restart closes the old analyzer, whose displayed history and CSV retain the original session and final recorded edge. [Trigger and session tests](../../tests/SDNES.Core.Tests/Frontend/LogicAnalyzerCaptureTests.cs)

The hardware explorer groups the published signal descriptions and one settled machine snapshot by motherboard connection, chip and cartridge. It places CPU, DMA and APU observations under the same physical U6 designation, identifies the logical reset, decoder and controller buffer circuits, and associates each physical memory region with its component. Readings preserve the original signal IDs, directions, polarities and bus masks. With power off, the component and signal names remain available and their readings are absent. [Explorer projection](../../src/SDNES.Presentation/HardwareExplorerSnapshot.cs) · [Directed snapshot checks](../../tests/SDNES.Core.Tests/Frontend/HardwareExplorerTests.cs)

The front panel and explorer can project an observed signal into hexadecimal text and one indicator per bit, ordered from most to least significant. A hexadecimal digit is `?` when any bit it represents is unknown. An undriven, known bus bit still displays its retained value. Contention has a separate indicator, including on bits whose value resolves under a qualified rule. Internal registers have no pin drive indication, and active-low pins display their raw level alongside their polarity. An absent reading has no hexadecimal value. [Digital readout](../../src/SDNES.Presentation/DigitalReadout.cs)

Use `GetControlSnapshot()` for front-panel power, pause, cartridge and speed readouts. This lets independently attached views show the same configured pacing after any view changes it. Display the configured rate as a target in master edges per host second. The machine still validates commands at admission if a displayed control state has become stale. [Machine control API](../Architecture/MachineApi.md#public-operations)

The memory inspector takes one physical range from the machine API and organizes it into 16-byte rows at chip-local boundaries. The first and last rows contain only the requested bytes, and every row shares the page's session and settled edge. The page includes the physical capacity from the same read so the view can bound navigation for either PRG-ROM size. A CPU write at the WRAM mirror `$180F` appears in the physical view at chip offset `$00F`. The logical address and transfer remain visible in the separate bus trace. [Memory page](../../src/SDNES.Presentation/PhysicalMemoryPage.cs) · [Mirror, capacity and active-rendering tests](../../tests/SDNES.Core.Tests/Frontend/PhysicalMemoryPageTests.cs)

The portable workbench test for VAL-UI-004 closes one trace and one video reader during paced execution. Both remain drainable with their closed flag set. The surviving readers continue through the next scanline, and their records and the settled hardware state match a control machine stepped to the same edge. The workbench window lifetime check uses this same observation contract. [Reader-lifetime test](../../tests/SDNES.Core.Tests/Frontend/WorkbenchObservationTests.cs)

## Headless CLI

Run `dotnet run --project src/SDNES.Cli -- path/to/script.txt`. Each nonblank line is a command. Lines beginning with `#` are comments. Paths follow `load` or `export` through the end of the line. A relative path is relative to the script. With `-` in place of a script path, commands come from standard input and paths are relative to the working directory.

For an alignment experiment, put `--ppu-startup-offset 0|2|4|6` before the script path or `-`. For example, run `dotnet run --project src/SDNES.Cli -- --ppu-startup-offset 6 path/to/script.txt`. The value is the number of master transitions from reset release until the first PPU dot. The standard invocation uses 0. The option selects the existing machine configuration for every power-on in the script. CSV exports identify the selected offset. [Clock and reset contract](../Architecture/ClockEvidence.md#deterministic-startup-and-restart)

| Command | Operation |
|---|---|
| `load path`, `eject`, `power-on`, `power-off` | Use the shared cartridge and lifecycle API. |
| `step count`, `step cpu`, `step dot` | Advance by master edges or to the next selected boundary. Print the settled edge and clock/raster state. |
| `reset edge`, `buttons port mask edge` | Queue an input at an absolute edge or use `next`. Button bits 0–7 are A, B, Select, Start, Up, Down, Left, Right. |
| `signals`, `snapshot [signal IDs]` | Discover signal IDs or print a settled snapshot and masks. |
| `inspect region offset length` | Read physical chip storage. Regions include Wram, Ciram, PrgRom, ChrRom, PrimaryOam, SecondaryOam and Palette. |
| `capture capacity signal IDs` | Start a bounded trace. |
| `capture-on capacity kind trigger-signal mask value signal IDs` | Trigger on Rising, Falling or MaskedEquals. Use a one-bit mask and value zero for an edge trigger. |
| `export path` | Drain trace records into a new UTF-8 CSV file. Report cumulative dropped records. A preexisting file is preserved. |

Use decimal integers or the `0x` hex prefix. Scripts run through synchronous stepping, so playback speed does not enter a fixture's result. Trace CSV carries session, reference configuration, edge and bus masks. Compare replay files after excluding the session column. A script command error reports its line and stops execution. A hardware fault leaves the prior settled snapshot available to later diagnostic commands and gives the script a nonzero exit status.

## Future physical instrumentation
A physical retro front panel or repurposed vintage operator console could attach through a future transport adapter. This is an optional stretch goal after the reference system and virtual instruments exist. Do not design electronics, remote protocols or physical enclosures during initial planning merely to accommodate it.
