# PLN-003 — Ordered implementation work packages

This plan is executed only after recorded G0 authorization. Package completion requires the named automated cases, a source walkthrough under VAL-012, and a record of assumptions and limitations. Applicable major hardware source is provisionally validated pending final owner review. A succeeding package may use a provisionally validated interface whose contract and tests suffice.

I01 is complete. I02–I14 are provisionally validated. The standard suite passed 130 tests on SDK 10.0.401, including both OAM halt parities, DMC priority and stop timing, channel output and controller overlap. Continue with I15.

## Foundation and hardware

| ID | Prerequisites | Deliverable and scope | Verification and source walkthrough |
|---|---|---|---|
| I01 | G0 | Create portable `SDNES.Core` on net10.0, separate test project and repository solution. Use only the intentionally selected test packages. Keep all initial tests runnable without ROM files. Build and test instructions name supported commands and dependency versions. | Build both projects and run one discovery test. Inspect project dependencies, license and headless entry. |
| I02 | I01 | Implement simple Boolean signal and packed address containers, CPU and PPU data buses with per-driver masks, stage and resolve, per-bit retention and explicit qualifying low-wins rules. Use P07's state and sampling contract. | Exhaust small truth table cases under VAL-002, run VAL-BUS-001, and trace a released bit back to retained data. |
| I03 | I02 | Implement U1/U4 SRAM, ROM chip storage, U2 transparent latch and U3 decoder. Each memory owns drive and write behavior. Preserve old samples at closure and expose region-local inspection. | VAL-SRAM-001–003 and VAL-BOARD-001. Explain a closing write before re-resolution and one ALE transition from source. |
| I04 | I02/I03 | Implement master transitions, shared reset and construction-time wiring for the motherboard and clock interfaces. Provide a boundary-driven internal fixture with scripted clocks and selected signals. Add device wiring as the corresponding packages deliver each chip. | Master-edge portion of VAL-CLOCK-001, VAL-SRAM-004 and reset pin contract. Trace a natural SRAM close and forced reset deselection. I08/I10 add the actual chip-divider assertions. |
| I05 | I01 | Implement byte registers, status representation, binary ALU and register transfers in CPU core. No board calls from the core. | VAL-CPU-002 and exhaustive ADC/SBC, including the D flag. Trace a carry and overflow from operand to status. |
| I06 | I05 | Implement shared core addressing and timing, official opcode dispatch and read/write/RMW sequences. Keep fetch, bus intent and qualified completion distinct. | Official subset of VAL-CPU-001 and addressing cases. Trace a page crossing and two consecutive RMW writes. |
| I07 | I06 | Implement interrupt capture/polling and entry, reset sequence, remaining opcode values, deterministic unstable operations and JAM recovery. DMA halt indication is supplied by RP2A03G. | VAL-CPU-001/003–007. Trace NMI vector hijack, warm reset and a JAM recovery. |
| I08 | I04/I07 | Implement RP2A03G master divider, clock/data pins, ordinary register decode, distinct internal/external data paths and IRQ/NMI handoff. DMA and APU packages fill their own paths. | CPU phase of VAL-CLOCK-001, core reset on board and directed ordinary $4015 isolation with synthetic APU inputs under VAL-SOC-004. I13/I14 repeat against integrated devices. |
| I09 | I03/I04 | Implement NROM board with physical chips, parsing and explicit construction. Build standard controllers with shared OUT0, port clocks and motherboard inverting buffers. | VAL-CART-001/002 and VAL-IO-001. Trace address mirroring and a controller latch and shift. |
| I10 | I04/I09 | Implement PPU divider, raster, reset warmup, CPU-facing latch and general register semantics. Implement the physical PPU memory port, then PPUCTRL and status transitions through chip pins. | VAL-PPU-001–006, VAL-SRAM-002 and reset trace. Trace an ALE fetch and a status read at vblank. |
| I11 | I10 | Implement background pipeline, palette and visible pixel output using P12 and fetch/scroll tables. Preserve one shared PPU memory port. | VAL-PPU-003/006/007/008 background subset. Trace tile, attribute, low/high fetches and a selected background pixel. |
| I12 | I10/I11 | Implement OAM, secondary evaluation and diagonal overflow, sprite fetch and shifters, composition and sprite-zero hit. Do not batch evaluation at line end. | VAL-PPU-007 and directed overflow, clipping and priority cases. Trace one sprite from evaluator through the palette selector. |
| I13 | I08 | Implement frame counter, pulse units, triangle and noise, IRQ status and digital channel output under P11. Keep register collisions local. | VAL-APU-001–003/005–007/009. Trace pulse duty reload and inhibited readable IRQ status. |
| I14 | I08/I10/I13 | Implement DMC reader and output, OAM DMA and DMC DMA arbitration, repeat reads, stop timing and controller/status conflicts. Integrate interrupt and reset behavior. | VAL-SOC-001–007, VAL-APU-004/008 and DMC/controller integration. Trace competing gets and a stopped transfer through bus selection. |
| I15 | I09/I12/I14 | Integrate full canonical board, qualified headless reset, synthetic NROM programs, clock and memory behavior. Run applicable independent local validation fixtures if available. | VAL-008 and complete hardware-package cases. Record independent evidence, limitations and owner source review status. |

## Host, instruments and release

| ID | Prerequisites | Deliverable and scope | Verification and source walkthrough |
|---|---|---|---|
| I16 | I04/I15 | Implement public controller, cartridge lifecycle, paced and paused operation and ordered boundary input as ARC-005–007. Hardware uses the same edge method for all modes. | VAL-API-001 and VAL-009 determinism. Explain one queued event and pause acknowledgment. |
| I17 | I16 | Implement immutable snapshots, physical reads, selected trace and bounded pixel/audio readers. Produce stable signal names and explicit data-loss status. | VAL-API-002/003. Trace a read of OAM while the PPU is active. |
| I18 | I17 | Implement independent CLI scripted runs, trace export and read-only inspection. Use identical admission and observation API as other views. | VAL-UI-003/004. Compare repeated scripts and exact edge indices. |
| I19 | I17 | Select supported host toolkit and implement game view, palette conversion, digital audio presentation and input forwarding. Platform dependencies stay in the frontend. | VAL-UI-001. Verify predefined raster, input and digital audio fixtures. |
| I20 | I18/I19 | Implement front panel, logic analyzer, hardware explorer, memory inspector and combined workbench. Use reusable in-process views and kernel controls only through the machine API. | VAL-UI-002–004. Check simultaneous clients, overrun reporting and read-only inspection. |
| I21 | I15/I20 | Qualify the initial reference release, build/package instructions, optional NROM demonstration results, licenses and reference coverage. Record release claims, limitations and owner dispositions. | VAL-011/012 and full requirements matrix. Full conformance requires all applicable mandatory results and final owner acceptance. |

Foundation tooling D15 uses a pinned .NET SDK feature band through `global.json` and MSTest for tests. Keep frontend toolkit and release packaging choices at I19/I21. Check the dependency graph by verifying every non-G0 prerequisite precedes its consumer.
