# VAL-001 — Validation baseline
Revision 0.3 | Strategy, not an executed test suite

Every mandatory requirement must have a verification method and an assigned work package before implementation. External digital behavior is required; internal structural claims must have evidence or be explicitly described as equivalent abstractions. Tests should be independently derived, not replicate implementation equations as their sole oracle. A reference implementation is not automatically correct.

| ID | Coverage | Acceptance approach |
|---|---|---|
| VAL-002 | Primitives and memory | Exhaustive small truth tables; width/masking, all drive combinations, read/write timing and boundary addresses |
| VAL-003 | Clock and scheduling | Expected phases and edge traces; simultaneous sampling; reset; repeated input replay; ordering independence where applicable |
| VAL-004 | CPU | All opcode values and addressing modes, normal and conditional paths, bus transactions, flags, interrupts, RMW, dummy accesses; exhaustive arithmetic combinations where tractable |
| VAL-005 | 2A03/DMA/APU | Clock sequencing, DMA arbitration and stalls, channel state/output, IRQ and cross-unit interactions |
| VAL-006 | PPU | Registers and side effects, fetch sequences, raster timing, scrolling, sprites, palette and NMI timing |
| VAL-007 | Cartridge and controller | Selected board decode/mirroring, partial drivers, serial input and mapper interactions |
| VAL-008 | Integration | CPU/PPU/APU interactions, reset, bus ownership, memory mapping, test programs and ROM suites |
| VAL-009 | Determinism/inspection | Same initial state and input events produce equivalent traces; observers never change behavior; run vs synchronous stepping |
| VAL-010 | Frontends | Pixel/audio event handling, pause/step and shared state, inspection and trace correctness, simultaneous consumers |
| VAL-011 | Reference release | Required coverage complete, unresolved gaps reviewed, selected games demonstrated without hacks; no speed requirement |
| VAL-012 | Source as a technical reference | Human review of organization, state, interconnections, behavior, naming quality and software complexity under PRJ-R010 |

## Test design
Use focused tests, edge-by-edge traces, established suites, published captures and reference comparisons. Record source and revision, hardware applicability, initial state, inputs, expected results and oracle resolution. Where the model specifies a deterministic abstraction, use explicit contract-derived expectations for that abstraction and established fixtures for resulting behavior. Distinguish verification at CPU-cycle, PPU-dot and master-edge resolution. New physical measurements are outside initial development. Use legally obtained local commercial game images.

## Standard suite and external oracles

The standard suite requires only the SDK, test packages and repository-authored fixtures. Directed component tests arrange pin levels and initial register/storage states through internal fixture access. Integration tests assemble small synthetic NROM images in memory and exercise the public loading, timing and observation contracts. Fixture setup may initialize internal state before stepping. Runtime paths and board connections remain the normal implementation. Every test uses a bounded edge or cycle budget so a stalled result fails explicitly. Capture expected versus observed state and the local trace on failure.

| Case family | Required standard oracle |
|---|---|
| VAL-CLOCK-001 | Begin at defined clock level. Over 48 transitions expect 24 rising and 24 falling, two CPU cycles, six PPU dots and the documented offsets 0/9/12/24. Compare paused edge, dot and cycle stepping at matching final edges. |
| VAL-BOARD-001 | Enumerate all U3 decode combinations in P06, include reset and undriven M2, and check boundary aliases. Hold U2 ALE high across two AD changes and check transparent output, then close and check retention. |
| VAL-SRAM and VAL-BUS | Use the directed values in this document. Independently enumerate driver truth cases, including release, agreement, conflict and retention. |
| VAL-CPU-001–007 | Use the operation and addressing tables, directed cases and independent ALU arithmetic. Standard tests provide a synthetic case for each opcode and conditional address path. A pinned external corpus expands cases and validates cycle/data traces. |
| VAL-SOC-001–007 and VAL-APU-001–009 | Use the explicit P10/P11 edge/event traces and hardware-derived register outcomes. Include a full OAM transfer, DMC under both parities and isolated/integrated IRQ sampling. |
| VAL-PPU-001–008 | Use P12 frame counts, directed register, signal, sprite and palette fixtures, and the referenced fetch schedule. Include all four alignments and preserve independent assertions for /NMI and CPU capture. |
| VAL-CART-001/002 and VAL-IO-001 | Use synthetic bytes, address sentinels and button patterns defined in P13. Include an end-to-end headless run with a generated reset vector that writes WRAM and emits a deterministic raster. |
| VAL-API-001–003 and VAL-UI-001–004 | Use replay, trace, inspection and frontend acceptance fixtures from ARC-005–007 and UI-001–008. The core runs without a frontend or AI dependency. |
| VAL-012 | Use documented owner source review of each major component. Record acceptance separately from test verdicts. |

External fixture runners remain opt-in. For a locally obtained file, record the pinned revision, SHA-256, applicable configuration, execution budget and outcome in the run record. The harness has no download behavior. Keep optional third-party ROMs outside distributed project artifacts unless permission is affirmatively established. A missing local fixture is reported as unavailable. Keep independent directed tests mandatory, and report the external evidence still missing from release claims.

