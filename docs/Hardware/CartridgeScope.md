# CART-001–004 — Cartridge scope and demonstration fixtures

Revision 0.3 follow-up | Scope approved 2026-11-27 | NROM and controller contract

## Requirements

| ID | Requirement |
|---|---|
| CART-R001 | Initially support NROM-128 and NROM-256 (mapper 0), each with fixed horizontal and fixed vertical nametable mirroring. MMC1 (mapper 1) is a subsequent expansion. |
| CART-R002 | Represent the cartridge as individual ROM components and their logical board wiring. Each chip contains only its physical ROM data. Address mirroring and selection arise from wiring and signal drive. |
| CART-R003 | Accept headered iNES and NES 2.0 images for supported hardware. Parse and validate the container separately from simulated hardware. The loader constructs the specified cartridge and populates the individual ROM components. |
| CART-R004 | Provide explicit cartridge construction from raw PRG-ROM and CHR-ROM contents and a supplied hardware configuration. Both construction paths validate the configuration. Invalid input or unsupported configurations produce clear errors. Automatic identification of headerless images and a ROM-hash-to-hardware lookup database are outside scope. |
| CART-R005 | Identify validation fixtures by header-independent ROM content. Commercial images stay local and outside repository artifacts. Commercial demonstrations supplement independent hardware verification and follow PRJ-R012. |

