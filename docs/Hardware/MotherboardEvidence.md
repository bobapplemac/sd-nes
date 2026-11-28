# HW-001 / HW-003 / ARC-005 — P06 motherboard and memory evidence

Revision 0.3 follow-up | NES-CPU-07 / RP2A03G / RP2C02G-0 | P06 planning baseline, deterministic reset and RAM defaults accepted under D10

## Applicability

The CPU-07 photograph and its component-marking analysis identify U5/U6 and give a populated example for U1/U4 (MB8416A-15-SK), U2 (SN74LS373N), U3 (SN74LS139N), and U7/U8 (MN74HC368). Use the published front-loader wiring, chip pinouts and device truth tables for the idealized digital contract. The workbook identifies functional groups and the reset destinations. Physical net equivalence for every production lot is outside the claim. [P03 evidence E01/E01a/E06](../Research/P03EvidenceAudit.md) · [Nintendo Rev. 11/90 workbook, Appendix B and Circuit Board Sections](https://markfixesstuff.com/wp-content/uploads/2026/11/Nintendo-World-Class-Service-Technical-Training-Workbook.pdf)

## Logical pin map for review

Use the package and connector drawings at the source links for full pin numbers. The destinations below describe the intended software wiring at the digital boundary.

| Interface | Proposed wiring and ownership |
|---|---|
| Oscillator | Common master clock into U6 CLK (29) and U5 CLK (18). U6 M2 (31) drives motherboard decode and cartridge M2. Use [P05 clock evidence](../Architecture/ClockEvidence.md) for timing. |
| CPU buses | U6 CPU A0–A15 and R/W are outputs during normal transactions. CPU D0–D7 are bidirectional. U1 WRAM uses A0–A10 and D0–D7. On the CPU side of U5, three CPU address lines select its register, and CPU data and R/W connect to its CPU-facing pins. U3 supplies U5 /CS (13). Cartridge receives A0–A14, R/W, M2 and /ROMSEL and shares CPU data. A15 remains on the motherboard. |
| PPU buses | U5 AD0–AD7 form multiplexed low address and data. U2 takes AD0–AD7 and ALE (U5 pin 39), retaining external PPU A0–A7 as the latch closes. U2 outputs are enabled for the powered model. U5 directly supplies the upper address lines. U5 /RD (24) and /WR (23) drive U4 /OE and /WE, respectively. |
| CIRAM and cartridge | The cartridge receives the PPU's external address, data and strobes. Its board wiring returns CIRAM A10 and /CE, independent of the CPU address decoder. U4 CIRAM takes A0–A9 from the PPU address path and A10 from the cartridge. Initial NROM links PPU /A13 to CIRAM /CE and selects CIRAM A10 according to physical board wiring. Refer to the [NROM scope](CartridgeScope.md). |
| Interrupts | U5 /INT (19) drives U6 /NMI through the board's pulled-up line. Cartridge /IRQ routes to U6 /IRQ on a pulled-up line. APU IRQ sources are internal to U6. P10/P12 define assertion and sampling. Validate the absent external driver cases in P07/P13. |
| Controller ports | U6 OUT0 strobes both controller ports. Each port has its own clock/read enable from U6 and its own inverting tri-state data buffer. Port data and CPU-visible data have opposite polarity. Document the D0, D3 and D4 port lines, unused input levels, buffer drive masks and controller edge behavior in P07/P13. |
| Expansion boundary | Model the stock unconnected expansion condition. Shared nets such as /IRQ, controller signals and the CPU bus retain their normal motherboard paths. There is no expansion attachment API or expansion driver. Confirm tied, pulled and undriven cases per net. |
| Reset | U6 /RST (3) and U5 /RST (22) receive active-low reset. See the reset evidence below. |

Pin and signal references [RP2A03 pinout, rev. 22943](https://www.nesdev.org/w/index.php?title=CPU_pinout&oldid=22943) · [RP2C02 pinout, rev. 21822](https://www.nesdev.org/w/index.php?title=PPU_pinout&oldid=21822) · [NES 72-pin connector](https://www.nesdev.org/wiki/Cartridge_connector#NES) · [NES controller port](https://www.nesdev.org/wiki/Controller_port_pinout) · [Expansion port](https://www.nesdev.org/wiki/NES_expansion_port_pinout)

## CPU decode and memory

For known driven inputs in the documented normal decode, U3 first combines M2 and A15. Its active-low lower-half select enables the second half, which decodes A14 and A13. Use this truth table as the logical equivalent. Outside a valid driven CPU transaction, including the reset hold, keep the three selects high. An undriven M2 remains observable as undriven at the CPU and cartridge pins. Inactive selects are the board model's deterministic idle rule.

| M2 | A15 | A14:A13 | /WRAM CE | PPU /CS | /ROMSEL |
|---|---|---|---|---|---|
| 0 | Any | Any | High | High | High |
| 1 | 1 | Any | High | High | Low |
| 1 | 0 | 00 | Low | High | High |
| 1 | 0 | 01 | High | Low | High |
| 1 | 0 | 10 or 11 | High | High | High |

This decodes four aliases of the 2 KiB WRAM and aliases of the eight PPU registers. The second-half outputs for A14 high have no role in these selections. The 2A03 owns its internal I/O decode and the cartridge owns its board-specific decode. Use the documented front-loader wiring as the logical baseline for U1 /OE low and CPU R/W to U1 /WE. [OpenTendo front-loader CPU-01/02 drawing, WRAM and video RAM](https://github.com/Redherring32/OpenTendo/blob/9645aade339142756c1b812d2582721aa6339141/Schematics/NES-CPU-01_02.pdf) · [NESdev CE Decoder](https://www.nesdev.org/wiki/CE_Decoder) · [TI SN74LS139A, Rev. A, function table](https://www.ti.com/lit/ds/symlink/sn74ls139a.pdf)

Fujitsu MB8416A is asynchronous SRAM with 2,048 physical entries of eight bits. It drives data when /CE and /OE are low and /WE is high. With /CE and /WE low, it receives write data. With /CE high or with outputs disabled outside writes, it contributes no data drive. Complete a valid write once, on the first deassertion of /CE or /WE, using the address and data at the closing boundary before drive is withdrawn. A write without a defined address or value is a diagnostic case under P07/P08. Physical inspection reads the authoritative storage directly. Initialize WRAM and CIRAM to zero on cold power-on and preserve both on warm reset. The fill is a reproducible default supported by implementation practice because physical power-up contents vary. P14 can define a controlled fixture setup for alternate states. [Fujitsu MB8416A manufacturer data, pp. 3-7 onward](https://www.artisantg.com/info/fujitsu_mb8416a_series_datasheet_202242214054.pdf) · [CPU power and reset observations](https://www.nesdev.org/wiki/CPU_power_up_state) · [Nintendulator CPU and PPU power-on source, viewed 2026-11-27](https://github.com/quietust/nintendulator/tree/master/src) · [Mesen 2.1.1 memory reset](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesMemoryManager.cpp)

U2's latch is transparent while ALE is high and retains the address once ALE falls. A logical abstraction must preserve both states, including any observable low-address changes while transparent. U3's approved stateless decoder preserves the select signals and dependencies at sampling boundaries. [TI SN74LS373 Rev. B, description and function table](https://www.ti.com/lit/ds/symlink/sn74ls373.pdf)

The [approved P08 execution baseline](../Architecture/ExecutionBaseline.md) gives U3 a stateless `Evaluate()` and each SRAM one `Step()`. SRAM owns its read drive and pending write window. On closure, it uses its saved address and the still-settled old data before the board resolves new contributions.

## Digital reset and power-on

- **Evidence.** Nintendo's workbook identifies both destinations of the console reset. Mesen 2 and Nintendulator reset both chips, distinguish cold initialization from warm reset, and model boot progress without a physical reset-hold waveform. They differ in CPU reset sequencing. For example, Mesen 2 reads the vector directly and advances startup cycles. Nintendulator executes individual reset reads. P09 specifies the timed bus sequence using CPU evidence and established tests. [Nintendo workbook, Reset Section](https://markfixesstuff.com/wp-content/uploads/2026/11/Nintendo-World-Class-Service-Technical-Training-Workbook.pdf) · [Mesen 2.1.1 console reset](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesConsole.cpp) · [Nintendulator reset source, viewed 2026-11-27](https://github.com/quietust/nintendulator/tree/master/src)
- **Baseline.** A cold power-on initializes the clock grid and memory. A warm reset takes effect at the next CPU-cycle boundary after its timestamp, after any transaction ending at that boundary has committed. In both cases assert U6 and U5 /RST together for one CPU period (24 master transitions), then release both together. Keep the oscillator running and CPU decode inactive during the hold. The PPU presents idle external memory strobes during the hold. Preserve SRAM on warm reset. CPU reset sequencing, PPU register warmup and APU reset effects occur through their component contracts. Apply the clock restart rules in P05.
- **Boundary and review.** One period is the owner-accepted provisional convention, subject to the reset contracts in P09–P12. Host button dwell, CIC handshake duration, oscillator startup and actual inter-pin skew are outside the modeled boundary. Compare component behavior to the CPU reset suite and PPU readiness tests. Revisit the hold if a component contract or fixture exposes a relevant discrepancy. [Blargg CPU reset fixture](https://github.com/christopherpow/nes-test-roms/tree/ee8e6b49277a47746bf2f3fb602f11b2b42b9e38/cpu_reset) · [PPU warmup tests](https://forums.nesdev.org/viewtopic.php?p=31542)

VAL-002/003/007/008 should verify all normal decode combinations, boundary aliases, address latch transparency and retention, independent SRAM selection and drive, controller drive masks, and power-on and manual reset traces. No measurements or tests were run for this draft.