The I15 [canonical board run](../../tests/SDNES.Core.Tests/Hardware/ReferenceBoardTests.cs) used repository-authored NROM-128 PRG/CHR bytes, vertical mirroring, a cold reset and a 2,200,000-master-transition budget. It observed a programmed palette entry in the pixel stream, nonzero pulse output, /NMI assertion and one NMI handler increment before testing warm reset retention. A separate master-edge trace passed all four specified startup alignments. The I15 run used synthetic fixtures. See the [later optional runs](#optional-fixture-run-results) for independent and commercial results.

| Optional source | Applicability and verdict |
|---|---|
| [SingleStepTests NES at 2f6980a](https://github.com/SingleStepTests/65x02/tree/2f6980a2d95757486c7bee24355c360e40e2a224/nes6502) | MIT data. Compare CPU-cycle trace tuples and final state, with status-bit normalization and the documented JAM convention. Use flat fixture memory. DMA and board behavior have separate oracles. |
| [Blargg test ROM mirror at ee8e6b4](https://github.com/christopherpow/nes-test-roms/tree/ee8e6b49277a47746bf2f3fb602f11b2b42b9e38) | Use source and per-program readmes for cold/warm CPU and APU reset, vblank/NMI, sprite and DMA. For a fixture with an SRAM result protocol, require the signature and explicit final pass byte from its source. Use reported display result for older suites. Qualification includes a dry inspection of the ROM's actual geometry. Keep files requiring PRG RAM or other unsupported cartridge hardware outside the canonical runner. |
| [AccuracyCoin](https://github.com/100thCoin/AccuracyCoin) | Spot-check the named IRQ, DMA and PPU subtests on supported cartridge geometry. Record exact revision and success variant before consuming results. Do not infer hardware applicability from a universal pass/fail label. |

External data cannot change hardware behavior at runtime. A mismatch first triggers an applicability check, source audit and comparison of the first divergent boundary.

## Trace format to specify
Master-edge index, signal names/widths, drive/unknown masks as needed, value, sampling convention, source/hardware revision and input events. Decide stable trace encoding and comparison policy before coding. Diagnostic traces record selected signals rather than requiring unconditional capture. No performance targets.

## SRAM and shared bus ordering

These are planned deterministic digital contract cases under VAL-002/003. Use the pin truth table for device expectations and a synthetic bus fixture for deliberate same-timestamp changes. Run the board sequence against the corresponding M2 and reset boundaries. [Approved ordering](../Architecture/ExecutionBaseline.md#what-the-same-edge-rules-protect) · [SRAM pin and data behavior](../Hardware/MotherboardEvidence.md#cpu-decode-and-memory)

| Case | Stimulus and expected result |
|---|---|
| VAL-SRAM-001 | Open a write at $0010 with $3C on the settled bus. Resolve $96 during the same open window and confirm storage still holds its original value. Close by /CE, /WE, and both in separate runs. At closure publish $0011 and change the source's pending contribution to $C7 or release it, as appropriate to the control path. Before resolution the SRAM must see the prior resolved $96 and its known mask. Expect one store of $96 at $0010 and an unchanged $0011. After resolution, settle the new contributions normally. Reevaluate with the same closed controls and check the write count or equivalent fixture observable for a second store. |
| VAL-SRAM-002 | Enable a read of a known byte and change the selected address. Each evaluation contributes the selected byte, which reaches the resolved bus within the same master timestamp. Disable /OE or /CE and verify release. Check that no additional master transition or chip divider advance occurs. |
| VAL-SRAM-003 | Close a write with a required bit unknown after resolving a conflicting or unavailable old source. Make the newly pending contribution fully defined. The previous known mask governs closure. Expect the prescribed undefined-write diagnostic and unchanged SRAM. |
| VAL-SRAM-004 | Assert warm reset at a natural M2 write close, then repeat at a point where reset would force a still-open write idle. The first case commits once. The second discards the unfinished write without a store. Both retain other RAM contents. |
| VAL-BUS-001 | Seed CPU retention with $E5. Resolve a $50 driver with mask $F0 and a low driver on D6 only. Close a qualified external access. D7, D5 and D4 refresh, D6 retains through unresolved contention, and D3–D0 retain because they were undriven. Release both drivers and expect $55. Repeat the drive and release without an external completion and expect the original $E5. Check the known and conflict masks before release independently of the retained result. |

## Release rules
G0 approves sufficiently complete specifications and concrete validation plans. Implementation test execution and results are evaluated at the corresponding implementation gates. Full reference implementation conformance requires verification of every applicable mandatory requirement. A known violation of a mandatory requirement precludes a claim of full conformance.

The owner may approve an experimental or incomplete release. Document affected requirements, known mismatches, unverified behavior, and the resulting limits of the release claim. Preserve tests as the basis for later derivatives. A failed comparison triggers investigation of both reference and implementation.

The [local CLI publish](../../README.md#local-cli-publish) was verified on Windows using SDK 10.0.401. The output contained the CLI and portable core assemblies, their symbols, CLI runtime metadata and the MIT license. The dependency manifest listed only the two SD-NES assemblies and the runtime metadata selected `Microsoft.NETCore.App` 10.0. A smoke test ran from outside the checkout with an independently located synthetic NROM-128 script. Both runs stored `$42` at physical WRAM $0002 by edge 600 and exported 73 matching trace records with zero drops after excluding each session identifier. The publish tree contained no ROM, test, or fixture files. This verifies the headless path on the tested host. Graphical packaging, distribution approval, and full conformance remain open.

## Source review (VAL-012)

Review the affected source for each implementation package that implements or changes modeled hardware behavior. Use the approved component contracts and linked evidence to check the mapping. The review must work as a reading exercise without building or running the simulator.

- Identify the hardware components and the owners of their registers, latches, memory and clock state.
- Trace representative signals and buses through their construction-time wiring, drivers, consumers and resolution.
- Follow representative hardware operations from input sampling through state changes and output visibility. Check that control flow and nearby rationale make important ordering dependencies and approved abstractions understandable.
- Review names of variables, properties, methods, classes, enumerations and constants. A reader should be able to identify each hardware role and distinguish preparing a signal, sampling an input, latching a value, advancing a counter, changing a register and driving an output. Retain established nomenclature where it helps readers cross-reference hardware documentation. Prefer explicit names over unnecessary abbreviations or generic verbs such as `Process`, `Handle`, `Execute` and `Update`, and replace placeholders such as `Temp` or `State` where the specific value or state can be named. Check that comments explain rationale, dependencies and hardware exceptions.
- Check that any indirection needed to express the behavior has a clear purpose. Record unnecessary software complexity that obscures the hardware as an acceptance finding.

Record the source paths and behavior reviewed, including naming findings and their disposition, with the implementation work package. For example, a source review of the WRAM write must be able to trace U3 selection, the SRAM's pending write window, the prior bus sample and the subsequent resolution directly from the code. VAL-SRAM-001 separately verifies the runtime behavior. Both applicable source review and functional verification are required for acceptance.

Final VAL-012 acceptance of each major modeled hardware component requires recorded project-owner review of its implemented source. Agent self-review and functional test results are supporting evidence. Record owner disposition before accepting the component at its applicable implementation gate.

P20 checks whether the proposed organization supports the same reading exercise before G0, using the [consolidated CPU, PPU and APU illustrations](../Planning/SourceDesignReview.md). The preliminary assessment informs specification readiness. Implementation work packages apply VAL-012 to the resulting source.

## Traceability follow-up from P01

| Coverage gap | Governing requirement | Resolve in | Verification to specify |
|---|---|---|---|
| Normal CPU and PPU pin behavior at power-on and manual reset in the successful-authentication case | PRJ-R015, SIG-R004 | P05/P06, then P09/P10/P12 and P17 | Contract-derived digital reset traces and independent CPU/PPU behavior fixtures under VAL-003/008 |
| Physical memory inspection without hardware side effects | PRJ-R005, ARC-R005 | P15/P16, then P17 | Inspect while paused and running and compare behavior against an unobserved run. Include memory-mapped reads with side effects to distinguish inspection from bus access under VAL-009/010. |

In each owning detailed spec, add a stable requirement ID for the obligation or explicitly map it to a governing requirement. Record the verification ID and implementation work package in the matrix during P19. Use the same check for mandatory prose added or retained in other detailed specs.

## Additional scope acceptance
Verify reset behavior at the CPU and PPU interfaces under the declared successful-authentication assumption; do not claim authentication or expansion-port compatibility. Include a design/dependency review and headless execution check demonstrating that no AI service is needed to operate the simulator.

## Optional local commercial fixtures

VAL-007/011 may use local copies of Donkey Kong and Super Mario Bros. for opt-in integration checks. Tetris belongs to the later MMC1 expansion. The standard automated hardware suite uses synthetic or appropriately licensed validation fixtures and runs without any commercial ROMs. An absent optional file skips only that local demonstration. Keep the files out of the repository, CI inputs and distributed artifacts.

| Fixture | Accepted iNES file CRC32 | Accepted NES 2.0 file CRC32 | Canonical PRG+CHR CRC32 |
|---|---|---|---|
| Donkey Kong (World) (Rev 1) | `E40B593B` | `053014FF` | `6F97C721` |
| Super Mario Bros. (World) | `3337EC46` | `393A432F` | `D445F698` |
| Nintendo's Tetris (USA), later expansion | `6D72C53A` | `D16EA396` | `1394F57E` |

P17 uses the [verified cartridge metadata](../Hardware/CartridgeScope.md#verified-local-containers) to verify actual header classification, each chip's contents, and the canonical payload SHA-1. The NROM pairs must normalize to the same board and chip contents regardless of path. The initial loader must report unsupported hardware for both Tetris containers. Later, compare the NES 2.0 configuration with explicit SEROM construction from the legacy payload. The standard suite exercises the same equivalence and error rules with synthetic images.

## Optional fixture run results

The [SingleStepTests runner](../../tests/SDNES.Core.Tests/Validation/SingleStepCpuVectors.cs) matched **2,560,000 of 2,560,000 cases** on .NET SDK 10.0.401 in Release, with 10,000 scenarios for every opcode. The [manifest](CpuVectorManifest.csv) records SHA-256 for all 256 NES6502 files at revision `2f6980a2d95757486c7bee24355c360e40e2a224`. The runner verifies the case count and initial opcode for each file. Tests used flat fixture memory and compared every recorded bus cycle and final registers and storage. Stored status excludes the two stack-only bits. All twelve JAM opcodes matched their finite prefixes and held $FFFF reads. This is an ISA-level check. A [directed board case](../../tests/SDNES.Core.Tests/Hardware/ReferenceBoardTests.cs) separately confirms that an indexed page crossing reads mirrored PPUSTATUS at $3F02, clears the scroll write toggle, and reads the corrected $4002 address without PPU select. Board interrupt, DMA and peripheral timing cases remain separate. The data is MIT-licensed by Thomas Harte and contributors and is stored outside the repository. [Pinned source and procedure](https://github.com/SingleStepTests/65x02/tree/2f6980a2d95757486c7bee24355c360e40e2a224/nes6502) · [License](https://github.com/SingleStepTests/65x02/blob/2f6980a2d95757486c7bee24355c360e40e2a224/LICENSE)

The [local demonstration runner](../../tests/SDNES.Core.Tests/Validation/LocalNromDemonstrations.cs) verified each approved PRG+CHR SHA-1, compared chip data and mirroring, and booted both containers for each NROM title. Both containers gave the same first complete nonuniform frame within 32,000,000 master transitions. The hashes below identify the toolkit-independent display RGB mapping in its packed ARGB form, serialized as little-endian words. They measure equivalence between the two containers. Console fidelity is judged against independent hardware and timing cases. Both Tetris containers returned an unsupported mapper 1 error.

| Fixture | First nonuniform frame | Inclusive edges | Host ARGB SHA-256 |
|---|---:|---|---|
| Donkey Kong (World) (Rev 1) | 5 | 2,858,960–3,513,000 | `48B25F4AC922FF4004A4DFC4773D78295CD0BEDC3CC15632CD4830AC79EB97F2` |
| Super Mario Bros. (World) | 33 | 22,871,568–23,525,608 | `4CED559481F3AA0AFC6EAE883AA9E0FFE4834CDE17196A6D80C25169428248B8` |

Use the following PowerShell commands to separate the standard run from the opt-in runs. Point the environment variables to existing local files. The test process opens them for reading and can report fixture hashes. It creates no fixture copies or screenshots.

```powershell
dotnet test SD-NES.slnx --filter 'TestCategory!=ExternalFixtures'
$env:SDNES_SINGLE_STEP_NES_DIR = 'C:/path/to/local/nes6502/v1'
$env:SDNES_LOCAL_NROM_ROOT = (Resolve-Path roms).Path
dotnet test SD-NES.slnx -c Release --filter 'TestCategory=ExternalFixtures' --logger 'console;verbosity=detailed'
```

### APU reset qualification

Blargg's `4017_timing.nes` from mirror revision `ee8e6b49277a47746bf2f3fb602f11b2b42b9e38` is an iNES NROM-256 image with vertical mirroring and no header-declared battery flag or trainer. Its 40,976-byte file has SHA-256 `0E6072C6DCEE98FB73DC7F3AF2E48FACE78BE300E8510515ED48DC75D15C1F13`. The console loaded it normally at PPU offset 0 and used the default get seed. The CPU pin trace captured fully driven writes at $6000–$6003 under the approved NROM configuration without cartridge RAM. The fixture remains local. [Pinned fixture source](https://github.com/christopherpow/nes-test-roms/blob/ee8e6b49277a47746bf2f3fb602f11b2b42b9e38/apu_reset/source/4017_timing.s) · [Pinned result protocol](https://github.com/christopherpow/nes-test-roms/blob/ee8e6b49277a47746bf2f3fb602f11b2b42b9e38/apu_reset/readme.txt)

The cold path wrote signature `DE B0 61`, then requested reset with `$81` at edge 13,538,556. After 26,000,000 settled edges, the run queued a normal warm reset for the next boundary. The warm path repeated the signature and wrote final pass `$00` at edge 41,040,948. Physical WRAM $0226 held `$0A` at both run boundaries, inside Blargg's published 9–12 cycle range for the effective $4017 write. Both captures reported zero drops. The [directed board matrix](../../tests/SDNES.Core.Tests/Hardware/ReferenceBoardTests.cs) separately exercises all four warm-reset control combinations under both startup phases. It checks frame age 7 or 6 at the first opcode fetch, length-counter clear, and the first frame-interrupt status and request boundary.

### AccuracyCoin timing qualification

The MIT-licensed NROM-256 fixture at revision `fa5e13463e497626cc3c460662f9d56a08d75603` had SHA-256 `76081AEAFA8E0DF857EB7CACE90A826CB562282AABED3B42123D5B8BD9A9D622`. It booted through the normal loader and controller input path at phase offset 0. On-screen returns were read from source-defined physical WRAM offsets, using the fixture's own result interpretation. For a completed result, bit 0 indicates pass, and a failure carries its error number above the bottom two bits. `$03` is the fixture's in-progress marker. [Pinned assembly and result protocol](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm) · [Pinned success variants and error codes](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/README.md)

| Run budget, settled edges | Results at boundary |
|---|---|
| 270,019,440, run all from the first menu | Many CPU checks completed. The suite had reached NMI Overlap IRQ, with no result written for that case by the run boundary. |
| 209,159,440, NMI Overlap IRQ retest | Returned `$01` in the isolated run. |
| 212,399,440, DMA page | DMA + open bus, DMA + $4015 read, and DMC + OAM DMA returned `$01`. DMA + $4016 read returned `$05`. Implicit DMA Abort returned `$09`, the expected pre-mid-1990 variant. DMC DMA Bus Conflicts and Explicit DMA Abort initially each returned `$0A`, error 2. |
| 98,859,440, Explicit DMA Abort retest | Returned `$01` after the pending-reload and active DMA paths were corrected. All sixteen measured lengths match the fixture key `04 04 04 04 04 04 03 04 01 01 00 00 00 00 00 00`. Directed board tests separately check a completion discarded by the stopped reader and an abort blocked by a core write. |
| 144,399,440, DMA page retest | DMA + $2002 read returned `$05`. DMA + $2007 read and DMA + $2007 write each returned `$01`. Open bus, $4015 read, $4016 read, DMC + OAM, and early implicit abort retained their previous passing results. Explicit abort returned `$01`. The remaining DMC DMA Bus Conflicts result was `$0A`. |
| 92,979,440, DMC DMA Bus Conflicts retest | Returned `$0A`. The isolated case's ordinary controller read established D0 high. A later CPU-facing sample at WRAM $0516 was $00 where the fixture expected $01, while the corresponding ROM-$FF case at $0536 was $E1 as expected. See D32. |
| 140,814,288, APU page | A required CPU DMA sample at $0216 had known mask $E0 and faulted, with the core PC at $4001. The fixture's APU Register Activation test includes a page-2 OAM DMA while the CPU holds a register-region read. The existing resolution rules qualify ROM/controller overlaps and leave the additional actively driven WRAM collision unresolved. |
| 163,279,440, Frame Counter IRQ retest | Returned `$01` in the isolated run. |
| 181,219,440, Frame Counter 4-step | Returned `$01` at physical WRAM $0468. |
| 184,159,440, Frame Counter 5-step | Returned `$01` at physical WRAM $0469. |
| 187,099,440, Delta Modulation Channel | Returned `$01` at physical WRAM $046A. |
| 127,099,440, DMC Reload Timing | Returned `$06` at physical WRAM $0497. Error 1 means the six-pair open-bus comparison failed. |
| 130,039,440, DMC Playback Rate | Returned `$01` at physical WRAM $0498. |
| 97,399,440, APU Length Counter | Returned `$01` at physical WRAM $0465. |
| 100,339,440, APU Length Table | Returned `$01` at physical WRAM $0466. |
| 92,979,440, Controller Strobing | Returned `$01` at physical WRAM $045F. |
| 95,919,440, Controller Clocking | Returned `$05` at physical WRAM $047A, a passing variant. |
| 95,099,440, DMC Reload Timing retest | Returned `$01`. All six pairs matched the fixture's hardware key after the rate-latch boundary correction. |
| 95,099,440–109,799,440, DMC regression retests | Basic DMC, DMC Playback Rate, Explicit DMA Abort and DMC + OAM DMA each returned `$01` in isolated runs. Implicit DMA Abort returned `$09`, the expected early variant. |
| 224,759,440, PPU timing page | Vblank beginning returned `$01`. Vblank end was still `$03`. Remaining cases on that page were unrun. |
| 310,639,440, Vblank end retest | Returned `$01` in the isolated run. The seven sampled flags matched `01 01 01 01 00 00 00`. |
| 68,579,440, isolated NMI Control | Returned `$01` at physical WRAM $0452. The fixture exercises `$2000` enable changes during vblank and CPU polling around `STA` and `INC`. |
| 236,519,440, isolated NMI Timing | Returned `$01` at physical WRAM $0453. The ten handler samples at $0050–$0059 were `03 02 02 02 02 02 02 01 01 01`, matching the fixture's primary alignment key. |
| 334,459,440, isolated NMI Suppression | Returned `$01` at physical WRAM $0454. The ten packed status and handler samples were `00 02 02 02 00 01 01 03 03 03`. All scored positions match the fixture. |
| 312,399,440, isolated NMI at Vblank end | Returned `$06` at physical WRAM $0455. Both seven-byte handler-count groups at $0050 and $0060 were zero. The fixture expects `01 01 01 00 00 00 00` for each group. |
| 225,339,440, isolated NMI disabled at Vblank | Returned `$06` at physical WRAM $0456. The seven samples were `00 01 01 01 01 01 01`. The fixture requires zero for the second and third samples and leaves the fourth unscored. |

The four- and five-step cases observe pulse length through timed $4015 reads. The [directed APU tests](../../tests/SDNES.Core.Tests/Hardware/Apu/AudioProcessingUnitTests.cs) also check the triangle linear and length counters immediately before and at every scheduled quarter-frame clock, through wrap and into the next sequence. They exercise the two frame modes independently of external bus overlap.

DMC Reload Timing writes $4010 at six consecutive CPU offsets around the timer reload and uses two $4000 reads in each iteration to distinguish the fast and slow DMA windows. The pinned fixture's hardware key is `40 00 | 40 00 | 40 00 | 40 00 | 00 40 | 00 40`. Before the correction, at edge 92,099,440, physical WRAM $0500–$050B held `40 00 | 40 00 | 40 00 | 00 40 | 00 40 | 00 40`. Only the fourth pair differed. The fixture labels this the coincident-write case and expects the new rate. [Pinned assembly and key](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L8886-L8998)

An I17 capture distinguished the write cycle from the register latch. For the third pair, the rate latch and divider reload both occurred on edge 76,576,584 and the divider took 428. For the fourth pair, the divider took 54 and the bit count dropped from 2 to 1 at edge 76,636,008, when the CPU started driving the $4010 write address. The qualified write latched the 428-cycle period on edge 76,636,032, one CPU cycle later. The trace had 126,578 records and zero drops. The corrected digital contract preserves the bit-clock and DMA-request edge and samples the next period after the write covering that edge closes. This timing models the observed result. The physical latch phase remains outside the model. [VAL-APU-010](../Hardware/ApuPlan.md#initial-validation-inputs) · [Directed $4010 boundary tests](../../tests/SDNES.Core.Tests/ObservationTests.cs)

D31 proposes a qualified digital rule for the WRAM case. AccuracyCoin's test accepts more than one physical outcome for the driven controller bits in OAM page-2 reads and expects the driven WRAM D5 on coincident $4015 access. Mesen 2.1.1 combines controller and external reads without requiring external ROM. Adopt the narrowly qualified low-dominant controller result as a deterministic baseline if approved, with a directed test for driver masks, status D5 and controller clock continuity. The applicable evidence does not establish a universal contention priority. [Mesen 2.1.1 DMA reads](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.cpp#L420-L482)

The [directed D31 fixture](../../tests/SDNES.Core.Tests/Hardware/Cpu/DmaTests.cs) runs a page-2 OAM DMA with the core held in the APU region. At external $0215 the internal decode selects $4015 while WRAM drives all eight bits. Triangle length is active and the prior CPU internal latch has D5 clear. WRAM D5 clear and set both produce `$04` at physical OAM $15 under the current rule. The proposed rule would produce `$04` and `$24` respectively. The following external $0216 read selects controller 1 with WRAM driving `$FF` and the controller buffer driving low on D0–D4. Both directed cases observe drive mask `$FF`, conflict mask `$1F` and known mask `$E0`, then fault at completion. Under the proposed rule the resolved `$E0` would be fully known while retaining the conflict mask and ordinary select transitions. The resulting OAM attribute byte at $16 would be `$E0` for this input. The fixture records the present boundary while D31 awaits the owner's disposition.

D32 covers the ROM case separately. AccuracyCoin checks the data seen by the resumed CPU when ROM D0 is low and controller D0 is high. Its expected D0 is high. The test source distinguishes the CPU and DMC observations and supplies no oracle for the bit that entered the DMC shifter. The [directed SD-NES fixture](../../tests/SDNES.Core.Tests/Hardware/Cpu/DmaTests.cs) holds the core on $4000 and lets the $C016 fetch select the controller. It reads the retained byte after both sources release, then measures the first-bit DAC delta to distinguish what actually reached the DMC.

| ROM D0 | Controller D0 | SD-NES overlap D0 | SD-NES resumed CPU D0 | SD-NES DMC first-bit delta |
|---:|---:|---:|---:|---:|
| 0 | 1 | 0, conflict set | 0 | −2 |
| 1 | 1 | 1 | 1 | +2 |

The recommended D32 change gives the controller contribution precedence on the CPU-facing retained D0–D4 only for a completed ROM DMA/controller overlap. Leave the existing resolved DMA sample and conflict mask in place. This models the observed CPU result while keeping the prior DMC assumption explicit. A single controller-priority resolved sample for both consumers is another deterministic option. RustyNES implements that option in the inspected v3.7.1 workspace, whereas the pinned Mesen 2.1.1 merge gives low dominance where both sources drive. The implementation comparison supplies no independent DMC hardware result. Use the two-case fixture to verify the CPU retention change and the intentionally preserved DMC delta if approved. [AccuracyCoin DMC conflict fixture](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm) · [RustyNES DMA read, main inspected 2026-11-27](https://github.com/doublegate/RustyNES/blob/main/crates/rustynes-core/src/bus.rs#L3424-L3454) · [Mesen 2.1.1 DMA reads](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.cpp#L420-L482)

These menu runs cold-booted for 28,589,440 master edges before input. Controller 1 taps were held for 1,470,000 edges and released for 1,470,000 edges between navigation taps. A run-all pass used Start on the initial header. Page runs moved left to the intended page and pressed A. Individual retests also moved down to their named test before pressing A. The test records all used offset 0.

### NMI at vblank boundaries

The isolated **NMI disabled at Vblank** run returned `$06` (error 1) at offset 0. A repeat through the normal CLI captured 270 changes with zero drops. The second and third iterations had vblank set and `/NMI` fall on the same settled edge. The following CPU cycle boundary sampled the low pin before the PPUCTRL write cleared D7 and released `/NMI` on that edge. Both interrupts reached the fixture's `INY` handler. The fixture expects no interrupt in either iteration. [Pinned assembly and expected results](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L7062-L7102)

| Fixture sample | Vblank set and /NMI asserted | PPUCTRL write and /NMI release | Pulse width in master transitions | Observed / expected handler count |
|---:|---:|---:|---:|---|
| 2 | 104,293,960 | 104,293,968 | 8 | 1 / 0 |
| 3 | 120,018,152 | 120,018,168 | 16 | 1 / 0 |

The isolated **NMI at Vblank end** run at offset 0 reproduced `$06`. The capture contained 716 records with zero drops. Every tested flag clear occurred 54,560 master transitions after the preceding flag set, the interval from 241:1 to 261:1. Both seven-sample loops, which use different instruction sequences after `$2000`, produced the same pin timing relative to the write and the same zero handler counts. [Pinned fixture and expected results](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L6995-L7061)

| Sample in each loop | Vblank clear relative to `$2000` write close, in master transitions | Settled `/NMI` low duration, in master transitions | Observed / expected handler count |
|---:|---:|---:|---|
| 1 | +16 | 16 | 0 / 1 |
| 2 | +8 | 8 | 0 / 1 |
| 3 | 0 | 0 | 0 / 1 |
| 4–7 | −8, −16, −24, −32 | 0 | 0 / 0 |

All writes closed at CPU phase 0. In samples 1 and 2, the CPU saw the old high pin when it sampled on the closing edge. The PPU then drove the pin low, and the flag cleared before the next CPU sample 24 transitions later. Sample 3 produced no low pin because the write and flag clear settled together. Those first three write edges were 76,473,816, 92,198,016 and 107,922,216 in the first loop and 179,395,800, 201,552,624 and 223,709,448 in the second.

The offset 2 run ended at the same 312,399,440 edges with `$06`, both groups of handler counts zero, and 716 records with zero drops. The flag cleared +10, +2 and −6 transitions from the first three write closes in both loops. Samples 1 and 2 again produced pulses wholly between CPU captures. Sample 3 produced no pulse because the PPU had already cleared the flag. A different order for coincident events alone therefore cannot explain the offset 2 result.

D35 tracks both timing discrepancies. Capturing the settled pin after publication at phase 0 would change the sampled level for the first two missed pulses at vblank end and for the two extra pulses at vblank start. With the observed pin sequence, that capture change alone still leaves the simultaneous enable and flag clear in sample 3 without a low pin. Any proposal must account for that case and preserve ordinary sustained NMI, `$2002` suppression, and instruction polling. The traces establish SD-NES ordering at these boundaries. The physical ordering remains open. Mesen 2.1.1 advances its PPU by different intervals for CPU reads and writes before sampling the interrupt input. Its scheduler gives a comparison for relative timing. [RP2A03G capture contract](../Hardware/Rp2A03Plan.md#halt-and-reset-boundaries) · [Mesen 2.1.1 cycle boundaries](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.cpp#L275-L301)

#### Earlier write and capture experiment

An isolated build applied the whole PPUCTRL byte at CPU phase 12, after the selected write data resolved, and applied it once per access. The RP2A03G sampled the previously settled `/NMI` pin at phase 17. Other PPU register write boundaries, `/IRQ` capture, CPU instruction polling and external transfer completion kept their production timings. Phases 12 and 17 test a relative ordering inferred from the two baseline traces. Phase 12 is the existing start of valid write drive. Phase 17 samples after the latest preceding noninterrupt clear at offset 0 and before the third expected clear at offset 2. Mesen 2.1.1 also distinguishes write visibility from capture and the subsequent instruction decision. Its source does not establish these phase numbers for SD-NES. [Mesen 2.1.1 CPU write and interrupt decision](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.cpp#L209-L301)

| Isolated AccuracyCoin case | Offset | Result and sample evidence |
|---|---:|---|
| NMI Control | 0 | `$01`, including the `STA` and `INC` poll cases. |
| NMI Timing | 0 | `$01`, `03 02 02 02 02 02 02 01 01 01`, identical to the production run. |
| NMI Suppression | 0 | `$01`, `00 02 02 02 00 01 01 03 03 03`, identical to the production run. |
| NMI disabled at Vblank | 0 | `$01`, `00 00 00 00 01 01 01`. The fourth sample is unscored. |
| NMI at Vblank end | 0 | `$01`, `01 01 01 00 00 00 00` in both loops. The third write produced a 12-transition pulse. The fourth produced a 4-transition pulse that ended before capture. |
| NMI at Vblank end | 2 | `$01`, `01 01 01 00 00 00 00` in both loops. The third write produced a 6-transition pulse and the fourth produced no pulse. |
| NMI at Vblank end | 4 | `$01`, `01 01 01 00 00 00 00` in both loops. The third write produced an 8-transition pulse and the fourth produced no pulse. |
| NMI at Vblank end | 6 | `$01`, `01 01 01 00 00 00 00` in both loops. The third write produced a 10-transition pulse. The fourth produced a 2-transition pulse that ended before capture. |

The existing automated suite against the first experimental binaries produced 208 passes, four failures and five optional skips. All four failures use the PPU-only test fixture, which drives write data and then deselects the register without advancing the CPU or invoking the experiment's write-data sample. The affected tests cover warmup, between-dot NMI, background addresses and tall flipped sprites.

A second isolated build kept the board independent of the CPU phase for PPUCTRL writes. After CPU bus resolution, the PPU checked select, direction, register address, and whether the byte was fully driven and known. It latched once per selected write. The existing PPU-only fixture ran that same evaluation after resolving its simulated CPU write drive. All 212 standard tests passed. Four additional directed cases also passed. The PPU ignored retained and partially driven bytes, latched the first fully driven byte once, and accepted the next byte in a new select window. Reset canceled an unfinished write. During OAM DMA the CPU ignored a one-transition pulse presented at phase 16 and serviced a pulse presented at phase 17 after the hold released. Both optional NROM demonstrations separately passed their header-container frame equivalence tests.

The AccuracyCoin rows above used the first experimental build. The second build also ran **NMI disabled at Vblank** at offsets 0, 2, 4 and 6. At 245,339,440 edges every run returned `$01` at `$0456` and `00 00 00 00 01 01 01` at `$0050–$0056`. The sparse pin traces contained 675, 677, 675 and 675 records respectively, with zero drops.

#### Rendering consumers of PPUCTRL

Eight more directed cases passed in the chip-owned experiment. The Release suite then passed 224 tests with five optional skips. The full-board cases ran a synthetic `STA $2000` on visible scanline 0 and observed drive at CPU phase 12, while the PPU was selected. The raster operation occurred before `/CS` released at phase 0. The PPU-only cases drove the same selected write and followed the result through the physical memory signals.

| Field and consumer | Data settled before the raster operation | Data settled after the raster operation |
|---|---|---|
| D0 and horizontal `t` → `v` copy at dot 257 | `v` copied the new horizontal nametable bit. With vertical mirroring, the nametable prefetch drove that bit on CIRAM A10. | `t` changed and `v` retained the horizontal bit already copied. The same prefetch drove the prior CIRAM A10 value. |
| D4 and background pattern-low address at dot 325 | ALE published the new CHR bank and `/RD` retrieved its distinct test byte. | The current fetch retained its published bank through `/RD` and retrieved the old bank's distinct test byte. |

For D35 production review, retain the directed cases and qualify consecutive RMW writes and instruction polling in the proposed code. Preserve address decoding, bus retention and the passing `$2002` suppression behavior. These are candidate changes to the approved P09/P10/P12 timing contracts.

#### Dot-257 open-bus race

The published `PPU_CONTROL` write experiment compares Blargg's original `$2000` test with Fiskbit's `$2100` mirror variant. The thread reports opposite nametable effects and relays a two-of-four phase result from Blargg. Eugene.S identified an AV Famicom with RP2A03H and RP2C02H-0 for earlier recordings in the thread. The mirror report gives no phase map for the selected NES-CPU-07 configuration. The later vertically mirrored `split_scroll_test_v2` attachment tests a distinct `$2006` interaction. Mesen 2.1.1 has an optional dot-257 open-bus behavior with a dot-level condition that does not identify the NES-CPU-07 subphase. [Blargg and Fiskbit mirror experiment](https://forums.nesdev.org/viewtopic.php?p=230434) · [Revision and alignment discussion](https://forums.nesdev.org/viewtopic.php?p=230391) · [Separate `$2006` fixture](https://forums.nesdev.org/viewtopic.php?p=248986) · [Mesen 2.1.1 scroll glitch implementation](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp)

A synthetic NROM-128 probe used vertical mirroring and an actual CPU `LDA #bit` followed by `STA $2000` or `STA $2100`. The old and written PPUCTRL D0 were deliberately equal. The probe staged the PPU on visible scanline 0, then allowed the CPU to run its reset sequence and program. It swept four starting dots near dot 219 and explicitly varied the CPU start by 0, 2, 4 and 6 master transitions relative to the raster. Both models ran the same 64 cases. In one tested relative placement, `/CS` asserted one transition before the dot-257 copy and CPU write data began driving two transitions after the copy. At that copy, the retained operand high byte was fully known and the CPU bus's driven mask was zero.

| Write and retained byte in that window | Production CIRAM A10 at ensuing prefetch | Prototype CIRAM A10 at ensuing prefetch | Prototype A10 on the following prefetch |
|---|---:|---:|---:|
| `STA $2000`, D0 set, `$20` retained | 1 | 0 | 1 |
| `STA $2100`, D0 clear, `$21` retained | 0 | 1 | 0 |

The first prototype sampled the settled CPU bus after it resolved on the copy edge. It changed the two rows shown and qualified one of the four relative phases. A second prototype sampled the previous settled bus in the PPU when advancing to visible dot 257. It also qualified the immediately adjacent phase, in which `/CS` was already active and valid CPU data arrived on the copy edge. Both placements produced the same mirror-specific CIRAM A10 change. The other 60 cases, `t`, the completed write, CPU bus retention and the following scanline's A10 were unchanged. The candidate uses the retained D0 for this copy only, when a PPUCTRL write is already selected, no driver was active and D0 was known. The two qualifying relative phases are consistent with the reported count. Their correspondence to exact physical RP2C02G-0 phases remains unverified.

The previous-settled candidate passed 212 standard tests against the original baseline with five optional skips. A combined D35/D36 isolated build produced identical traces on all 64 cases and passed the 224 standard and directed cases from the D35 experiment, with five optional skips. D36 proposes this deterministic qualification as a P12 baseline for owner approval. Retain the relative-phase sweep, both mirrors, one-line recovery and the independent D35 rendering checks during production validation.

### PPU rendering qualification

The same AccuracyCoin image and input procedure supplied independent rendering evidence. The Sprite Evaluation page ran at zero-based menu index 18 and the Advanced Background Evaluation page at index 20.

| Run budget, settled edges | Results at boundary |
|---|---|
| 191,819,440, Sprite Evaluation page | Sprite Overflow Behavior and Sprite 0 Hit Behavior returned `$01`. The `$2002` Flag Timing case returned `$06`, error 1 for flag clearing. Suddenly Resize Sprite was in progress. Later cases remained unrun. |
| 160,639,440, isolated `$2002` Flag Timing | Reproduced `$06`. The four sampled bytes at $006C–$006F were `E0 E0 E0 00`. The fixture's primary answer is `E0 E0 80 00`, with another alignment variant in the pinned assembly. |
| 230,939,440, Advanced Background Evaluation page | Attributes as Tiles and Hybrid Addresses returned `$01`. Stale BG Shift Registers returned `$12`, error 4 for sprite X when rendering is disabled through dot 339. BG Serial In returned `$0A`, error 2 for the skipped-reload case. ALE + Read returned `$0A`, error 2 for the timed `$2007` address effect. |
| 109,759,440, isolated BG Serial In after the shifter correction | The skipped-reload fixture still returned `$0A`. The shifter correction alone is insufficient for the complete rendering-toggle case. |
| 108,879,440, isolated Stale Sprite Shift Registers | Returned `$0E` at physical WRAM $048F. The fixture reports error 3, which expects a sprite pattern to remain available after forced blanking across scanlines. |
| 70,939,440, isolated Sprites On Scanline 0 | Returned `$0A` at physical WRAM $0484. Error 2 expects stale secondary OAM to be able to supply a pre-render fetch for line 0. The current PPU explicitly disables pre-render sprite slots. The later odd-frame case remains unqualified. |
| 137,699,440, isolated ALE + Read | Returned `$0A` at physical WRAM $0491. The [first attempt's pin trace](#ppudata-and-the-background-memory-port) isolates the latched address difference. |
| 138,579,440, isolated $2007 read with rendering | Returned `$01` at physical WRAM $048A. This shorter case passes under the current render-port contract. |
| 122,639,440, isolated Rendering Flag Behavior | Returned `$01` at physical WRAM $0486. Either display enable alone keeps the shared rendering pipeline active for the fixture's ordinary enable changes. |
| 359,459,440, isolated $2007 stress sweep | Returned `$0A` at physical WRAM $048E. The alignment marker `$C0` first appears at $0507. The fixture expects it at $0503 or accepts $0502 after rotation. The later stable-byte comparison remains unqualified. |

D33 covers the flag-clearing result. The fixture describes clearing all three status flags on pre-render dot 1, sampling vblank when the read opens, and observing D6/D5 at CPU sampling. The initial P12 contract holds the whole byte from select assertion. The proposal keeps the raster flag timing and revises only the CPU-port visibility window for the sprite flags. Compare mask bits and pin values through select, flag clear and M2 fall before adopting it.

The [directed motherboard read](../../tests/SDNES.Core.Tests/Hardware/ReferenceBoardTests.cs) opens `LDA $2002` before pre-render dot 1, with D7–D5 all set. For offsets 0, 2, 4 and 6, the sprite flags clear 7, 9, 11 and 13 master transitions after select respectively, while M2 remains high. The CPU samples 15 transitions after select, receiving $E0 in all four cases with the current full-byte hold. This isolates the missing live output from the raster clear timing. If D33 is approved, the expected trace is $E0 on select and $80 from the flag clear through the CPU sample. Preserve the vblank read acknowledgement on select. Publish the live D6/D5 contribution from the PPU after dot advancement and resolve it on the existing CPU bus. The directed windows keep flag clear and M2 fall on different edges.

The isolated D33 build passed that trace at all four offsets. At dot 1 and at the CPU sample, the full byte was `$9E`. D7 retained the vblank sample, D6/D5 had cleared, and D4–D0 retained `$1E`. At dot 1 the PPU I/O latch also read `$9E`, and the motherboard bus had `$FF` driven and known masks and a zero conflict mask. The PPU updates only D6/D5 after the raster changes and requests CPU-bus resolution only when its output byte changes. The original select acknowledgement, raster flag timing and CPU closing-edge sample remain in place. The isolated Release run passed all 212 standard cases with five optional skips. [Pinned AccuracyCoin explanation and expected results](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L1786-L1907)

| D33 fixture run | Result |
|---|---|
| `$2002` Flag Timing at 180,639,440 edges, offset 0 | The clear samples were `E0 E0 80 00`, matching the primary key. |
| `$2002` Flag Timing at 180,639,440 edges, offsets 2, 4 and 6 | The clear samples were `E0 80 80 00`, matching the alternate key. |
| Flag-setting subtest at all four offsets | The combined verdict advanced from `$06` to `$0A` at `$048D`. The samples at `$0053–$0055` were `00 60 60`. The fixture accepts `00` or `40` at `$0054` and requires `60` at `$0055`. |
| NMI Suppression at 339,459,440 edges, offset 0 | `$01` with the previously passing ten samples `00 02 02 02 00 01 01 03 03 03`. |
| DMA + `$2002` Read at 133,279,440 edges, offset 0 | `$05`, retaining the fixture's passing two-APU-cycle load-DMA result. |
| Sprite Overflow Behavior at 84,759,440 edges, offset 0 | `$01`. |
| Sprite 0 Hit Behavior at 102,699,440 edges, offset 0 | `$01`. |

The AccuracyCoin runs in the table used only the live-status change with the original NMI and write timing. [Pinned DMA fixture and success codes](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L1385-L1453)

For the flag-setting discrepancy, the offset-0 trace followed the fixture's `LDA $2002` at `$9514` on scanline 128. Sample 3 closed at dot 130 on edge 86,118,384, before the PPU published either flag on that edge. Sample 4 saw both flags rise at dot 130 while `/CS` was low, then read both at dot 131, edge 86,833,128. Sample 5 read both at dot 132. TriCNES likewise detects overflow during the evaluator comparison. It copies that result to the CPU-facing flag ahead of the next evaluation, and reads that delayed flag at the end of `$2002`. Its implementation supports evaluating a separate readback boundary without moving sprite evaluation or the pre-render clear. [AccuracyCoin flag-set program](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L1872-L1949) · [TriCNES implementation, main inspected 2026-11-28](https://raw.githubusercontent.com/100thCoin/TriCNES/refs/heads/main/Emulator.cs)

A second isolated D33 build qualified the full fixture. The overflow comparator still sets its result on the evaluation dot. The CPU-facing D5 latch takes the result at the next dot boundary, before that dot's evaluator work. The existing pre-render clear and shared reset clear both states. The directed diagonal-overflow case sees the internal result at dot 132, D5 low at dot 132 and D5 high at dot 133. A read immediately after warm reset release sees D5 low. Both D6 and the CPU-facing D5 continue to drive live during a selected read. At 115,639,440 edges, all four offsets returned `$01` at `$048D`, with `00 40 60` at `$0053–$0055` and the same passing clear keys in the table. The extended combined D33/D35/D36 build passed 224 standard and directed cases with five optional skips. The one-dot delay is an evidence-informed readback convention pending approval under D33.

D34 tracks the background reload during blanking, PPUMASK timing and the `$2007` address effect. The background high-plane serial input is now 1, matching the fixture's documented shifter behavior. A [directed test](../../tests/SDNES.Core.Tests/Hardware/Ppu/PpuBackgroundTests.cs) blanks either dot 8 or dot 9. During the dot-8 case the dot-9 reload clears the serial bits from the high-plane shifter's low byte. During the dot-9 case the low seven bits remain set and shift on the next enabled dot. The independent skipped-reload fixture also exercises PPUMASK timing. Mesen 2.1.1 processes one further dot under the old render-enable state before making the new state effective for rendering. The current model uses the start of the next dot. Compare per-dot mask effects and the serial fixture to isolate the failing strobe. [Mesen rendering state update](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp#L1262-L1266) · [Mesen render-enable delay](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp#L1319-L1355)

The sprite case can be separated from the global PPUMASK delay. The [directed dot-339 case](../../tests/SDNES.Core.Tests/Hardware/Ppu/PpuSpriteTests.cs) fetches a sprite at X=128, then closes a $2001 write just after dot 338 or 340. Both runs blank the next line's first 16 visible dots. The current output unit emits its first sprite pixel at X=144 in both runs. Fiskbit's Visual 2C02 analysis identifies a dot-339 request to start sprite X countdown. AccuracyCoin's hardware tests distinguish the countdown and pattern shift enables. Its expected model for an ordinary scanline is that an armed counter advances during visible dots even during forced blanking, while pattern shifts pause. Missing the start request leaves the sprite's prior count mode in place. For the directed inputs, this predicts first sprite pixels at X=16 when dot 339 is blanked and X=128 when the start request is present. Model count-versus-shift mode inside each sprite output unit if approved. Test the state carried across line boundaries and the odd-frame skip separately. This proposal leaves the P12 PPUMASK write delay and memory fetch contract for their separate D34 cases. [Fiskbit's sprite analysis](https://forums.nesdev.org/viewtopic.php?t=26291) · [PPU signal table](https://www.nesdev.org/wiki/PPU_signals) · [Pinned fixture cases](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L3005-L3119)

The [directed pre-render fetch case](../../tests/SDNES.Core.Tests/Hardware/Ppu/PpuSpriteTests.cs) confirms that the sprite evaluated on visible line 239 remains in secondary OAM with tile `$01` and X=8. At pre-render dots 261 and 263 the PPU presents `$0FF0` and `$0FF8` on the board's latched address bus. The fetch therefore substitutes tile `$FF` even with the stale entry present. Treat selection of stale secondary data, its row selection, and the subsequent odd-frame X-counter timing as separate validation points. [Pinned scanline-0 fixture expectations](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/README.md#sprites-on-scanline-0)

The [odd-frame fetch test](../../tests/SDNES.Core.Tests/Hardware/Ppu/PpuBackgroundTests.cs) checks the final dummy nametable fetch separately from stale sprite selection. Both parities latch `$2002` with ALE at pre-render dot 339. /RD reads the same CIRAM byte eight master transitions later, at pre-render dot 340 on an even frame or scanline 0 dot 0 on an odd frame. The [video-stream test](../../tests/SDNES.Core.Tests/ObservationTests.cs) verifies all four startup offsets. It observes one frame marker at the shortened-frame boundary while /RD is active and the first visible pixel one dot later. [NTSC frame timing](https://www.nesdev.org/wiki/PPU_frame_timing#Even/Odd_Frames)

#### Sprite countdown and fetch experiments

The isolated countdown model gave each output unit separate counting and shifting modes. A dot-339 request arms countdown before the next regular line. A unit already counting continues across visible dots in forced blank. A unit in shift mode holds its pattern while blanked. Even a slot whose output is masked by selection still clocks its countdown. Gating those slots by pixel eligibility left a prior X count armed and failed the directed test. With that gate removed, the dot-338 blanking case drew its first pixel at X=16 and the dot-340 case at X=128. The countdown-only build passed the 212-case standard suite and moved AccuracyCoin **Stale Sprite Shift Regs** from error 3 to error 6 (`$1A` at `$048F`), passing the blanked countdown, staleness and missed-request checks. [Pinned stale sprite checks](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L3006-L3134)

A second build made pre-render fetches qualify stale secondary-OAM entries using the eight low scanline bits (`261 & 255 = 5`). A test preserved a Y=0, tile-1 sprite across forced blank and checked ALE and `/RD` for low and high pattern addresses `$0015` and `$001D`. With X=8 and two opaque bits, it drew at X=8 and 9 on a full frame and X=0 and 9 on a shortened frame. Dot 340 normally arms the dot-339 request. When dot 340 is skipped, the first pixel shifts before the request takes effect. The baseline out-of-range stale-entry test still discarded the stale visible-line-239 tile. AccuracyCoin **Sprites On Scanline 0** returned `$05` at offset 0 with `00 40 40 00` at `$0500–$0503`, the passing composite-PPU result. [Pinned scanline-0 fixture and row calculation](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L15963-L16109) · [Fiskbit's sprite shifter and pre-render research](https://forums.nesdev.org/viewtopic.php?t=26291)

A third build removed the two pattern clears at the sprite slot's first address phase. Each pattern byte is replaced when its own read supplies data. The directed test drew the first of two opaque sprite pixels at X=255, then disabled rendering after dot 257 before the new pattern reads. The remaining pixel appeared at X=0 on the next line. With the replacement fetch allowed to complete, X=0 showed the backdrop. The test distinguishes opening a slot from receiving the replacement plane bytes. At all four offsets, AccuracyCoin **Stale Sprite Shift Regs** returned `$01` at 163,879,440 edges and **Sprites On Scanline 0** returned `$05` at 110,939,440 edges with `00 40 40 00`.

At offset 0 the Advanced Background Evaluation page returned `$01` for **Stale BG Shift Registers** at 205,939,440 edges, including its sprite-X subcase. **BG Serial In** and **ALE + Read** still returned `$0A`. Keep those cases under D34. The final sprite experiment also passed 220 tests with the local commercial validation enabled, including both NROM demonstrations. The optional CPU corpus test was skipped. The combined D33/D35/D36/D37 build passed 228 standard and directed tests with five optional skips. Partially written secondary OAM and other stale-slot conditions remain unqualified.

#### PPUMASK and the background reload strobe

An isolated background experiment varied two mechanisms on top of D33/D35/D36/D37. One delayed the aggregate rendering enable after the settled PPUMASK write. The other let the dot's background reload use the active state from the prior dot as well as its own. The independent **BG Serial In** case ran through the full Advanced Background Evaluation page at offset 0. The isolated menu selection did not produce a verdict within the tested budget. [Pinned fixture and timed mask writes](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L16337-L16410)

| Extra dots before aggregate enable changes | Reload qualified by prior dot | `$0487` at 235,939,440 edges |
|---:|---|---|
| 0 | No or yes | `$0A` |
| 1 | No | `$0A` |
| 1 | Yes | `$01` |
| 2 | No or yes | `$01` |

The preflight trace explains why the prior-dot qualification by itself had no effect. On scanline 1 the immediate renderer resumed at dot 136, one dot before the reload. The pattern high plane shifted to `$001F` at dot 136 and reloaded to `$0000` at dot 137 in both zero-delay runs. Both passing timing choices can skip that reload. The fixture distinguishes them from the current model but does not uniquely determine the PPUMASK delay or which consumers share it.

The directed test used a transparent tile and separate colors for the backdrop and pattern value 2. Blanking background-shifter dot 8 and re-enabling on dot 9 produced seven visible high-plane serial pixels at X=17 through 23. Blanking dot 7 left the reload intact. The [rsemu 0.0.9 implementation](https://docs.rs/rsemu/0.0.9/src/rsemu/dev/ppu/engine.rs.html#1664-1673) also qualifies a reload by the previous dot. TriCNES requests its shift-register load from the pattern-high fetch and separates the mask paths leading to the background shifters and sprite evaluation. These software baselines support treating the reload and the PPUMASK consumers as distinct timing questions. [TriCNES background fetch and shift logic, main inspected 2026-11-28](https://raw.githubusercontent.com/100thCoin/TriCNES/refs/heads/main/Emulator.cs)

The aggregate-delay experiments also moved two established boundaries. Both passing settings changed the directed dot-339 sprite countdown and rendering-time `$2007` write cases. A separate experiment delayed the background shifter enable by one dot. With the previous-dot reload qualification, that build returned `$01` for **BG Serial In** at all four offsets at 160,939,440 edges and passed 231 standard and directed cases with five optional skips. At offset 0 it retained `$01` in **Stale Sprite Shift Regs** and `$05` in **Sprites On Scanline 0**. The local-fixture run passed 235 tests, including both NROM demonstrations, with the optional CPU corpus skipped. The directed tests advance the mask write one dot before the desired shifter-clock change and still observe the seven serial pixels.

At offset 0, the background-only trace distinguished the mask and the shifter. The mask became `$1E` at scanline 1 dot 136 while the high plane stayed at `$001F`. The shifter resumed at dot 137 and advanced to `$003F`, preserving the serial bits. The normal reload at dot 145 left `$3F00` in the high plane. At dot 147 the high plane was `$FC03`, and sprite-zero hit became visible at dot 148. D38 proposes this registered timing for the background shifters. D34 retains qualification of the other PPUMASK consumers and the PPUDATA collision.

### PPUDATA and the background memory port

An isolated AccuracyCoin ALE + Read capture at startup offset 0 triggered on the first `LDA $2007` at $DD85. The CPU address became $2007 at edge 72,198,120. /CS asserted at edge 72,198,129, one transition into scanline 3 dot 223. The trace at the later renderer fetch was as follows.

| Dot | Settled edge | Latched address | AD | ALE | /RD |
|---:|---:|---|---|---:|---:|
| 227 | 72,198,160 | `$2FC7` | `$C7` | 1 | 1 |
| 228 | 72,198,168 | `$2FC7` | `$FF` | 0 | 0 |
| 229 | 72,198,176 | `$0F04` | `$04` | 1 | 1 |
| 230 | 72,198,184 | `$0F04` | `$00` | 0 | 0 |

The earlier page result was error 2. The captured attempt shows the renderer replacing the earlier AD byte with the new low address. It also shows a fine-Y increment affecting the nominal pattern row. The fixture author describes a stable overlap in which the `$FF` attribute data is captured by U2 and the renderer's current high address stays in use. The resulting `$0FFF` read supplies opaque data. The fixture also has a second alignment attempt. The [directed board case](../../tests/SDNES.Core.Tests/Hardware/Ppu/PpuBackgroundTests.cs) reproduces the same low-address difference with known CHR data at `$00FF` and zero at the nominal `$0001`. [Pinned fixture](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L13789-L13883)

The full read-buffer sweep's source models the PPUDATA external sequence from the end of the CPU read, when /CS rises and the PPU's internal read-select falls. Its half-dot reconstruction places ALE near +2 PPU dots and /RD near +4 from that close. In the settled trace, /CS rises at edge 72,198,144 on dot 225, placing those two strobes on dots 227 and 229 for this alignment. The existing P12 baseline qualifies the refill at read opening. Preserve that opening sample for the byte returned to the CPU when evaluating a separate close-driven external refill. Include the dot 0 boundary and both address/data phases in candidate validation. [Pinned read-buffer sweep and strobe reconstruction](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L2477-L2795)

The same fixture was replayed through the public machine API with all four PPU startup offsets. Each run used the Advanced Background Evaluation menu and isolated its ALE + Read entry. Two captures triggered on the fixture's `LDA $2007` opcode addresses, `$DD85` and `$DD9C`. The times below use `dot.phase`, where phase 0 is the settled dot boundary and phases 1–7 count master transitions since that boundary.

| Startup offset | First `$2007` /CS opens → closes, line 3 | Second `$2007` /CS opens → closes, line 4 | Fixture result |
|---:|---|---|---|
| 0 | 223.1 → 225.0 | 224.1 → 226.0 | `$0A` by edge 93,595,734 |
| 2 | 223.7 → 225.6 | 224.7 → 226.6 | `$0A` by edge 88,598,464 |
| 4 | 223.5 → 225.4 | 224.5 → 226.4 | `$0A` by edge 88,598,464 |
| 6 | 223.3 → 225.2 | 224.3 → 226.2 | `$0A` by edge 88,598,464 |

The [headless CLI](../Frontends/FrontendPlan.md#headless-cli) reproduced the offset-6 row with `--ppu-startup-offset 6`. Its captures triggered at edges 68,624,400 and 87,924,984, recorded `$0F04` and `$0F05` for the pattern reads, and reported zero drops. The synthetic CLI tests separately verify all four offsets in the CSV metadata and compare repeated scripts at each offset.

The first attempt read attribute `$FF` at `$2FC7` on dot 228, then drove a fresh low address for `$0F04` and read `$00` on dot 230. The second attempt followed the same attribute read with a fresh low address for `$0F05` and also read `$00`. The CPU access advanced `v` on dot 224 in the first attempt and dot 225 in the second, in both cases before /CS closed. The first read buffer changed from `$24` to `$00` at dot 225. The second began with `$00` in the buffer so there was no value transition to time. A candidate with whole-dot strobes at +2 and +4 from the close would place /RD on dot 229 in the first attempt and dot 230 in the second. The first is the renderer's address phase and the second is its data phase. Use both paths to test the candidate's strobe and increment timing before adoption.

The sweep's answer key scores stable samples only. Use the phase marker and that key when qualifying the digital baseline. The unscored samples include analog-dependent feedback and are outside the initial acceptance boundary. [Pinned sweep comparison](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L2946-L2987)

TriCNES advances PPUDATA read strobes across PPU phases and updates the low latch when read and ALE coincide. RustyNES's dot-level model defers the refill and retains the earlier renderer data byte as the latched low address for the next fetch. RustyNES cites TriCNES for this mechanism, so these implementations provide two digital mappings with shared provenance. For SD-NES, evaluate an explicit PPU-owned overlap strobe and a single U2 capture of the previous settled AD value, then resolve the fetch using the live upper address. Check the relative `v` increment, refill and fetch timing in all four alignments before changing P12. This candidate preserves one physical port and the shared signals. It models the documented stable overlap as a deterministic digital case. Electrical feedback and oscillation are outside the declared boundary. [TriCNES at fb4bba99](https://github.com/100thCoin/TriCNES/blob/fb4bba997c29432599fdf765eda08745d224e135/Emulator.cs#L2533-L2613) · [RustyNES at e4401b7f](https://github.com/doublegate/RustyNES/blob/e4401b7f3c5636b9ff43c7c8f095b45561e602bb/crates/rustynes-ppu/src/ppu.rs#L4543-L4590)

#### Close-driven rendering read experiment

The isolated PPU still returned the opening `$2007` sample. When a qualifying rendering read closed, it scheduled an ALE contribution two dots later and `/RD` four dots later. U2 used the preceding settled AD byte when `/RD` was already active. If `/RD` asserted on the overlap dot, the board first resolved data through the existing latch. It then captured once and resolved the new address using the live upper pins. The PPU loaded the refill from that shared bus at the end of the read phase. The read-driven `v` increment occurred at the next dot boundary. This convention uses the existing ALE, `/RD` and AD connections. The board needs only the previously settled read level and the one-capture guard.

The directed close-at-225 case read CIRAM `$23C7 = $FF` at dot 228 and captured `$FF` at the overlapping ALE and `/RD` on dot 229. With the renderer's live upper address, CHR `$00FF = $80` supplied both the refill and the pattern byte. A second settlement on the same edge kept `$00FF` latched. In the close-at-226 control, the ALE overlap on dot 228 redirected the attribute fetch once to `$23FF`, then the regular pattern address replaced the latch at dot 229. `/RD` on dot 230 paired with the renderer's `$0000 = $A5` read. Both cases kept the low, old buffer byte on the CPU-facing read through close. The isolated Release suite passed 213 cases with five optional skips. At offset 0, **$2007 read w/ rendering** and **DMA + $2007 Read** both returned `$01` in the first isolated build.

The AccuracyCoin **ALE + Read** result at `$0491` was `$01` at all four startup offsets in both the isolated overlap prototype and the refined shared-pin model. The refined model's offset-0 trace read `$2FC7 = $FF` on line 3 dot 228, captured `$FF` into U2 at dot 229 and read `$0FFF = $FF`. The buffer received `$FF` on dot 230, and `v` advanced from `$3C1E` to `$4C1F` at that boundary. An isolated combined build with D33 and D35–D39 passed 232 standard and directed cases with five optional skips. D39 requests owner approval for this P12 timing change.

At offset 0 the refined overlap model returned `$0A` for the full **$2007 Stress Test** by 369,459,440 edges. The phase marker appears at the expected `$0503`. The full buffer matches 169 of 170 scored samples. The mismatch is `$0601 = $00` where the key expects `$02`, the first sprite dummy nametable read. The fixture author places its address sample on dot 257 before the horizontal reload of `v`. [Pinned sweep and ordering evidence](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L2893-L2927) · [Pinned stable-sample key](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L16685-L16708)

A separate directed test staged different nametable bytes at the old and reloaded scroll addresses. The narrow pre-reload prototype kept the first address on ALE at dot 257 and read `$2403 = $A5` at dot 258. The second sprite dummy read used the reloaded scroll and read `$2000 = $5A` at dot 260. The PPU owns the old-address sample and the horizontal copy. The motherboard still settles the same pins. The combined D33/D35–D39 experiment with this extra ordering passed 233 standard and directed cases with five optional skips. A separate warm-reset test passed when resetting just after a qualifying CPU read closed. The read strobes were canceled, the buffer cleared, and `v` and CIRAM retained their pre-reset values.

The refined shared-pin model with the pre-reload sample returned `$01` for **$2007 Stress Test** at all four startup offsets by 369,459,440 edges. Each run matched all 170 scored bytes. This qualifies the fixture's stable digital cases. The combined build reproduced all 64 rows of the earlier D35/D36 mirror-race trace. The dot-257 dummy address precedes the horizontal copy, and the race's observable CIRAM A10 effect in the later background prefetch survives. Both local NROM demonstrations and both local Tetris-format rejection cases also passed in that build. D34 retains qualification of the other PPUMASK consumers.

The tracked baseline passed AccuracyCoin **Suddenly Resize Sprite** at offset 0, with `$01` in `$0489` by 168,579,440 edges.

#### OAM readback after evaluation wraps

The RP2C02G **$2004 Stress Test** returned `$0A` at offset 0 by 366,519,440 edges before the wrap fix. After the fixture's one-byte alignment adjustment, the first descending-OAM sweep differed at 26 bytes under the fixture's comparison rule. The first difference was `$05CE`, with `$FF` from primary OAM where the key expects `$03` from the current secondary OAM address. The differences fall on the even dots after primary OAM wraps. Mesen 2.1.1 also sources the secondary read on a wrapped evaluation with full secondary OAM, while the descending-OAM fixture separately establishes the partially filled case. [Pinned OAM capture and comparison](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L2262-L2408) · [Mesen 2.1.1 evaluation](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp#L934-L957)

The directed board test fills two sprite slots and leaves `$E3` at the next secondary address. After wrap, reads at visible dots 205–208 return `$00 $E3 $00 $E3`. The chip's existing OAM latch supplies those values, and the selected secondary byte stays `$E3`. The change restores the P12 evaluation latch behavior within existing clock and CPU port timing. The tracked Release suite passed 213 tests with five optional skips.

The tracked correction returned `$01` at all four startup offsets by 366,519,440 edges. Each verdict covers both OAM arrangements. All 341 result bytes for the isolated second arrangement at offset 0 also matched under the fixture's alignment comparison rule. Both optional local NROM demonstrations and both Tetris-format rejection cases passed on the tracked correction.

#### Misaligned sprite evaluation

The offset-0 **Misaligned OAM behavior** fixture returned `$12` at `$045A` by 207,399,440 edges after the wrap correction. Error 4 exercises the final copied byte. A rejected Y advances to the next sprite and clears the low address bits. The fourth accepted byte advances the byte address and clears those bits only if the range comparator rejects the byte. Once secondary OAM fills, the next comparison uses the existing diagonal walk. Two directed board tests distinguish a rejected Y at `$01` leading to `$04`, and a copied X byte of `$00` or `$40` leaving the next address at `$05` or `$04`, respectively. [Pinned misaligned cases](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L7650-L7801) · [Mesen 2.1.1 address rules](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp#L974-L1010)

The tracked realignment returned `$01` for the full fixture at all four startup offsets by 207,399,440 edges. The tracked changes pass 216 Release tests with five optional skips.

#### Forced blank and OAM row copy

The tracked build returned `$0A` at `$047B` in AccuracyCoin **OAM Corruption** at offset 0 by 210,339,440 edges. The failing check expects visible-line forced blanking during secondary OAM clear to select a row for a deferred copy. Hardware observations in the fixture distinguish selecting the row from copying it. Re-enabling in vblank leaves the row unchanged until the first eligible render dot. As an implementation reference, Mesen 2.1.1 uses deferred copies in its configurable convention for clear and sprite-fetch windows. Its treatment of the evaluation interval differs from the fixture's reconstruction. [Pinned clear-window and re-enable checks](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L14589-L14667) · [Mesen 2.1.1 row selection and copy](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp#L1195-L1233)

An isolated clear-window experiment samples the last enabled dot's secondary address, retains the selected row through forced blanking and vblank, and copies the row on the first eligible rendering dot. In the directed case the old byte at primary OAM `$20` was preserved through the vblank mask change. It became the byte from row 0 on pre-render dot 0. The adjacent row retained its original byte. D34 retains review of this PPUMASK consumer and qualification across other row-selection windows.

The isolated experiment returned `$01` at all four startup offsets by 210,339,440 edges. It passed 218 standard and directed tests with five optional skips. The fixture recorded row 3 at offset 0 and row 4 at offsets 2, 4 and 6. Its verdict permits row 3, while the author reports rows 4 or 5 on observed hardware. The pass qualifies deferred copy and the vblank boundary under the tested convention. Revisit the row-select phase and evaluation and sprite-fetch windows before adopting a P12 contract change.

#### Pre-render OAM address handoff

The revised clear-window trace selected the secondary address on the first dot affected by the mask. The mask first disabled rendering on visible line 0 dot 9 with startup offset 0 and on dot 10 with offsets 2, 4 and 6. Both dots select row 4 under this convention. Every run copied the row at pre-render dot 0 and returned `$01`, with `$20` in the fixture's calibration byte at `$0050`. This matches one of the fixture's observed hardware outcomes. The four software start offsets do not establish a one-to-one phase map to physical boards. [Clear-window fixture](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L14601-L14639)

The revision-specific erratum distinguishes the guaranteed pre-render handoff on G-family PPUs from mid-frame events whose outcomes depend on the phase of the OAM address transition. The former copies the selected primary row to the retained secondary row and includes all eight primary bytes and the corresponding secondary byte. The source is selected by the current OAMADDR at copy time. An isolated test set OAMADDR to `$13` in vblank. It observed the row from `$10` copy to `$20`, `$20`, `$18` and `$00` after disabling rendering during clear, evaluation between complete sprite slots, the repeated X-byte fetch, and sprite idle respectively. The destination primary byte was unchanged through 260:340 and the copy was visible at 261:0. The directed cases establish the software ordering for these exposures. The independent fixture exercises the clear case. The combined D33/D35–D39 build plus this handoff passed 237 standard and directed tests with five optional skips. [Revision-specific OAM erratum](https://www.nesdev.org/wiki/Errata) · [Secondary address signals](https://www.nesdev.org/wiki/PPU_signals) · [Fiskbit's distinction between automatic and mid-frame handoffs](https://forums.nesdev.org/viewtopic.php?p=284052)

The full handoff prototype repeated the clear fixture at all four offsets by 210,339,440 edges. All four returned `$01` and selected row 4. The combined build retained the passing D37 variant `$05` for **Sprites On Scanline 0** at offset 0 and passed both local NROM demonstrations and both Tetris-format rejection cases. The proposed P12 change uses the existing PPU-owned evaluator and fetch state for the destination, and performs the stable pre-render transfer before the PPU's other work on that dot. The first-affected-dot rule is a digital convention. D34 retains qualification of partial sprite copies, dots where the secondary address changes, and immediate copies or other OAM effects from CPU writes and mid-frame render toggles. The candidate keeps shared reset and the existing CPU and motherboard boundaries.

#### Secondary OAM address through interrupted sprite fetch

At startup offset 0, the tracked model returned `$0A` for **Frozen OAM2 Increment** at 121,819,440 edges and `$12` for **Misaligned OAM2 Address** at 124,759,440 edges. The sprite fetch currently derives the secondary address from the raster position, losing the progress of an interrupted fetch. The documented secondary address increments until its overflow inhibits further clocks. The dot-321 increment normally wraps the address to zero for the idle reads. [PPU secondary address signals](https://www.nesdev.org/wiki/PPU_signals) · [Pinned frozen-address cases](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L13973-L14076) · [Pinned interrupted-fetch case](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L14136-L14209)

The isolated address counter held entry 7 over 18 blanked dots and reached entry 24 after the final fetch increment. The directed $2004 sample then returned its byte at dot 324. Another directed case filled secondary OAM and blanked the end-of-evaluation reset. The first slot's X fetch returned the byte from secondary entry 0 instead of entry 3. Leaving the reset enabled restored the ordinary X fetch. Both independent fixtures still returned their original errors in the prototype. **Misaligned OAM2 Address** recorded `$A3`, the byte at secondary entry 23, where it expects `$06` from entry 24. D34 retains the timing of the $2004 sample relative to the final increment and the mask timing relative to the evaluator reset.

The offset-0 trace separated these errors from the ordinary OAMDATA read path. In **Misaligned OAM2 Address**, the disabling write closed at edge 88,648,344, just before the PPU advanced from 7:267 to 7:268. The address was 6. The current-dot gate suppressed the dot-268 increment. After the dot-321 increment it reached 23. In **Frozen OAM2 Increment**, the enabling write closed at edge 63,433,368, just before advancing from 196:255 to 196:256. The current-dot gate let the dot-256 reset clear the inhibit. Using the preceding dot's render gate for the secondary address's fetch increments and reset strobes addresses both edge conflicts without moving the other PPUMASK consumers. The combined experiment passed both directed blanking placements and the paired inhibited and ordinary reset cases, with 241 passing tests and five optional skips.

With that address gate, **Misaligned OAM2 Address** returned `$01` at offsets 0 and 6 and recorded the expected `$06` in both runs. **Frozen OAM2 Increment** passed at offset 6 but still failed the first timed sprite hit at offset 0. The fixture notes that enabling rendering at the evaluation boundary must also leave the terminal vertical scroll increment suppressed for that dot. An isolated change gave the dot-256 Y strobe the same preceding-dot gate. Directed off-to-on and on-to-off writes verified that `v` follows the preceding render state. The combined suite passed 243 tests with five optional skips. [Frozen-address raster setup](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L14016-L14042)

With both strobe changes, **Frozen OAM2 Increment** returned `$01` by 121,819,440 edges at all four startup offsets. **Misaligned OAM2 Address** returned `$01` by 124,759,440 edges at all four offsets, each with `$06` in `$0050`. The combined build with the tracked OAM wrap and realignment fixes included passed 247 tests with five optional skips. At offset 0 the same combined build returned `$01` on the full **$2004 Stress Test** and **$2007 Stress Test**, at 366,519,440 and 369,459,440 edges respectively. D41 proposes these local P12 changes. The counter and inhibit belong to the PPU and supply the selected secondary address during fetch and idle. Keep the selected address distinct from the sprite unit being loaded and reuse the effective address for D40. Retain the established CPU-port sample in these cases. Qualify concurrent PPUDATA increments at dot 256 separately if they coincide with a mask change.
