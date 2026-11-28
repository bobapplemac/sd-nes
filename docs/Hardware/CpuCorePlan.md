# CPU-001–007 — P09 CPU core contract draft

Revision 0.3 follow-up | RP2A03G | Core contract and validation inputs for P10 and P17 under D12

## State and 2A03 interface

The CPU core belongs to the RP2A03G. It presents a 16-bit address, read/write intent and 8-bit write data to the SoC. It consumes the sampled read byte and interrupt/reset inputs at the defined boundaries. The 2A03 owns physical pins, M2, external data-bus ownership, DMA and internal I/O. The core advances a pending micro-operation only on its qualified completion. P10 specifies the halt/arbitration handshake. In particular, a repeated external read during a halt may have external side effects while the core's instruction state remains held. [2A03 reference, rev. 24459](https://www.nesdev.org/w/index.php?title=2A03&oldid=24459) · [NES DMA behavior](https://www.nesdev.org/wiki/DMA)

| State | Proposed mapping and update boundary |
|---|---|
| A, X, Y, SP | One byte each. Stack addresses use page $01 and the current SP. Apply wrap on SP changes. |
| PC | One 16-bit value. Derive its high and low bytes when the path presents either one. Operand and instruction reads, branches and vector fetches update PC at their respective micro-operations. |
| P | One byte containing N, V, D, I, Z and C at their documented bit positions. Derive bit 5 as 1 for the saved byte. Derive B from the push cause, 1 for PHP/BRK and 0 for IRQ/NMI. PLP and RTI ignore bits 4 and 5. D is stored and can be read back. ADC/SBC perform binary arithmetic for both D values. |
| Instruction and sequence | An 8-bit instruction register and a named step within the active instruction, interrupt, reset or jam sequence. Fetch captures the instruction at the completed read. Decoding selects ordinary sequence logic from the byte. |
| Operand and address paths | Retain only values needed across cycles, such as an operand byte, an address under construction, or the original memory value during a read-modify-write. Expose named intermediate address and ALU results when they affect the observed micro-operation. Derive offsets and carries from their authoritative source values. |
| Interrupt latches | Keep pending NMI edge state distinct from IRQ level and the accepted interrupt cause. See the separate interrupt and reset sequence contracts. |

