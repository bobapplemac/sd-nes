# Hardware subsystem specification plan
Revision 0.3 | Planning outline, not hardware behavior specification

Every entry below must become an approved implementation contract before production implementation. Reference original behavior by exact source revision/section. Do not rewrite the hardware manual. Specify only the state mapping, interfaces, edge semantics, deviations and tests needed for implementation. Group files where natural; IDs represent coverage, not mandatory file count.

| ID | Subsystem | Required implementation-specific coverage |
|---|---|---|
| HW-001 | Reference motherboard | Selected NES-001 board, pin connections, decoding, mirroring, normal authenticated-operation CPU/PPU reset with CIC abstracted, expansion port excluded, interrupt combining, cartridge and controller wiring; distinction between physical and logical paths |
| HW-002 | Oscillator | Master edge representation, startup and relative phases, derived clock ownership |
| HW-003 | SRAM/ROM | Width, address masking, chip select, enable controls, read/write timing, drive behavior, initialization and physical inspection |
| CPU-001 | CPU core interface/state | 2A03-specific 6502 variant, registers, flags, internal latches, input/output mapping. See the [P09 core contract](CpuCorePlan.md). |
| CPU-002 | ALU | Arithmetic/logic operations, carry/overflow, flag updates, variant differences including decimal behavior |
| CPU-003 | Internal data paths | Latches, address generation, ALU routing and control; documented abstractions |
| CPU-004 | Sequencing | Opcode decode and micro-operations, clock-phase state, shared instruction patterns |
| CPU-005 | Addressing | All bus sequences, crossing boundaries, dummy reads/writes, stack and RMW behavior |
| CPU-006 | Reset/interrupts | IRQ/NMI/reset sequencing, status representation, arbitration, sampling and control flow |
| CPU-007 | Opcode coverage | All 256 opcode values incl. undocumented/jam behavior, sourced timing reference and coverage matrix; do not replicate tables already adequate |
| SOC-001 | 2A03 | Physical pins, CPU/APU/DMA ownership, clock generation and M2 behavior. See the [P10 integration draft](Rp2A03Plan.md). |
| SOC-002 | Integrated I/O | Register decode, partial bus drivers, controller access and interrupt routing |
| SOC-003 | DMA | OAM and DMC transfers, stalls, bus ownership, interactions with CPU and each other |
| APU-001 | Audio architecture | Registers, clock domains, channel state and frame counter/IRQ. See the [P11 audio unit draft](ApuPlan.md). |
| APU-002 | Shared functions | Length counters, envelopes, frame sequencing, update ordering |
| APU-003 | Pulse | Timers, duty, sweep, channel differences |
| APU-004 | Triangle/noise | Linear counter, sequencer, LFSR, modes and output |
| APU-005 | DMC | Sample buffer, shift/output unit, requests, address/length/IRQ, DMA handshake |
| APU-006 | Digital audio | Per-channel outputs and timestamps; adapter owns presentation/mixing approximation |
| PPU-001 | 2C02 | Physical pins and internal state, clock divider, memory interfaces. See the [P12 PPU draft](PpuPlan.md). |
| PPU-002 | Raster | Dot/scanline/frame timing, odd frames, startup and reset |
| PPU-003 | CPU interface | Register side effects, read buffer, bus latch, access interactions |
| PPU-004 | VRAM | Address generation, multiplexed physical interface as applicable, fetch sequences and mirroring |
| PPU-005 | Background | Scroll registers, tile/attribute fetches, shift registers, fine X/Y behavior |
| PPU-006 | Sprite evaluation | OAM/secondary OAM, selection, overflow and fetch timing |
| PPU-007 | Sprite rendering | Shift registers, priority, transparency, sprite zero hit, masking |
| PPU-008 | Palette/pixels | Palette memory/addressing, pixel color selection, grayscale/emphasis, timestamp and visible region |
| PPU-009 | Blanking/NMI | Vblank timing, NMI interactions, race cases and CPU synchronization |
| CART-001 | Cartridge interface | CPU/PPU pin mapping, signals, address lines, mirroring, bus conflicts if applicable |
| CART-002 | Image loading | Headered iNES and NES 2.0, explicit raw construction, validation and metadata-to-hardware configuration. See [cartridge scope](CartridgeScope.md). |
| CART-003 | NROM | Separate physical PRG/CHR devices and wiring for NROM-128 and NROM-256, each with both fixed mirroring configurations |
| CART-004 | Later MMC1 expansion | Nintendo Tetris (USA), SEROM and MMC1. Approve the exact specimen and complete separate board contracts and tests before an expansion release claim. |
| IO-001 | Controllers | Shift register, strobe, serial read, input sampling, two ports and partial bus drive |

## Component contract template
1. Identity, physical revision, status and source register IDs.
2. Scope and ownership: actual chip vs internal functional unit vs logical abstraction.
3. Interface table: name, direction, width, polarity, driver conditions, sample phase, peer, evidence.
4. State table: hardware name, software representation, width, initialization, update condition, inspection method, evidence.
5. Execution: required edge/level behavior, phase relationships, ordering, truth tables or cited trace references; exception cases.
6. Abstractions: what is omitted, equivalence argument, evidence and limitations.
7. Requirements and validation: IDs, input/setup, expected observable behavior, independent oracle, coverage, pass criteria.
8. Dependencies, unresolved questions and implementation packages.

## Cross-component reviews
CPU/APU/DMC/OAM DMA must agree on bus ownership and stalls; PPU/CPU on register interactions and NMI timing; PPU/cartridge on external memory pin behavior and mapper observation; controllers/CPU on partial bus drive; motherboard on reset, address decode and signal routing. No subsystem can declare itself complete while these contracts disagree.
