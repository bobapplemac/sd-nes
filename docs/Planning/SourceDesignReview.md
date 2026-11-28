# Pre-G0 source design review

Preliminary assessment under PRJ-R010 and VAL-012. The C# excerpts are illustrative specification material. Their method names, member visibility and internal organization can evolve with the component contracts. Each excerpt isolates a normal hardware path with concrete inputs and outputs. The subsystem contracts define full behavior, including reset and timing exceptions.

The project owner's architecture review found the current organization satisfactory. Carry forward the shared CPU machinery, packed PPU fields and the straightforward APU example as design guidance. Bring significant findings to the owner and reconcile the consolidated examples at P20. Final VAL-012 acceptance of major hardware components requires the owner's review of implemented source.

The console has two major chips on these paths. The RP2A03G contains the CPU core, APU and DMA units. The RP2C02G-0 contains the PPU. The motherboard wires their shared pins once. Within each chip, ordinary direct calls express connections between functional units. [Approved execution model](../Architecture/ExecutionBaseline.md) · [VAL-012 source review](../Validation/ValidationStrategy.md#source-review-val-012)

## CPU and RP2A03G bus interface

The RP2A03G owns its divider, M2, external bus pins, internal I/O selection and DMA arbitration. The CPU core owns A, X, Y, SP, PC, P and the instruction sequence. The core offers an address, direction and possible write byte to the chip. At each elapsed CPU cycle the chip qualifies which transfer completed. The core advances its sequence only when its own access completes. The excerpt shows the ordinary external-memory path with reset released and DMA idle. The chip's APU and interrupt input logic still run on elapsed clock boundaries during a DMA halt. [CPU contract](../Hardware/CpuCorePlan.md) · [RP2A03G integration](../Hardware/Rp2A03Plan.md)

```csharp
// Inside RP2A03G. Shared pins have already been wired by the board.
void ClockCpuOnMasterEdge()
{
    if (Clock.Value == previousMasterClockLevel)
        return;

    previousMasterClockLevel = Clock.Value;
    cpuCyclePhase = (cpuCyclePhase + 1) % MasterTransitionsPerCpuCycle;
    if (cpuCyclePhase == 0)
    {
        // The old bus sample still belongs to the cycle that is closing.
        if (CoreBusCycleCompletes)
            core.CompleteCoreBusCycle(core.Read ? SampleSettledCpuData() : (byte)0);

        SelectNextCpuBusOwnerAndAccess();
    }
}

void DriveCpuBusPins()
{
    M2.Value = cpuCyclePhase >= M2RisePhase;
    Address.Value = selectedAddress;
    Read.Value = selectedRead;
    byte driveMask = !selectedRead && cpuCyclePhase >= CpuWriteDriveStartPhase
        ? (byte)0xFF : (byte)0;
    DataDriver.Drive(selectedWriteData, driveMask);
}

const int MasterTransitionsPerCpuCycle = 24;
const int M2RisePhase = 9; // RP2A03G asserts M2 before the core's high phase.
const int CpuWriteDriveStartPhase = 12; // Ordinary write drive follows the core phase.
```

### Shared CPU instruction machinery

A direct opcode decode selects an addressing path and a data operation. A small set of named cycle states covers common operand, read, store and read-modify-write work. Instructions reuse the address path when they produce the same bus accesses, and reuse the data operation across addressing modes. Branches, stack operations and interrupt entry retain their own sequencing where the hardware needs it. The following slice shares immediate reads, zero-page addressing and the original-value write sequence. The labels describe digital behavior and can be refined with the detailed CPU contract. [CPU bus sequences](../Hardware/CpuCorePlan.md#bus-sequences-and-opcode-coverage)

```csharp
// Inside the CPU core.
byte a, x, y, sp, p;
ushort pc;
byte opcode, originalValue;
ushort effectiveAddress;
Addressing addressing;
Operation operation;
CpuBusCycle cycle;

void DecodeFetchedOpcode(byte sample)
{
    opcode = sample;
    pc = unchecked((ushort)(pc + 1));
    (addressing, operation) = opcode switch
    {
        0xA9 => (Addressing.Immediate, Operation.LoadA),
        0xA5 => (Addressing.ZeroPage, Operation.LoadA),
        0x69 => (Addressing.Immediate, Operation.AddWithCarry),
        0x65 => (Addressing.ZeroPage, Operation.AddWithCarry),
        0x85 => (Addressing.ZeroPage, Operation.StoreA),
        0xE6 => (Addressing.ZeroPage, Operation.IncrementMemory),
        0x06 => (Addressing.ZeroPage, Operation.ShiftMemoryLeft),
        0xAA => (Addressing.Implied, Operation.TransferAToX),
        // Remaining opcode cases are outside this excerpt.
    };

    // TAX also reads from PC on its second cycle, without consuming an operand.
    PrepareReadCycle(pc);
    cycle = CpuBusCycle.ReadOperandOrImplied;
}

void CompleteCoreBusCycle(byte busReadData)
{
    switch (cycle)
    {
        case CpuBusCycle.FetchOpcode:
            DecodeFetchedOpcode(busReadData);
            break;
        case CpuBusCycle.ReadOperandOrImplied:
            CompleteOperandCycle(busReadData);
            break;
        case CpuBusCycle.ReadMemory:
            if (operation is Operation.IncrementMemory or Operation.ShiftMemoryLeft)
            {
                originalValue = busReadData;
                PrepareWriteCycle(effectiveAddress, originalValue);
                cycle = CpuBusCycle.WriteOriginal;
            }
            else
            {
                ApplyReadOperand(busReadData);
            }
            break;
        case CpuBusCycle.WriteOriginal:
            byte result = operation == Operation.IncrementMemory
                ? unchecked((byte)(originalValue + 1))
                : ShiftLeftAndSetCarry(originalValue);
            SetNegativeAndZero(result);
            PrepareWriteCycle(effectiveAddress, result);
            cycle = CpuBusCycle.WriteFinal;
            break;
        case CpuBusCycle.WriteFinal:
            PrepareOpcodeFetch();
            break;
    }
}

void CompleteOperandCycle(byte sample)
{
    if (addressing == Addressing.Implied)
    {
        x = a; // TAX consumes the cycle but leaves PC alone.
        SetNegativeAndZero(x);
        PrepareOpcodeFetch();
        return;
    }

    pc = unchecked((ushort)(pc + 1));
    if (addressing == Addressing.Immediate)
    {
        ApplyReadOperand(sample);
        return;
    }

    // Zero-page addressing supplies the same address to reads and writes.
    effectiveAddress = sample;
    if (operation == Operation.StoreA)
    {
        PrepareWriteCycle(effectiveAddress, a);
        cycle = CpuBusCycle.WriteFinal;
        return;
    }

    PrepareReadCycle(effectiveAddress);
    cycle = CpuBusCycle.ReadMemory;
}

void ApplyReadOperand(byte operand)
{
    switch (operation)
    {
        case Operation.LoadA:
            a = operand;
            SetNegativeAndZero(a);
            break;
        case Operation.AddWithCarry:
            a = AddWithCarry(a, operand); // Binary on the 2A03. Updates C, V, N and Z.
            break;
    }

    PrepareOpcodeFetch();
}
```

`PrepareReadCycle` and `PrepareWriteCycle` set the core's intent for the next bus cycle. `PrepareOpcodeFetch` sets that intent from PC and selects the fetch state. `DriveCpuBusPins` publishes the selected owner's intent at the applicable phase. `CompleteCoreBusCycle` runs after a qualified access. For reads, `SampleSettledCpuData` checks the known mask and supplies the previously resolved byte. Each operation or helper changes only the registers and flags its hardware behavior requires. The excerpt leaves instruction-specific interrupt polls and reset outside the shown path.

**Scaling to other modes.** An indexed address path builds the tentative low-byte result and detects carry into the high byte. An indexed read reuses the tentative access as its operand read if there is no crossing. On crossing, it prepares a corrected read first. An indexed store preserves the tentative read in both cases and then prepares its write. Both kinds of indexed read can still feed the same `ApplyReadOperand` used here. Opcode-specific bus exceptions stay visible in their named paths. This keeps timing in the address and cycle logic and keeps arithmetic and register transfers in small direct operations.

**Shared paths in use.** Immediate and zero-page LDA both call the same accumulator-load operation. Zero-page ADC uses the same memory-read cycle as zero-page LDA and the same adder as immediate ADC. STA shares the zero-page address calculation but feeds the write-cycle pins. TAX keeps the implied dummy read and uses the common N/Z flag update. ASL and INC share both writes of a memory read-modify-write.

**Trace.** With `INC $10` at $8000 and $FF in WRAM at $0010, the CPU reads the opcode, operand and old memory value. The core requests two successive writes to $0010, first $FF and then $00. The RP2A03G publishes each address, direction and byte through its pins. U3 selects WRAM, and SRAM closes each write using the settled byte for that window. The core sets Z, clears N, preserves the other flags, and resumes fetch at $8002. Source review can follow each transfer without looking inside the SRAM or a general executor. [P09 addressing and validation](../Hardware/CpuCorePlan.md#bus-sequences-and-opcode-coverage) · [SRAM ordering](../Architecture/ExecutionBaseline.md#what-the-same-edge-rules-protect)

## PPU CPU port, raster and interrupt output

The RP2C02G-0 owns CPU-visible registers and the I/O latch, the raster counters and divider, scroll state, background and sprite logic, palette RAM and OAM. Its CPU port consumes shared register-select, direction, select and data connections. Its memory port drives A8–A13, multiplexes the low address and data on AD0–AD7, and exposes ALE, /RD and /WR. The raster and fetch logic share the PPU's authoritative scroll state. Neither CPU register access nor pixel generation needs to call cartridge memory directly. [PPU rendering and external memory timing](https://www.nesdev.org/wiki/PPU_rendering) · [Motherboard wiring](../Hardware/MotherboardEvidence.md)

```csharp
// Inside RP2C02G-0. Excerpts from the CPU port and raster paths.
byte control, mask;
bool vblank;
ushort v, t; // Current and temporary VRAM address.
byte fineX;
bool secondScrollWrite;
int scanline, dot;

const byte NmiEnableMask = 0x80; // PPUCTRL D7.
const byte ControlNametableMask = 0x03; // PPUCTRL D1–D0.
const int NametableShift = 10; // t bits 11–10.
const int TemporaryNametableMask = ControlNametableMask << NametableShift;

bool NmiEnabled => (control & NmiEnableMask) != 0;

byte TemporaryNametable
{
    get => (byte)((t & TemporaryNametableMask) >> NametableShift);
    set => t = (ushort)((t & ~TemporaryNametableMask)
        | ((value & ControlNametableMask) << NametableShift));
}

void ClockPpuOnMasterEdge()
{
    if (!AdvanceDividerOnMasterTransition())
        return;

    ClockRasterAndVblank();
    ClockRenderingDot();
}

void LatchCpuRegisterWrite(byte selectedRegister, byte writeData)
{
    cpuIoLatch.Refresh(writeData, 0xFF);
    if (selectedRegister == 0 && ControlWriteIsEnabled)
    {
        control = writeData;
        TemporaryNametable = (byte)(writeData & ControlNametableMask);
    }
    // Other register writes have their own local paths.
}

// The port supplies the register selected during the closing access.
void SampleClosingCpuWrite(byte selectedRegister)
{
    byte writeData = SampleSettledCpuPortData();
    LatchCpuRegisterWrite(selectedRegister, writeData);
}

void DriveNmiPin()
{
    // The board wire is pulled high when the PPU releases it.
    NmiN.Value = !(vblank && NmiEnabled);
}
```

`NmiEnabled` and `TemporaryNametable` are views of the authoritative packed `control` and `t` state. `v` and `t` retain their reference names. The CPU-port path operates on its own qualified write boundary and consumes the closing access's register select and settled data. Once the write is applied, the PPU republishes its interrupt pin at that timestamp even when no dot elapsed. The example assumes a warmed PPU in stable vblank.

**Rendering organization.** The dot logic will identify nametable, attribute and pattern fetch steps, shifts and reloads of the background registers, sprite evaluation and fetch, and pixel selection. Fetch address preparation drives the multiplexed port and the corresponding data phase consumes settled AD. Pixel selection consumes the applicable background and sprite bits and yields the palette selection for that dot. These are named local hardware operations called where the P12 raster schedule requires them. P12 supplies their precise timing and the ordering when several operations share a dot.

**Trace.** Start with vblank set and NMI disabled. The CPU drives $81 for a selected $2000 write. At completion the I/O latch receives $81, PPUCTRL D7 enables the interrupt, and D0 selects the temporary nametable bits in `t`. The PPU pulls /NMI low through the shared wire. The CPU can capture the falling level at its applicable input boundary. The example exposes the register-to-pin dependency as a Boolean expression separate from raster advancement. [PPUCTRL and PPUSTATUS behavior](https://www.nesdev.org/wiki/PPU_registers) · [Vblank and NMI](https://www.nesdev.org/wiki/The_frame_and_NMIs)

## APU register decode, pulse timer and digital output

The APU is a functional unit inside the RP2A03G. Its explicit decode, counters and digital gating illustrate the preferred source style. Other units can use a different organization where their hardware calls for it. The chip's internal decode supplies register accesses and the clock divider supplies cadence. The frame counter clocks envelope, length, linear counter and sweep functions at their defined boundaries. The pulse, triangle, noise and DMC units own their own counters and sequence state. The APU supplies IRQ state internally to the 2A03 and presents separate digital channel levels for observation. Presentation audio is downstream from those levels. [2A03 register map](https://www.nesdev.org/w/index.php?title=2A03&oldid=24459) · [APU register and timing overview](https://www.nesdev.org/wiki/APU_registers)

```csharp
// Inside RP2A03G, after qualifying the CPU's internal register write.
void ApplyApuWrite(ushort address, byte data)
{
    if (address == 0x4000)
        apu.WritePulse1Control(data);
}

// Inside the APU.
void WritePulse1Control(byte data)
{
    pulse1.Duty = (byte)(data >> 6);
    pulse1.LengthHalt = (data & 0x20) != 0; // Also the envelope loop input.
    pulse1.ConstantVolume = (data & 0x10) != 0;
    pulse1.VolumeOrEnvelopePeriod = (byte)(data & 0x0F);
}

// Inside pulse 1. RP2A03G's APU cadence clocks the timer every other CPU cycle.
void ClockTimer()
{
    if (timer == 0)
    {
        timer = period;
        dutyIndex = (byte)((dutyIndex - 1) & 7);
    }
    else
    {
        timer--;
    }
}

byte DigitalLevel
{
    get
    {
        bool dutyHigh = (DutyPattern[Duty] & (1 << dutyIndex)) != 0;
        if (!dutyHigh || lengthCounter == 0 || SweepMutes)
            return 0;

        return ConstantVolume ? VolumeOrEnvelopePeriod : envelopeDecay;
    }
}
```

The pulse unit owns the programmed 11-bit `period`, countdown `timer`, duty index, length counter and envelope state. `SweepMutes` derives the mute condition from the current period and sweep target. It includes the too-short period condition. The packed duty patterns use the bit positions of the reverse-counting sequencer. For duty 0, only index 7 is high. The timer never consults an observer or audio device. Same-edge frame and register-write interactions are governed by P11. [APU planning baseline](../Hardware/ApuPlan.md)

**Trace.** The CPU writes $1C to $4000. The internal decoder selects pulse 1 control, choosing duty 0 and constant level 12. With a nonzero length counter, a period of 16, a valid sweep target and duty index 0, the output is initially zero. On an eligible timer clock with the countdown at zero, the timer reloads to 16 and the index wraps to 7. Pulse 1's digital level becomes 12. Subsequent clocks can advance the sequencer or a half-frame update can close the length gate. Each cause is visible in the owning unit's source. [Pulse registers, timer and duty sequencer](https://www.nesdev.org/wiki/APU_Pulse) · [Frame counter outputs](https://www.nesdev.org/wiki/APU_Frame_Counter)

## Preliminary findings

| VAL-012 question | What the examples demonstrate | Check before G0 |
|---|---|---|
| Can a reader identify hardware ownership and state? | CPU sequencing and RP2A03G pin handling have separate owners inside one chip. PPU raster and CPU-port work share actual register state. APU state belongs to its named functional units. | Reconcile D12 granularity and the P10–P12 interfaces. Keep each authoritative field with its hardware owner. |
| Can a reader trace an interaction through the source? | The CPU write emerges on shared pins, PPUCTRL and the vblank flag drive /NMI, and the APU timer feeds a derived digital level. | Confirm representative same-edge rules against the final timing contracts, especially PPU CPU-port publication and interrupt capture. |
| Is the complexity explained by hardware? | Bus intent and physical drive are separate for DMA and pin timing. The PPU needs distinct CPU-port and raster boundaries. Pulse timer, frame clocks and output gating are distinct hardware functions. | Review any added helper or layer against the actual connection or timing dependency it serves. |
| Do names identify the hardware operation? | `PrepareWriteCycle`, `SampleSettledCpuData`, `LatchCpuRegisterWrite` and `DriveNmiPin` carry distinct meanings. M2, ALE, `v` and `t` match hardware references. | Trace a path by following names and control flow. Check that comments explain significant timing and behavior. |

These paths support the source-readability objective and identify where final timing contracts need to be visible in the code. Refresh this consolidated review against the P10–P12 contracts during P20. VAL-012 acceptance of implemented source remains part of implementation work.
