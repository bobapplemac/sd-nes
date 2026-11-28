# ARC-002 / HW-002 — P05 clock and sampling evidence

Revision 0.3 follow-up | NES-CPU-07 / RP2A03G / RP2C02G-0 | P05 planning baseline, deterministic startup defaults accepted under D10

## Steady-state clock relationships

Use one master-transition index for the two clock edges per period. The nominal NTSC input is approximately 21.47727 MHz. The 2A03 CPU cycle spans 12 master periods (24 transitions). A 2C02 NTSC dot spans four master periods (eight transitions). The rate relationship gives three dot periods per CPU cycle. The phase of a particular dot relative to an M2 edge requires additional evidence. [CPU pinout, rev. 22943](https://www.nesdev.org/w/index.php?title=CPU_pinout&oldid=22943) · [PPU pinout, rev. 21822](https://www.nesdev.org/w/index.php?title=PPU_pinout&oldid=21822) · [Nintendo Rev. 11/90 training workbook, system timing and Appendix B](https://markfixesstuff.com/wp-content/uploads/2026/11/Nintendo-World-Class-Service-Technical-Training-Workbook.pdf)

### Relative edge table for driven M2

The origin below is the rising master edge at which the divider's CPU-core input `phi0` falls during ordinary running. It is a relative reference, independent of the first transition after power or reset.

| Master transition offset | Master edge | CPU-core `phi0` | External `M2` | Basis |
|---:|---|---|---|---|
| 0 | Rising | Falls | Falls | Inferred from the divider and early-rise description below |
| 9 | Falling | Low | Rises | Inferred from the 15-of-24 high interval and the falling-edge early-rise circuit |
| 12 | Rising | Rises | High | Half-period core-input clock and rising-edge divider |
| 24 | Rising | Falls | Falls | Repeats offset 0 in steady state |

Quietust's Oct. 1, 2020 post describes the rising-edge core clock and falling-edge early-M2 path for RP2A03G. Lidnariq identifies the OR of those two divider outputs. With an early rise on one master edge polarity and a 15-transition high interval, M2 must fall on the opposite polarity. Under the OR model that fall is the core-input fall. Offsets 9 and 12 follow from the 15-transition M2 high width and the 12-transition core-input high width. Use this edge-level derivation as the steady-state digital baseline. Quietust's printed 17/24 example concerns the earlier letterless CPU. `phi0` here is the divider output into the core. P08–P12 specify internal latch and bus phases. [Quietust divider analysis](https://forums.nesdev.org/viewtopic.php?p=257158) · [Lidnariq, write timing measurements and divider analysis, Nov. 17–18, 2019](https://forums.nesdev.org/viewtopic.php?p=244126)

## Sampling evidence and limits

| Signal/interface | Usable boundary | Remaining question |
|---|---|---|
| CPU address and R/W | Establish before M2 rises and hold through its high interval in an ordinary driven cycle. Derive /ROMSEL through the motherboard decode. | Exact sub-edge changes before M2 rises and after it falls, plus restart behavior. |
| CPU data | Address validity and data validity have different boundaries. Writes drive valid data during the high interval. Reads need valid data by the sampling boundary at M2 falling. | Exact drive/hold windows, write observation at individual destinations, and load-dependent contention. |
| PPU multiplexed address/data | ALE identifies the low-address interval for the external latch. Keep the latch transparent during ALE high and retain the address when ALE closes. PPU /RD and /WR define memory strobes. | Exact offsets of ALE, /RD and /WR for each transaction type within the dot and behavior across reset. |
| CPU access to PPU registers, /NMI and /IRQ | Retain the physical interface and separate ongoing combinational effects from state sampling. | Register-specific sampling, PPU register races and interrupt polling must be resolved in P08–P12 before those contracts are approved. |

The CPU sampling summary is supported by a cartridge connector reference and a published write-cycle capture. The capture used a particular store loop and the report does not establish a full waveform of the canonical specimen. Do not turn measured propagation delays into extra public master transitions. The PPU latch shape is backed by pin descriptions and the latch component datasheet. [Cartridge connector, signal descriptions](https://www.nesdev.org/wiki/Cartridge_connector#Signal_descriptions) · [Lidnariq, CPU/PPU sampling discussion, April 23, 2023](https://forums.nesdev.org/viewtopic.php?t=24603) · [TI SN74LS373, Rev. B, description and function table](https://www.ti.com/lit/ds/symlink/sn74ls373.pdf)

## Deterministic startup and restart

- **Evidence.** Published NTSC experiments distinguish four CPU/PPU master-period alignments from the three possible dot positions inside a CPU cycle. Mesen 2 can randomize alignment and also provides a fixed offset. Nintendulator runs a fixed dot cadence from reset. These support choosing a deterministic phase. Their offset numbers are expressed in their own scheduling models. [Blargg, CPU–PPU alignment thread](https://forums.nesdev.org/viewtopic.php?p=58523) · [Fiskbit, July 22, 2024](https://forums.nesdev.org/viewtopic.php?p=294894) · [Mesen 2.1.1, NesCpu::Reset](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.cpp) · [Nintendulator, CPU RunCycle and PPU Reset/Run, source viewed 2026-11-27](https://github.com/quietust/nintendulator/tree/master/src)
- **Baseline.** Keep master edges and the CPU divider advancing during a powered reset. On release at a CPU-cycle boundary, M2 first drives low according to phase 0 of the edge table, then rises nine transitions later. Trace the return of drive separately from a driven falling transition. Reset aligns the first PPU dot boundary to the release edge by default. Use deterministic fixture offsets of 0, 2, 4 or 6 master transitions after release to exercise the four documented whole-master-period relationships. The offset shifts the PPU dot grid only. P12 defines what the PPU does at its initial dot boundary. P14 owns any public configuration.
- **Boundary.** M2 is undriven while reset is asserted. The model has no analog resolved voltage for that undriven net. The P06 validity rule keeps motherboard CPU selects inactive during the hold. A fixed first driven phase and explicit fixture offsets represent the digital schedule. They leave oscillator ramp, contact bounce, restart phase distribution and pad skew outside scope. PPU register readiness after release is independently governed by the PPU contract. [CPU pinout](https://www.nesdev.org/w/index.php?title=CPU_pinout&oldid=22943) · [PPU power-up state, rev. 20192](https://www.nesdev.org/w/index.php?title=PPU_power_up_state&oldid=20192)
- **Verification.** VAL-003/008 check reset drive state, first driven phase, repeated M2 offsets and all four fixture alignments. CPU reset bus sequencing and PPU startup behavior use separate tests with cycle and dot expectations. Revisit the defaults if an established fixture exposes a relevant phase or startup discrepancy.

No simulation, ROM execution or hardware measurement was performed for this draft.