Sources for the programmer-visible state and instruction semantics [MOS Technology programming manual, Jan. 1976, instruction descriptions](https://www.bitsavers.org/components/mosTechnology/6500-50A_MCS6500pgmManJan76.pdf) · [NESdev CPU register and status summary](https://www.nesdev.org/wiki/CPU_ALL#Status_flag_behavior) · [NES instruction reference](https://www.nesdev.org/wiki/Instruction_reference) · [P09 reset sequence](CpuResetSequence.md)

## Bus sequences and opcode coverage

Use a direct opcode dispatch with shared, named addressing and operation sequences where the visible bus activity is the same. Distinguish read, write and read-modify-write paths. Decode all 256 values from the published opcode matrix by byte, preserving undocumented operand reads and timings. The official 6502 manual supplies the documented operation descriptions subject to 2A03 differences. The NESdev addressing and interrupt references supply bus order and exceptions. Fixtures verify the chosen mapping. [All 256 opcodes](https://www.nesdev.org/wiki/CPU_unofficial_opcodes#Arrangement) · [Addressing modes, rev. 1274](https://www.nesdev.org/w/index.php?title=CPU_addressing_modes&oldid=1274) · [CPU interrupts](https://www.nesdev.org/wiki/Interrupts) · [Pinned NES single-instruction fixtures](https://github.com/SingleStepTests/65x02/tree/2f6980a2d95757486c7bee24355c360e40e2a224/nes6502)

Share register transfers, arithmetic and flag updates when their behavior is common. Keep each address path's timing visible and preserve separate bus sequences where the accesses differ. Preparing a read or write sets the core's next-cycle intent. The RP2A03G owns pin drive and qualifies completion. Illustrative names in the [P20 source review](../Planning/SourceDesignReview.md#shared-cpu-instruction-machinery) distinguish these three operations.

- For indexed reads, the uncorrected address is used during the access that detects a page crossing. Crossing adds the corrected read. Indexed stores preserve the intermediate read even without a crossing. Zero-page indexing and pointers wrap at a byte boundary.
- Memory read-modify-write sequences read, drive the unmodified value on a write, then drive the modified value on a separate write. Accumulator variants operate on A and their instruction sequence still has its documented bus cycles.
- Explicitly model addressing quirks such as JMP indirect's high-byte read wrapping within the pointer's page. Branches preserve taken and page-crossing reads. Stack pushes and pulls participate in normal bus activity.
- Prefetch, discarded reads and vector reads remain ordinary bus transactions, including any target-side effects. Bind interrupt polling to the instruction-specific sequence below.

## Interrupt capture, polling and entry

Treat /NMI as a falling-edge input and /IRQ as a low-level input. Capture at the end of the core's second half-cycle from the settled input. An observed NMI transition stays pending until consumed by vector selection or cleared by reset. A captured IRQ level is available in the following first half-cycle. Keep a successful instruction poll latched through completion. For most instructions the poll uses the inputs captured in the preceding cycle and occurs before the final CPU cycle. CLI, SEI and PLP use the old I value. RTI uses the restored I value. A branch polls before its operand read and again before the high-byte fixup cycle if taken across a page. A successful first poll survives the second poll even if the IRQ level has since released. The exact DMA interaction with capture and qualified core advancement belongs to P10. [NESdev CPU interrupts](https://www.nesdev.org/wiki/Interrupts) · [Visual6502 interrupt timing](https://www.nesdev.org/wiki/Visual6502wiki/6502_Timing_of_Interrupt_Handling)

| Entry cycle | BRK | IRQ or NMI |
|---:|---|---|
| 1 | Fetch BRK and increment PC. | Discard the fetch at the next PC and hold PC. |
| 2 | Read the padding byte and increment PC. | Discard a second read at the same PC. |
| 3–4 | Push PC high then low. | Push the interrupted PC high then low. |
| 5 | Push P with B set. | Push P with B clear. |
| 6–7 | Read vector low then high and set PC. | Read vector low then high and set PC. |

Select one vector after cycle 4 for both vector reads. Pending NMI takes priority over IRQ and can substitute $FFFA/$FFFB during early IRQ or BRK entry without changing the stacked PC or B. Otherwise use $FFFE/$FFFF for IRQ or BRK. A later NMI is held for subsequent polling. Push the pre-entry flags and set I before handler execution. Shared reset supersedes the active sequence and follows the separate reset bus contract. [Visual6502 interrupt hijacking](https://www.nesdev.org/wiki/Visual6502wiki/6502_Interrupt_Hijacking) · [CPU reset sequence](CpuResetSequence.md)

## Undocumented and unstable operations

| Case | Deterministic digital contract and evidence limit |
|---|---|
| JAM ($02/$12/$22/$32/$42/$52/$62/$72/$92/$B2/$D2/$F2) | Fetch the opcode, read the next PC, then read $FFFF, $FFFE twice, and $FFFF on subsequent core cycles. Hold PC at the byte after the opcode and keep the core in JAM until reset. Reads have ordinary bus behavior. IRQ/NMI do not exit JAM. The SoC timebase and other chips continue. This uses the corrected NES single-step sequence as a digital baseline and the Visual6502 analysis for reset-only exit. |
| $8B (ANE) and $AB (LXA/ATX) | Both fetch the immediate byte. ANE writes `(A \| $EE) & X & immediate` to A. LXA writes `(A \| $EE) & immediate` to A and X. Update N and Z from the result and preserve other stored flags. Use the pinned fixture's fixed $EE convention. Mesen 2.1.1 uses $EE for ANE and loads the immediate directly for ATX. Record the differing ATX choice as implementation practice and the chosen result as a digital convention for analog-sensitive bits. |
| $93/$9B/$9C/$9E/$9F (SHA/TAS/SHY/SHX) | Preserve the intermediate indexed read. For an uninterrupted store, write the source ANDed with the incremented base high byte. On a page crossing use that masked value as the write address high byte. Source is A AND X for SHA/TAS, Y for SHY, X for SHX. TAS also loads SP with A AND X. For a halt at the intermediate read, take the documented Mesen 2.1.1 baseline of dropping the mask on the written value while keeping the crossing address rule. P10 carries the halt indication across the repeated read and qualifies the combined behavior against the DMA-sensitive fixture. AccuracyCoin documents alternate SHA/TAS crossing results. |

[Pinned NES fixtures](https://github.com/SingleStepTests/65x02/tree/2f6980a2d95757486c7bee24355c360e40e2a224/nes6502) · [Independent audit of the pinned data](https://6502.dbhq.uk/journal/2026-09-30-checking-the-ground/#what-the-data-confirmed) · [Visual6502 timing states](https://www.nesdev.org/wiki/Visual6502wiki/6502_Timing_States) · [Mesen 2.1.1 ANE, ATX and SyaSxaAxa](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.h#L656-L750) · [AccuracyCoin unofficial instructions and success codes](https://github.com/100thCoin/AccuracyCoin#success-codes)

## Initial verification cases

| Case | Expected observation |
|---|---|
| LDA absolute,X, base $12FF and X = 1 | After opcode and operand reads, read $1200 before $1300. A receives the byte read at $1300. |
| STA absolute,X, base $1234 and X = 1 | After opcode and operand reads, read $1235 and then write A to $1235. |
| ASL zero page, initial data $81 | At the effective address read $81, write $81, then write $02. C is set and N and Z are clear. |
| JMP ($12FF) | Read the low target byte from $12FF and the high target byte from $1200. |
| Taken BNE at $80FD with operand $02 | After opcode and operand reads, read $80FF and $8001 before fetching at $8101. |
| ADC $01 with A = $7F, C clear | Both D settings give A = $80, V and N set, C and Z clear. D retains its starting value. |
| PLP pulling $FF | Restore all six stored flags. Have an NMI push the status and verify B clear and bit 5 set. |

## Validation coverage under VAL-004

| Case | Expected results and oracle |
|---|---|
| VAL-CPU-001 | Run all 256 opcode files from the pinned NES single-step data, comparing architecturally meaningful initial/final registers, touched RAM and each address, direction and byte. Normalize P bits 4/5 at the fixture boundary. Use the explicit vectors above for address wrap, dummy accesses and RMW. Add a directed case where a dummy access reaches a side-effecting device. |
| VAL-CPU-002 | Exercise all input bytes and carry values for ADC/SBC at each D setting. Compare with signed-range overflow and unsigned carry/borrow expectations and check N/Z, preserved D and unchanged unrelated flags. Check the other arithmetic/logic and status operations against their published flag behavior and opcode fixtures. |
| VAL-CPU-003 | With I set at CLI or PLP and a held IRQ, observe the next opcode execute before entry. Assert IRQ at SEI's poll with I clear and verify immediate entry afterward with I set in the saved status. Pull I clear in RTI with IRQ held and verify re-entry before executing the restored opcode. Test branch IRQ pulses at each named poll and between them, including release after a successful first poll. |
| VAL-CPU-004 | Sweep NMI capture across IRQ and BRK entry. Verify the selected vector, stacked PC and B, an early NMI hijack, and deferred service for an NMI detected after vector selection. Compare the cycle cases and qualify Blargg's cpu_interrupts_v2 in P17. The DMA case also exercises P10. |
| VAL-CPU-005 | Exercise JAM for each encoding. Check the finite prefix against the corrected fixture and extend it to verify steady $FFFF reads, continued master edges, no IRQ/NMI exit and recovery through reset. |
| VAL-CPU-006 | Verify ANE/LXA with A = $01 and an immediate of $FF. Set X = $FF for ANE. Expect $EF and N set, Z clear. Check both crossing and noncrossing indexed stores. For example SHX with base $12FE, Y = $03 and X = $A5 must dummy-read $1201 then write $01 to $0101. With the halt rule active on that read, expect the same write address and $A5 as the value. Verify alternate SHA/TAS results only as evidence limits. |
| VAL-CPU-007 | Check cold and warm [reset traces](CpuResetSequence.md), including stack read wrap and no writes. Check that I is set before the first resumed fetch and that reset takes priority over a pending interrupt. Qualify Blargg's CPU reset suite separately. |

The single-step corpus uses flat memory at CPU-cycle resolution. Use distinct fixtures for motherboard effects, DMA/arbitration, interrupt and reset integration and master-edge phase. P10 owns the phase and halt boundary with RP2A03G I/O and DMA. P17 pins and qualifies integration suite inputs and expected outcomes for the board configuration.
