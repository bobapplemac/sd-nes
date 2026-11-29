# AccuracyCoin Address $2004 behavior

**The corrected baseline passed 147/147 native AccuracyCoin cases with zero skips.** This qualifies the complete pinned ROM at the default startup alignment. The isolated $2004 path additionally passes at all four startup alignments. Exact coincident strobes and D34 immediate row copies remain unqualified. [Reproduction](#reproduce-the-complete-result-through-the-cli)

The original public baseline is `54fcb02655010b2f675c7319f50f0c0eb76c06df`. The post-optimization, pre-correction development preview is `0ea6e0ca7368faf5d778adeac9c223722b4a72ce`, verified on GitHub `main` after a fast-forward. It passed all 392 Release cases and retained the original complete native 146/147 transcript. [Published preview](https://github.com/bobapplemac/sd-nes/commit/0ea6e0ca7368faf5d778adeac9c223722b4a72ce) · [Optimized performance baseline](../Performance/PostD44Performance.md)

The single pre-correction failure is **PPU Misc. → Address $2004 behavior**. The pinned ROM (`fa5e13463e497626cc3c460662f9d56a08d75603`, SHA-256 `76081AEAFA8E0DF857EB7CACE90A826CB562282AABED3B42123D5B8BD9A9D622`) reported 146/147 with zero skips on both public baselines. Their entire 256-byte result pages matched. The case stored `$2A` at physical CPU WRAM `$045B`. The fixture encodes a failure as `(subtest << 2) | 2`, so `$2A` identifies subtest A, the tenth check. The expected case result for the reference revision G is `$41`. [Pinned test body](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L7804-L8008) · [Author's expectations](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/README.md#address-2004-behavior)

## Observed mismatch

The last subtest uses the `$200B` mirror of `$2003` to set OAMADDR to `$01`. With rendering active it writes `$00` to `$2004`, disables rendering, and reads `$2004`. The expected increment advances the sprite index and clears the byte-within-sprite bits, leaving address `$04`. OAM byte `$04` contains `$8C`. SD-NES advanced OAMADDR from `$01` to `$05`, left physical OAM bytes `$04` and `$05` at `$8C` and `$05`, and returned `$05` on the blanked read. This isolates the mismatch to address selection. The write inhibition and subsequent read both ran as modeled. The trace timestamps label the prior settled raster immediately before CPU chip-select closure, which is the write-latching boundary. [Current port logic](../../src/SDNES.Core/Hardware/Ppu/Rp2C02G.CpuPort.cs)

The isolated ROM case starts from cold power with the default controller configuration. Step 28,589,440 master transitions, tap Left three times and Down twice, and confirm menu bytes `$13 $00 $01 $07` at `$0014`. Each press and release lasts 1,470,000 transitions. Tap A, then poll `$045B` every 500,000 transitions until the final verdict. A direct board trace records the previous settled CPU data and PPU address before the chip-select closes. At startup offset 0 the indexed mirror write closes at edge 144,376,392, the `$2004` write at 144,376,536, and the readback at 144,376,728. The case returns `$2A` by edge 146,229,440. The rendering write closes just after the pre-render boundary in this trace. The fixture's setup comment estimates an earlier pre-render dot.

Startup offsets 2, 4 and 6 independently reproduced the same `$01 → $05` increment and `$05` result. Their rendering write closed at edge 138,658,680 (previous raster `0:1`) and their readback at 138,658,872 (previous raster `0:25`). All three returned `$2A` by edge 140,229,440. These are software reproductions against known fixture expectations. Hardware corroboration comes from the existing independent OAM increment experiments below.

## Pre-correction diagnosis

`WriteOamData` used an ordinary byte `+4` on the rendering path, preserving both low address bits. The expected marker byte was present in primary OAM throughout the test. The failure isolated the OAMADDR counter side effect from D34's unresolved OAM row copies. [PPU port contract](../Hardware/PpuPlan.md)

## Correction scope and evidence

- The pinned AccuracyCoin author targets RP2A03G/RP2C02G. Subtest A explicitly expects a sprite-index step and low-bit clear. Its program places the write near the end of pre-render, nominally dot 321, followed by blanked readback. This is direct CPU-port test evidence for that sequence. The emulator's observed closure just after visible scanline entry is a software timing result. [Subtest A, README](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/README.md#address-2004-behavior) · [Portable test source](https://github.com/100thCoin/AccuracyCoin/blob/fa5e13463e497626cc3c460662f9d56a08d75603/AccuracyCoin.asm#L7981-L8005)
- Fiskbit's hardware sprite-evaluation investigation identifies a full-byte increment and a sprite-index increment that clears the two low bits. This independently supports the counter operation. The follow-up discusses a different increment choice on an evaluator path that treats an unaligned sprite X as Y. The evaluator evidence does not establish which strobe wins when it coincides with a CPU-port write or fetch. [Hardware observations and follow-up](https://forums.nesdev.org/viewtopic.php?t=25552)
- NESdev describes write inhibition and a high-six-bit increment while either rendering path is enabled on visible and pre-render lines. It identifies coincident evaluation behavior as uncertain. Mesen 2.1.1 uses the same rendering window and inhibits the store, but its ordinary byte addition preserves the low bits. The pinned native test distinguishes those results. [NESdev rendering window](https://www.nesdev.org/wiki/PPU_registers#OAMDATA_-_Sprite_RAM_data_($2004_read/write)) · [Mesen 2.1.1 implementation](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp)

The digital contract applies at the existing natural CPU-port write close. During qualified rendering, OAM stores are inhibited, OAMADDR's six-bit sprite index increments modulo 64, and the two byte-index bits clear. Outside that window, the normal masked store and modulo-256 byte increment apply. The current rendering latch, close order, and independently clocked evaluator and fetch paths govern coincidences. Exact combined strobes remain unqualified. This correction concerns the OAMADDR counter. D34 concerns immediate physical OAM row copies and remains open.

## Directed and replay validation

The ROM-independent CPU-port test failed at all four offsets against the published code, with `$25 → $29` where `$28` was expected. The corrected test covers pre-render dot 321, early visible rendering and the visible-to-post-render boundary. It checks all four byte-index values, wrap, independent background and sprite enable, storage inhibition, and ordinary writes and reads during blanking. All 396 Release cases passed with zero skips, including the pinned independent fixtures and commercial NROM frame hashes. [Directed source test](../../tests/SDNES.Core.Tests/Hardware/Ppu/PpuSpriteTests.cs)

The isolated subtest was run against both the published preview and the correction at startup offsets 0, 2, 4 and 6. At each offset the rendering write closed on the same master transition before and after correction. OAMADDR advanced from `$01` to `$04` instead of `$05`, and the later blanked read returned `$8C` instead of `$05`. Physical OAM bytes `$04/$05` retained `$8C/$05`. Each corrected verdict was `$41`, replacing `$2A`. The trace up to the affected write was identical. Later differences follow from the changed address, readback and passing ROM branch.

The standard deterministic replay produced identical snapshot, selected trace, pixel and WAV digests in all four alignments compared with the newly published baseline. This replay exercises the authored workload. The isolated port replay above exercises the intentional behavior change. Comparison transcript SHA-256 is `903511FC606088FBC530C1DB323DE5C4F5C029D664A16BD9427E5D40F3943AC3` for both standard runs. [Replay procedure](../Performance/DemandBasedObservation.md#reproduce-the-equivalence-check)

## Complete native ROM result

The default-alignment native menu run finished at **147/147 with zero skips**. Across the 256-byte result page at physical WRAM `$0400–$04FF`, only `$045B` changed, from `$2A` to `$41`. The first different five-million-transition checkpoint was edge 2,220,059,440, at the same raster and with a different CPU PC. The passing ROM path changes subsequent execution and the time at which the results screen is reached.

| Artifact | Optimized preview SHA-256 | Corrected SHA-256 |
| --- | --- | --- |
| 256-byte result page | `F10A77770479106BF2463DA9FA87B330A5E456AC23EEC639E1553046B45CC0CC` | `124274EFA1417246FE56520954158B0E833417009E37B6793E43EBE2890F0846` |
| Native menu checkpoint transcript | `8F2531F73F29249ADABE8AB448DC15120FE04F50DA558ECB7195C3121EE162A3` | `AAA8F87D94068FF0A7198916E91711979F3996D3741FFA44B8236ED492BE7937` |

## Reproduce the complete result through the CLI

Use a local copy of AccuracyCoin at revision `fa5e13463e497626cc3c460662f9d56a08d75603`. Verify the ROM's SHA-256 is `76081AEAFA8E0DF857EB7CACE90A826CB562282AABED3B42123D5B8BD9A9D622`. Save these commands in a script and substitute the fixture path on the first line. Run the script with `dotnet run -c Release --project src/SDNES.Cli -- --ppu-startup-offset 0 path/to/script.txt`. The Start press spans the same transitions as the direct-board run. The two long steps fit the CLI's signed step count and stop at edge 3,000,059,440. [Pinned fixture source](https://github.com/100thCoin/AccuracyCoin/tree/fa5e13463e497626cc3c460662f9d56a08d75603)

```text
load path/to/AccuracyCoin.nes
power-on
buttons 1 0x08 28589441
buttons 1 0 30059441
step 30059440
step 1500000000
step 1470000000
inspect Wram 0x35 11
inspect Wram 0x400 256
```

The corrected CLI run matched the direct-board result page exactly. WRAM `$0035` indicates the run stopped, `$0037/$0038` are both `$93` (147 total and passed), and `$003F` is zero (no skips).

## Corrected behavioral baseline and throughput

Use `20a17e7e3041ef7eb5c6c52b48eddf1172700741` as the corrected source baseline for differential validation. The owner approved publishing that correction as a development preview. The earlier `0ea6e0ca7368faf5d778adeac9c223722b4a72ce` baseline remains the optimized pre-correction comparison and `54fcb02655010b2f675c7319f50f0c0eb76c06df` remains the original published baseline. Use the result-page and transcript digests above with the pinned fixture and recorded inputs. Owner source and release gates remain open.

Three interleaved Release JIT pairs used the same host, deterministic workload and 2.2 million-transition warmup as the optimized preview. The measured windows were 96 million transitions for board and machine and approximately 72 million for game.

| Scenario | Published transitions/s | Corrected transitions/s | Median change |
| --- | ---: | ---: | ---: |
| Bare motherboard | 19,265,452 | 18,812,559 | −2.35% |
| Headless machine | 16,559,545 | 16,581,987 | +0.14% |
| Game window | 12,948,696 | 13,572,318 | +4.82% |

Headless ranges overlapped and both versions had zero managed collections. The game ranges also overlapped. The first bare-board batch favored the preview in all three pairs. In four additional interleaved board-only pairs of 144 million transitions, the medians were 19,111,552 and 19,070,211 transitions/s (−0.22%). Each version led twice. The repeated measurements show no material throughput regression. [Published benchmark methodology](../Performance/PostD44Performance.md#combined-release-results)
