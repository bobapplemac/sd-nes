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
| VAL-UI-002 | Attach front panel and explorer to a paused machine. Verify exact pin level, hex register and driven/unknown bus indications before and after one manual edge. Verify verified lifecycle controls and rejection of manual stepping while running. |
| VAL-UI-003 | Trigger a capture on an exposed rising edge. Export records as UTF-8 CSV with session and edge, signal ID, width, value and applicable masks. Display dropped records or overrun explicitly. Inspection of physical OAM and WRAM leaves counters and latches unchanged. |
| VAL-UI-004 | Run identical CLI input scripts twice with exact edge targets and compare trace data after excluding session identity. Attach multiple workbench views, close one during execution and compare the remaining view and hardware sequence with a run without that view. |

PRJ-R008/009 and API-R006–009 govern the initial views and their tests. Toolkit and platform packaging remain at the applicable UI package because they need no core API changes. The first UI package evaluates the platform requirements and selects a supported toolkit before graphical implementation.

## Headless CLI

Run `dotnet run --project src/SDNES.Cli -- path/to/script.txt`. Each nonblank line is a command. Lines beginning with `#` are comments. Paths follow `load` or `export` through the end of the line. A relative path is relative to the script. With `-` in place of a script path, commands come from standard input and paths are relative to the working directory.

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
