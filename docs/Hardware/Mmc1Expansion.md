# MMC1 development qualification

The mapper package follows the published SD-NES-Libretro NROM revision
`c273b6083f2997947160dfd4d0558e9bf7527587`. Canonical SD-NES begins from
`cc27e0fec5a5e0d4b9e9314719190b3c05817fc8`. The previous NROM pin remains
the hardware reference for that baseline.

- **MMC1-001** models the MMC1B serial register on the cartridge slot.
  The mapper samples the previous settled CPU data on closing M2. Five
  accepted D0 bits assemble low bit first, and the final write address
  selects the destination. A following-cycle D0 write is inhibited.
  D7 clears the serial port and forces fixed-upper PRG mode. The console's
  warm reset leaves the mapper registers alone.
- **MMC1-002** uses the PRG and CHR banks and all four CIRAM page choices.
  NES 2.0 submapper 5 admits the 32 KiB PRG, 16 KiB CHR NES-SEROM class
  used by the prepared Tetris. CPU A14 directly addresses PRG, and CHR and
  CIRAM remain mapper-controlled. The expected local specimen uses an
  MMC1B2. The functional test scope also admits banked submapper 0 SLROM
  configurations with 128 or 256 KiB of PRG ROM, 8–128 KiB of power-of-two
  CHR ROM and no RAM, and SKROM configurations with that ROM geometry and
  8 KiB of explicitly declared nonvolatile PRG RAM. SKROM sees the MMC1B
  RAM-enable register. Serialized save persistence belongs to the host.
- **MMC1-003** requires an explicit NES 2.0 header for mapper 1. The
  legacy 32 KiB header alone cannot identify SEROM versus banked PRG.
  The public NROM-only loader remains available for historical callers.
  The CLI and desktop load supported cartridges through `LoadSupported`.

Hardware evidence comes from the [MMC1 register and write timing record](https://www.nesdev.org/wiki/INES_Mapper_001),
the [Nintendo board pinouts](https://www.nesdev.org/wiki/MMC1_pinout),
the [NES 2.0 submapper descriptions](https://www.nesdev.org/wiki/NES_2.0_submappers#001:_5_Fixed_PRG),
and the [cartridge specimen and payload record](CartridgeScope.md). Cold
power deterministically starts in mode 3 with the serial latch and bank
registers clear. This is the software startup convention. CHR RAM
geometries, other SxROM variants and other MMC1 revisions are outside
this package.

## Windows x64 evidence

`Mmc1BoardTests` exercises serial writes and reset, banked and fixed PRG,
4 KiB and 8 KiB CHR banking, CIRAM selection, SKROM RAM enables, and explicit
header selection. For local commercial playback, set `SDNES_TETRIS_NES2`
to the prepared Tetris image. Its expected SHA-256 is
`ddb876c302cfd4ee19fabff8e3ede0b6801ded70c49980d1682a32d352953082`.
The first nonuniform frame is 11 at transitions 7,147,368–7,801,408. The
little-endian ARGB SHA-256 is
`21bde9c0a6e17625b0d2fffdb7ee36a31a5cd431a4ff0c00f59d7994b026f2b4`.

The fixture-enabled Release suite passed 402 cases with zero skips,
including the existing NROM demonstrations, Blargg, directed AccuracyCoin
and all 2,560,000 CPU vectors. The full native AccuracyCoin menu passed
147/147 with zero skips. Its NROM result-page SHA-256 was
`124274EFA1417246FE56520954158B0E833417009E37B6793E43EBE2890F0846`.
Owner source acceptance remains open.