See [iNES](https://www.nesdev.org/wiki/INES), [NES 2.0 revision 24464](https://www.nesdev.org/w/index.php?title=NES_2.0&oldid=24464), and the hardware references below. P13 defines supported metadata values, storage geometry, and how to handle ambiguous or inconsistent headers without assuming additional hardware. P14 specifies API signatures and lifecycle. In particular, the later MMC1 plan must resolve underspecified mapper-1 iNES input before accepting it. The explicit construction path can name the board directly.

## Verified demonstration metadata

Hardware describes the cited North American specimen or specimens. ROM catalog names identify content. PCB revision, package labels, and ROM revision are distinct fields.

| Demonstration | North American board and ROM markings | PRG / CHR | Nametable wiring |
|---|---|---|---|
| Donkey Kong (World) (Rev 1), first | NES-DK-USA, Revision A. NES-NROM-128-01, mapper 0. HVC-DK-1 PRG and HVC-DK-0 CHR. | 16 / 8 KiB | Fixed horizontal mirroring (A A / B B), CIRAM A10 from PPU A11. |
| Super Mario Bros. (World), primary | NES-SM-USA. NES-NROM-256-03 and -04 specimens, mapper 0. HVC-SM-0 PRG and HVC-SM-0 CHR. | 32 / 8 KiB | Fixed vertical mirroring (A B / A B), CIRAM A10 from PPU A10. |
| Tetris (USA), Nintendo, later | NES-EI-USA. NES-SEROM-04 with MMC1B2 documented by NesCartDB. NES Directory also records NES-SEROM-03 with MMC1B1 and the same ROM contents. NES-EI-0 PRG and NES-EI-0 CHR. | 32 / 16 KiB | Mapper-controlled CIRAM A10. SEROM has fixed PRG wiring (CPU A14 to PRG A14) and falls under mapper 1, NES 2.0 submapper 5. |

The catalog fields differ in terminology. NesCartDB's specimen records call Donkey Kong horizontal and Super Mario Bros. vertical. NES Directory labels the same matching specimens vertical and horizontal respectively. These labels are consistent with the opposite naming conventions for physical nametable arrangement and mirrored axis described by NESdev. The table uses the mirrored-axis convention and specifies the address line and address-order page pattern to remove ambiguity. A matching payload checksum establishes content identity. Validate header-derived wiring separately. [Donkey Kong specimen](https://nescartdb.com/profile/view/1091/donkey-kong) · [Super Mario Bros. specimens -03](https://nescartdb.com/profile/view/1/super-mario-bros) and [-04](https://nescartdb.com/profile/view/836/super-mario-bros) · [Nintendo Tetris specimen](https://nescartdb.com/profile/view/172/tetris) · [NROM solder pads](https://www.nesdev.org/wiki/NROM#Solder_pad_config) · [SEROM pinout](https://www.nesdev.org/wiki/MMC1_pinout#SEROM,_SHROM,_SH1ROM) · [Fixed PRG submapper](https://www.nesdev.org/wiki/NES_2.0_submappers#001:_5_Fixed_PRG)

### Header-independent checksums

The content stream is exactly PRG-ROM bytes followed by CHR-ROM bytes, excluding container metadata and any trainer or trailing bytes. Use the published payload SHA-1 as the fixture identity for these demonstrations. CRC32 is a cross-check and the two chip CRCs identify the component payloads. These hashes do not select hardware at runtime.

| Fixture | Payload bytes | PRG CRC32 | CHR CRC32 | Combined CRC32 | Combined SHA-1 |
|---|---:|---|---|---|---|
| Donkey Kong (World) (Rev 1) | 24,576 | `F56A5B10` | `A21D7C2E` | `6F97C721` | `D222DBBA5BD3716BBF62CA91167C6A9D15C60065` |
| Super Mario Bros. (World) | 40,960 | `5CF548D3` | `867B51AD` | `D445F698` | `FACEE9C577A5262DBE33AC4930BB0B58C8C037F7` |
| Tetris (USA) | 49,152 | `943DFBBE` | `251AF21C` | `1394F57E` | `FD9079CB5E8479EB06D93C2AE5175BFCE871746A` |

The chip sizes and CRCs agree across the NesCartDB specimen records and NES Directory checksum tables. Fiskbit's separate FamicomBox dump report matches the Donkey Kong World Rev 1 payload. Additional published payload results match the Super Mario Bros. and Nintendo Tetris catalog hashes. [NES Directory Donkey Kong](https://nesdir.github.io/6F97C721_USA.html) · [NES Directory Super Mario Bros.](https://nesdir.github.io/D445F698_USA.html) · [NES Directory Tetris](https://nesdir.github.io/1394F57E_USA.html) · [Donkey Kong dump report, 2022-03-10](https://forums.nesdev.org/viewtopic.php?t=23691) · [Super Mario Bros. payload comparison](https://github.com/mstan/SuperMarioBrosNESRecomp#quick-start) · [Tetris payload comparison](https://github.com/benj-edwards/NESCoopMods)

### Verified local containers

Inspected locally on 2026-11-27. Each row lists both accepted whole-file CRC32 values. The PRG slices match byte for byte between the two containers in each row, as do the CHR slices. Each chip CRC32 and combined CRC32 and SHA-1 matches the table above.

| Local pair | File size each | iNES CRC32 and header metadata | NES 2.0 CRC32 and header metadata |
|---|---:|---|---|
| Donkey Kong (World) (Rev 1) | 24,592 bytes | `E40B593B`. Mapper 0, 16 KiB PRG, 8 KiB CHR, fixed horizontal mirroring. The local legacy filename says Rev A. | `053014FF`. Mapper 0, submapper 0, same ROM sizes and mirroring, multiple-region timing, standard controllers. |
| Super Mario Bros. (World) | 40,976 bytes | `3337EC46`. Mapper 0, 32 KiB PRG, 8 KiB CHR, fixed vertical mirroring. | `393A432F`. Mapper 0, submapper 0, same ROM sizes and mirroring, multiple-region timing, standard controllers. |
| Nintendo's Tetris (USA) | 49,168 bytes | `6D72C53A`. Mapper 1, 32 KiB PRG, 16 KiB CHR. The header has no submapper field or fixed-PRG board identifier. | `D16EA396`. Mapper 1, submapper 5, same ROM sizes, NTSC timing, standard controllers. SEROM controls mirroring. |

All six contain a 16-byte header, followed immediately by PRG-ROM then CHR-ROM. The files declare a standard console and have clear trainer, battery and four-screen flags. There are no trailing bytes. All three NES 2.0 headers declare zero PRG/CHR RAM and NVRAM. A zero legacy PRG-RAM byte does not independently identify the physical RAM configuration. For the supported NROM configurations, use board geometry and flags and allocate no extra RAM. A multiple-region timing declaration includes the canonical NTSC configuration. [iNES format](https://www.nesdev.org/wiki/INES) · [NES 2.0 format](https://www.nesdev.org/wiki/NES_2.0)

Detect the format from the header's magic and format bits. Directory names, filenames and checksums are fixture metadata. Equivalent supported headers must construct equivalent logical wiring and identical contents in the separate ROM chips. The two NROM pairs meet this criterion. Legacy Tetris has identical chip contents but does not establish board equivalence through the header alone. Before MMC1 support, both Tetris files are unsupported. For the subsequent expansion, use explicit SEROM construction with the legacy payload unless an unambiguous legacy configuration policy is approved. The NES 2.0 submapper identifies the fixed-PRG board class. The content hash never supplies missing board metadata. [NES 2.0 fixed-PRG submapper](https://www.nesdev.org/wiki/NES_2.0_submappers#001:_5_Fixed_PRG)

Git excludes all six files through the root `/roms/` rule, and no paths under `roms/` were tracked at verification. Keep these fixtures optional and local. See [optional integration fixtures](../Validation/ValidationStrategy.md#optional-local-commercial-fixtures) for acceptance.

## Follow-up and verification

- Use the four combinations and directed cases below. The two initial games cover two combinations.
- Before the later MMC1 expansion, take the exact reference specimen and supported MMC1 revision set to the owner. NES-SEROM-04 / MMC1B2 is the best documented starting specimen for Tetris. Define the MMC1 and board contracts and independently verify CHR banking, fixed PRG wiring and nametable control before claiming support.

## NROM board wiring

| Path | Wiring and drive |
|---|---|
| PRG-ROM | A0–A13 connect to CPU A0–A13. On NROM-256 also connect A14. Each chip has one byte per physical address. /ROMSEL enables the chip on both selected reads and writes. Drive all eight lines when enabled, otherwise release. An enabled CPU write can contend under the D11 low-dominant rule and leaves ROM unchanged. |
| CHR-ROM | A0–A12 connect to the corresponding settled PPU logical address lines, including the low bits held by U2. Select pattern space with A13 low and enable output only during PPU /RD. Release on /WR and leave storage immutable. |
| CIRAM | The board routes the cartridge connector's inverted PPU A13 to /CIRAM CE and ties CIRAM A10 to PPU A11 for horizontal or A10 for vertical mirroring. The PPU selects internal palette RAM for palette operations. A palette read can still refill the buffer through the underlying nametable read. |
| Unconnected functions | The board contributes no PRG RAM, CHR RAM, IRQ, cartridge audio or expansion functionality. Leave unconnected data sources released. |

[Nintendo NROM board and solder pads](https://www.nesdev.org/wiki/NROM) · [Example physical board wiring](https://raw.githubusercontent.com/schenkzoola/NES/main/Cartridges/NES/NES-NROM-128-03/NES-NROM-128-03.pdf) · [Cartridge pinout](https://www.nesdev.org/wiki/Cartridge_connector) · [Approved bus resolution](../Architecture/SignalResolution.md)

## Supported image subset and errors

Check the 16-byte header and magic first. Decode NES 2.0 when byte 7 bits 3–2 equal binary 10. Otherwise accept unambiguous iNES 1.0 with zero format bits and clean reserved bytes. Reject ambiguous archaic headers rather than silently masking contaminated mapper bits. Decode sizes with checked arithmetic before allocating, including NES 2.0 exponent/multiplier sizes. Require exactly header plus 16/32 KiB PRG and 8 KiB CHR. Allow mapper 0, NES 2.0 submapper 0, standard console, NTSC or explicitly multi-region timing, and default or standard controllers. Require fixed mirroring, no trainer, battery, four-screen or extra RAM/ROM features. For iNES accept the unspecified zero PRG-RAM byte for NROM with no battery. Reject a nonzero declaration or unsupported extension rather than allocating guessed memory.

Separate malformed data (bad magic, inconsistent length or invalid sizes/fields) from a valid but unsupported hardware or header variant. Provide the field and reason. The loader validates metadata before constructing a board and copies each payload to its own immutable backing store. Explicit construction names NROM variant and mirroring, checks both lengths and copies input bytes. Compute optional fixture identity over PRG followed by CHR outside hardware selection. [iNES header](https://www.nesdev.org/wiki/INES) · [NES 2.0 header](https://www.nesdev.org/w/index.php?title=NES_2.0&oldid=24464)

The span and stream loaders identify the truncated header, PRG-ROM or CHR-ROM with the same message. Both report surplus bytes after CHR-ROM and identify which chip's size exceeds the supported range. For legacy headers, byte 7's format marker and the reserved bytes 10–15 have separate diagnostics.

NES 2.0 byte 15 uses seven bits for the default expansion-device code. Only $00 and $01 are accepted for the reference configuration. For example, an image declaring $41 reports an unsupported device, and a set D7 reports a malformed field. This distinction affects error reporting. [NES 2.0 default expansion-device field](https://www.nesdev.org/wiki/NES_2.0#Default_Expansion_Device)

## Standard controllers

One digital 4021 model per connected pad owns its parallel inputs and serial register. OUT0 high selects parallel load and makes the first bit reflect A. Falling OUT0 latches the current buttons. Serial order is A, B, Select, Start, Up, Down, Left, Right. CPU-visible pressed is 1 after motherboard inversion. The pad's raw data is active low. Shift on the rising controller clock when OUT0 is low, filling the far end with raw 0 so serial reads after eight buttons return 1 at the CPU. $4016 and $4017 separately assert their port clocks/read enables low. The buffer publishes the current bit before CPU sampling and releases after the access. Consecutive assertions with no intervening release are one clock, including P10 DMA behavior. In the standard unexpanded board configuration buffer D0–D4 drive with unused inputs CPU-visible zero. D5–D7 are supplied by external retention. An absent pad on a read produces the board pull result of zero on D0. Host inputs select button states at defined emulated edges. Opposite directions are representable at the digital interface. [Nintendo training workbook, controller circuit](https://markfixesstuff.com/wp-content/uploads/2026/11/Nintendo-World-Class-Service-Technical-Training-Workbook.pdf) · [Standard controller](https://www.nesdev.org/wiki/Standard_controller) · [Controller read and buffer behavior](https://www.nesdev.org/wiki/Controller_Reading)

## Directed validation

| Case | Expected result |
|---|---|
| VAL-CART-001 | Cross two sizes with two wirings. Put different sentinels at each physical ROM boundary. Check PRG A14 mirroring or selection, CHR read release, and each of the four nametable addresses mapping to the expected two CIRAM pages. Verify simultaneous ROM and CPU output on a selected PRG write, conflict mask and original ROM data. |
| VAL-CART-002 | Wrap identical synthetic chip bytes as iNES and NES 2.0, then construct explicitly. Expect equivalent pin traces and exact chip bytes. Boot each construction for all four size and mirroring combinations. Compare pin edges and masks while the program reads PRG boundary sentinels and stores them in WRAM. Reject bad magic, truncation, arithmetic overflow, trailing data, unsupported mapper/submapper and unsupported flags. Exercise short reads through a non-seekable stream and check byte-specific errors. |
| VAL-IO-001 | With A and Right pressed, hold OUT0 high, read repeated A, then latch low and read ten times. Expect CPU-visible bit sequence 1,0,0,0,0,0,0,1,1,1. Preserve upper retained bits, advance only the selected port and verify one shift after contiguous active-low selection. Repeat absent and attached cases. |

VAL-SOC-005 adds DMC conflict coverage to the controller truth table. VAL-007/011 local commercial checks remain opt-in.
