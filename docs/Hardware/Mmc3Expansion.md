# MMC3 development qualification

The cartridge accepts unambiguous NES 2.0 mapper 4 board metadata. Submapper
0 requests the normal zero-latch IRQ behavior. Submapper 4 requests the
alternate behavior. Chip maker or revision cannot be recovered from the
ROM payload. This code follows the header rather than a title or hash
table. The [NES 2.0 submapper allocation](https://www.nesdev.org/wiki/Submapper#004:_MMC3)
and [MMC3 pin and IRQ behavior](https://www.nesdev.org/wiki/INES_Mapper_004#IRQ_Specifics)
describe the modeled distinction.

| Board wiring | PRG RAM | Pattern memory |
| --- | --- | --- |
| TLROM | None | 8–256 KiB power-of-two CHR ROM |
| TSROM | 8 KiB volatile | 8–256 KiB power-of-two CHR ROM |
| TKROM | 8 KiB battery-backed | 8–256 KiB power-of-two CHR ROM |
| TGROM | None | 8 KiB volatile CHR RAM |

PRG ROM is 128, 256, or 512 KiB. Mapped mirroring changes CIRAM A10. PRG
RAM honors enable and write protect. The reference stores battery RAM
in the machine for the life of the powered cartridge. Deterministic cold
power uses zeroed bank registers and disabled PRG RAM. Console warm
reset does not reset the mapper registers or RAM.

A rising PPU A12 clocks the counter after three falling M2 edges with
A12 low. The board samples M2 before publishing concurrent PPU address
changes and presents the latched active-low IRQ to the CPU. A12 is driven
during blanking and the visible-line idle dot. At blanking the upper
pins follow the current VRAM address, including after a $2006 write.
The model uses actual pin activity for both rendering and manual clocks.
The unusual repeated-$C001 behavior documented by the tests is omitted.
Legacy mapper 4, MMC6, MC-ACC, hardwired and four-screen boards, other
submappers, and wider CHR RAM wiring are outside this package.

## Local specimens

The owner-supplied image identities below refer to the payload after its
16-byte header. Both images declare submapper 0.

| Image | Payload CRC-32 | Board evidence | First nonuniform frame at offset 0 |
| --- | --- | --- | --- |
| Super Mario Bros. 3 USA Rev 1 | `2e6301ed` | [TSROM-07 with Sharp MMC3B](https://nescartdb.com/profile/view/4527/super-mario-bros-3), [same payload with NEC MMC3B](https://nescartdb.com/profile/view/2877/super-mario-bros-3) | 11, edges 7,147,384–7,801,424, ARGB SHA-256 `91d728b5ff3570b79e0b6b79d5ecf86157bebcff9acffd3371020d6b7df4492f` |
| Kirby’s Adventure USA Rev 1 | `5ed6f221` | [TKROM-10 with MMC3C](https://nescartdb.com/profile/view/170/kirbys-adventure) | 7, edges 4,288,440–4,942,480, ARGB SHA-256 `2f725824fb1fef721d0bfe21943b2bf15d40b6dc473307b0c043ef5d40fcfcb6` |

## Independent fixtures

The six single Blargg `mmc3_test_2` programs test manual counter
clocking, IRQ status, A12 gating, scanline timing, and both zero-latch
revisions. Files are checked against their original SHA-256 digests.
The test harness repeats the four legacy PRG banks in a NES 2.0 TSROM
image and places a reset stub into erased space to select the initial
PRG bank and enable RAM using ordinary CPU stores. The setting selects
the alternate submapper for the alternate test. The test programs and
their assertions are otherwise unchanged. Fixture files are local.
[Blargg test archive revision](https://github.com/christopherpow/nes-test-roms/tree/97720008e51db15dd281a2a1e64d4c65cf1bca4c/mmc3_test_2)

Holy Mapperel v0.02 tests the TLROM and TGROM geometries, including CHR
ROM address pins, CHR RAM writes and IRQ continuity. Its two MMC1 cases
cover SLROM and SKROM address and RAM checks. Tests read the published
result variables from WRAM and check the fixture hashes. The zlib-licensed
release archive SHA-256 is
`70f85671e21f293599baebb662faeb06a4c04e9c9ceb283d96d4197f09e4ce7a`.
[Holy Mapperel v0.02](https://github.com/pinobatch/holy-mapperel/releases/tag/v0.02)

Set `SDNES_MMC3_ROMS`, `SDNES_MMC3_TEST_2` and `SDNES_HOLY_MAPPEREL` to
the directories containing the prepared local game images, the six
original Blargg singles, and Holy Mapperel's `testroms` directory. Run
the core tests in Release. The test data lists the exact ROM digests.

Windows x64 Release passed all 18 mapper cases. An initial full run passed
419 cases and overflowed a paced observer queue under concurrent load.
The observer test passed independently on the final build. The desktop
built without warnings. The canonical NROM differential against its
historical revision matched all 588 checkpoints.
