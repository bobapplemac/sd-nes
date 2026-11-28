# CPU-006 — P09 reset sequence

Revision 0.3 follow-up | RP2A03G | Post-release digital baseline

The CPU starts the reset sequence after the shared motherboard reset releases according to [P05](../Architecture/ClockEvidence.md) and [P06](MotherboardEvidence.md). Use actual bus reads for reset and the reset vector. No external device calls directly into the CPU core to set its program counter.

## Post-release cycle baseline

| Driven CPU cycle | Address or action |
|---:|---|
| 1–2 | Discard two reads at the interrupted PC. Cold power-on uses $0000 as the deterministic initial PC. |
| 3–5 | Read from $0100 plus the current 8-bit stack pointer and decrement it after each read, with byte wrap. |
| 6 | Read the reset vector low byte at $FFFC. |
| 7 | Read the reset vector high byte at $FFFD and use the combined vector as PC. |
| 8 | Begin the first normal opcode fetch at the reset target. |

Reset clears the accepted interrupt and pending NMI from the abandoned sequence. The in-progress reset always uses the reset vector. Set I by the first resumed fetch. Warm reset retains A, X, Y and the other stored flags. Cold initialization uses zero for A, X, Y, the other stored flags and pre-sequence SP, so the reset reads leave SP at $FD. Reset stack accesses are reads and leave memory unmodified. Use the [P09 core contract](CpuCorePlan.md#interrupt-capture-polling-and-entry) for status and ordinary interrupt behavior.

Published NES reset observations and the CPU reset suite constrain the vector, stack pointer and register behavior. Nintendulator supplies a cycle-level precedent for the two PC reads, three stack reads and vector reads. Visual6502 traces of a related NMOS core corroborate the stack reads and vector sequence, with limited applicability to exact RP2A03G entry state. Mesen 2 obtains the vector directly and clocks a startup delay, so it is useful for post-reset architectural state but provides different reset bus visibility. Use the explicit sequence for SD-NES's observable bus contract and revisit the entry reads if an applicable reference fixture exposes a difference. [Nintendulator CPU::Reset, source viewed 2026-11-27](https://github.com/quietust/nintendulator/blob/master/src/CPU.cpp#L293-L323) · [Mesen 2.1.1 NesCpu::Reset](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesCpu.cpp) · [Michael Steil's Visual6502 trace](https://www.pagetable.com/?p=410) · [NESdev CPU interrupts](https://www.nesdev.org/wiki/Interrupts)

## Verification

With PC $8123, SP $01, a warm reset and vector bytes $34/$C0, the proposed read trace is $8123, $8123, $0101, $0100, $01FF, $FFFC, $FFFD, then the opcode fetch at $C034. Expect SP $FE, I set at fetch, identical stack memory, and unchanged A/X/Y. Test the cold sequence separately. Qualify Blargg's CPU reset fixture in P17 for a second check of the architectural behavior. [CPU reset fixture](https://github.com/christopherpow/nes-test-roms/tree/ee8e6b49277a47746bf2f3fb602f11b2b42b9e38/cpu_reset)

P10 and P12 check the approved provisional one-period reset hold against their pin and release contracts. VAL-CPU-007 covers the core sequence after release.
