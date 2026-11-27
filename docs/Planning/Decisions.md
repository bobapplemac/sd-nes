# PLN-004 — Decision register
Revision 0.3 | Status at seed drafting

| ID | Status | Decision or question |
|---|---|---|
| D01 | Settled | C# canonical reference, simple conventional code as executable documentation |
| D02 | Settled | Major physical chips, logical motherboard, no transistor/analog simulation |
| D03 | Settled | Pin and edge accuracy required; architectural state required, documented internal fidelity preferred |
| D04 | Settled | Every master edge in initial reference; derived clocks modeled; no event-driven chip execution |
| D05 | Settled | Single-threaded deterministic hardware execution; library owns controls |
| D06 | Settled | Independent simultaneously attachable frontends, digital palette/audio boundaries |
| D07 | Settled | Performance not a development concern; future separate forks may make documented trade-offs |
| D08 | Settled | Use existing hardware documentation by reference; complete specification before development |
| D09 | Open | Exact board/CPU/PPU revisions and game/cartridge editions; P02/P04 |
| D10 | Open | Verified divider phase, M2, latch/sampling and reset/interrupt timing; P05/P08 |
| D11 | Open | Signal settling, open bus, contention, unknown handling; P07/P08 |
| D12 | Open | Exact microarchitectural granularity and permissible abstractions by chip; P09–P13 |
| D13 | Open | Thread/control arbitration, input scheduling and snapshot/trace semantics; P14/P15 |
| D14 | Open | Save states, reverse stepping, signal injection and remote transport v1 scope; P15/P16 |
| D15 | Open | UI toolkit, test framework, SDK patch pinning and distribution; owner review |
| D16 | Open | Independent hardware test availability and evidence gaps; P03/P17 |
| D17 | Settled | North American NTSC NES-001 front-loader; NROM then selected Tetris configuration (exact editions open) |
| D18 | Proposed | Plain Markdown and structured CSV, no requirements framework |
| D19 | Settled | Project SD-NES; repository sd-nes; namespace SDNES; core assembly SDNES.Core.dll |
| D20 | Settled | Omit 10NES authentication and expansion port; preserve normal reset behavior |
| D21 | Proposed | NES-CPU-06 / RP2A03G / RP2C02G-0 candidate; verify actual production combination and evidence before approval |
| D22 | Settled | No runtime AI dependency; source is executable hardware documentation |
| D23 | Settled | Physical instrumentation is a future stretch goal, not an initial dependency |

| D24 | Settled | C# on .NET 10; portable core targets `net10.0` |
| D25 | Settled | MIT license for original SD-NES contributions; third-party materials retain their own licenses |
| D26 | Settled | Root README, AGENTS, LICENSE and .gitignore; specifications under `docs/` |

## Decision request template
ID, date, status, affected requirements and documents, evidence, alternatives, recommendation, impact, owner decision, follow-up work. Do not mark proposed/open decisions settled without approval. Known unknowns are not failures of the planning process; undisclosed unknowns are.
