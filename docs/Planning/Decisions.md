# PLN-004 — Decision register
Revision 0.3 | Status at seed drafting

| ID | Status | Decision or question |
|---|---|---|
| D01 | Settled | Human-readable C# source is a primary deliverable, at least as important as the executable. The canonical reference must teach the modeled hardware through conventional code. Source review is required alongside functional validation under PRJ-R010. |
| D02 | Settled | Major physical chips, logical motherboard, no transistor/analog simulation |
| D03 | Settled | Reproduce relevant behavior at modeled pins and required digital clock edges within the declared boundary. Architectural state is required and documented internal fidelity is preferred. |
| D04 | Settled | Every master edge in initial reference; derived clocks modeled; no event-driven chip execution |
| D05 | Settled | Single-threaded deterministic hardware execution; library owns controls |
| D06 | Settled | Independent simultaneously attachable frontends, digital palette/audio boundaries |
| D07 | Settled | Performance not a development concern; future separate forks may make documented trade-offs |
| D08 | Settled | Use existing hardware documentation by reference; complete specification before development |
| D09 | Settled | Owner approved NES-CPU-07 / RP2A03G / RP2C02G-0 as the canonical North American NTSC NES-001 configuration on 2026-11-27. P05/P06 cover clock, reset and motherboard wiring. |
| D10 | Settled | Owner approved explicit Boolean master edges, chip-owned division and sampling, staged output visibility where required, and direct hardware-specific evaluation in [P08](../Architecture/ExecutionBaseline.md). The previously approved shared reset, deterministic phase and RAM conventions, documented M2 timing, CPU reset bus activity and PPU warmup remain in force. The one-CPU-period reset hold is provisional pending component contracts. [P05 clock baseline](../Architecture/ClockEvidence.md#deterministic-startup-and-restart) · [P06 reset baseline](../Hardware/MotherboardEvidence.md#digital-reset-and-power-on) |
| D11 | Settled | Owner approved construction-time shared connections, explicit bus resolution with per-driver state, stateless U3 decode, SRAM-owned write windows and read drive, and diagnostics outside the motherboard. Closing SRAM writes consume the prior settled data before the bus resolves new contributions. Method names in the illustrations may evolve within this architecture. [P07 signal resolution](../Architecture/SignalResolution.md) · [P08 execution](../Architecture/ExecutionBaseline.md) |
| D12 | Initial baseline | Keep authoritative digital state with the CPU, PPU and APU functional units described in P09–P13. Preserve modeled pin and timing effects. The owner reviewed the [illustrative source structure](SourceDesignReview.md). Deterministic sub-edge modeling conventions and earlier RP2A03G behavior are documented for validation. Material departures still require owner review. |
| D13 | Initial baseline | Use one serialized execution controller, boundary-admitted inputs and immutable pull-based observations. [Machine contract](../Architecture/MachineApi.md) |
| D14 | Deferred | Save states, reverse stepping, signal forcing and remote transport are outside the initial delivery. |
| D15 | Partially settled | Record foundation tooling below. Graphical toolkit and packaging wait for the consuming packages. |
| D16 | Initial baseline | Required repository-authored hardware cases plus optional pinned external fixtures with provenance and applicability verified at use. [Validation plan](../Validation/ValidationStrategy.md#standard-suite-and-external-oracles) |
| D17 | Settled | Initial NROM-128 and NROM-256, both fixed mirroring configurations. Donkey Kong (World) (Rev 1) and Super Mario Bros. (World) are initial integration demonstrations. Nintendo's Tetris (USA) demonstrates the later MMC1 expansion. |
| D18 | Proposed | Plain Markdown and structured CSV, no requirements framework |
| D19 | Settled | Project SD-NES; repository sd-nes; namespace SDNES; core assembly SDNES.Core.dll |
| D20 | Settled | Omit 10NES authentication and expansion port; preserve normal reset behavior |
| D21 | Superseded | P03's hardware recommendation is approved under D09. See the [P03 comparison and evidence](../Research/P03EvidenceAudit.md). |
| D22 | Settled | No runtime AI dependency; source is executable hardware documentation |
| D23 | Settled | Original physical measurements are outside initial development. Consider them later only for a concrete, significant issue remaining after existing documentation, models and suites have been evaluated. |

| D24 | Settled | C# on .NET 10; portable core targets `net10.0` |
| D25 | Settled | MIT license for original SD-NES contributions; third-party materials retain their own licenses |
| D26 | Settled | Root README, AGENTS, LICENSE and .gitignore; specifications under `docs/` |
| D27 | Settled | Headered iNES and NES 2.0 plus explicit raw PRG/CHR construction, with separated parsing and physical cartridge behavior. Use header-independent fixture identities. See [cartridge scope](../Hardware/CartridgeScope.md). |
| D28 | Settled | The reference is an idealized digital NES. Use applicable reference implementations and documented deterministic defaults where digital evidence is incomplete. Only material gaps in an actionable contract block planning or implementation. Review defaults if meaningful discrepancies emerge. |
| D29 | Temporary authorization | The owner delegated provisional G0 authority during the unattended session. Apply the full gate criteria and preserve owner VAL-012 acceptance. [Authorization and review queue](OwnerReview.md) |
| D30 | Proposed | Select Avalonia Desktop for I19/I20 to preserve cross-platform workbench options. Pin a supported version and qualify its Windows build, native dependencies and attribution when graphical development begins. The portable video and audio adapters are implemented independently of that decision. [Toolkit review](../Frontends/FrontendPlan.md#graphical-toolkit-owner-decision) |
| D31 | Proposed | Extend D11's DMC/controller overlap rule to the observed OAM DMA case with selected WRAM and a held CPU read in $4000–$401F. Preserve physical controller clocks and the conflict mask. Use qualified low dominance on D0–D4 for that WRAM/controller overlap, and sample D5 from driving WRAM when the overlap selects $4015. Keep ordinary $4015 and unrelated contention under the approved rules. Owner review is required because this changes P10's approved source qualification and status composition. [Fixture evidence and limits](../Validation/ValidationStrategy.md#accuracycoin-timing-qualification) |
| D32 | Proposed | For a completed cartridge-ROM DMA read with a concurrently selected controller port, refresh CPU-facing retained D0–D4 from the controller contribution. Preserve the existing DMC sample and visible conflict mask as an explicit digital baseline. AccuracyCoin establishes the resumed CPU result for this overlap, and the DMC result remains independently unresolved. Keep the existing D11 behavior pending owner approval. [Directed measurements and alternatives](../Validation/ValidationStrategy.md#accuracycoin-timing-qualification) |
| D33 | Proposed | In a selected $2002 read, latch vblank and perform the read side effects on select assertion. Keep D6 and D5 live until CPU sampling. Publish a detected sprite overflow on CPU-facing D5 at the next PPU dot. Preserve the evaluator comparison, pre-render clear, shared reset and existing CPU sampling order. The two changes together passed both AccuracyCoin flag timing subtests at all four startup offsets. The live-status change also preserved the passing suppression, DMA and ordinary sprite cases. Owner approval is required for these P12 changes. [Directed and independent qualification](../Validation/ValidationStrategy.md#ppu-rendering-qualification) |
| D34 | Open | The directed sprite case supports separate X countdown and pattern shift enables, with the X countdown start derived from dot 339. Review that change independently of the PPUMASK write delay. Qualify stale secondary OAM during pre-render, the odd-frame skip, and skipped background reloads. For the $2007 collision evaluate a close-driven refill and a single U2 capture of settled AD during the overlapping strobe, retaining one shared memory port. Qualify the timing before changing P12. [Fixture evidence](../Validation/ValidationStrategy.md#ppu-rendering-qualification) |
| D35 | Proposed | Let the PPU latch PPUCTRL once the selected write byte is fully driven and known, and let the RP2A03G capture the settled `/NMI` pin at phase 17. Keep CPU instruction polling, `/IRQ` sample timing and external transfer completion at their current boundaries. Isolated builds passed both vblank-edge cases at all four startup offsets and ordinary NMI control and timing and `$2002` suppression at offset 0. Owner approval is required because this changes the approved P09/P10/P12 timing contracts. [NMI boundary evidence and implementation checks](../Validation/ValidationStrategy.md#nmi-at-vblank-boundaries) |
| D36 | Proposed | At the visible-line dot-257 horizontal copy, use the previous settled CPU D0 for `v` bit 10 when an already selected PPUCTRL write has known D0 and no active bus drive. Leave `t` and the full-byte write timing under P12. The isolated model reproduced the two-phase, mirror-dependent single-line effect with the original timing and with D35. The mapping to physical RP2C02G-0 phases is unverified. Owner approval is required for this P12 digital timing convention. [Hardware reports and isolated mirror probe](../Validation/ValidationStrategy.md#dot-257-open-bus-race) |

## Decision request template
ID, date, status, affected requirements and documents, evidence, alternatives, recommendation, impact, owner decision, follow-up work. Do not mark proposed/open decisions settled without approval. Known unknowns are not failures of the planning process; undisclosed unknowns are.

## D15 decision points

| Choice | Decision point |
|---|---|
| UI toolkit | P16 records frontend requirements and any toolkit constraints on the shared API. Seek owner selection before the first graphical implementation package, or before G0 if the toolkit affects an approved interface. |
| Test framework | I01 uses MSTest 4.1.0 with VSTest integration via Microsoft.NET.Test.Sdk 18.0.1, selected as ordinary tooling available on the development host. |
| SDK patch pinning | I01 selects .NET SDK 10.0.401 and allows later patches within that feature band. |
| Distribution | P16 records frontend platform constraints. Seek owner approval when a distribution choice first affects a contract or work package, and before release packaging. |
