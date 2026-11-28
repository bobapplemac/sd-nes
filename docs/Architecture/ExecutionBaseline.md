# ARC-004 — P08 shared-connection execution baseline

Revision 0.3 follow-up | D10/D11 approved by the owner

The motherboard connects wires once. A single-driver `Signal` holds a `bool`. A single-driver address bus holds a `ushort`. Each bidirectional data bus has one resolved view and one drive slot per physical output. Sequential devices own sampling and state changes. Combinational logic computes outputs from its connected inputs. A direct call can evaluate either at the current simulated timestamp. Use explicit board-specific calls for these dependencies and keep scheduling, transaction management, reactive propagation and component lifecycle frameworks outside the design. Hardware runs independently of observation. The execution controller handles host commands and instrumentation observes after a complete edge. [System architecture](SystemArchitecture.md) · [Clock baseline](ClockEvidence.md) · [Signal resolution](SignalResolution.md)

## Construction and one powered edge

The following C# pseudocode shows shared objects and the WRAM path. `Signal` and `Bus16` contain `bool Value` and `ushort Value` respectively. `ConnectAddress` stores a reference and the wired-bit mask. A11–A15 serve motherboard decode. Only A0–A10 reach SRAM. In this configuration the PPU is the sole /NMI sink, and its output presents the effective level of that pulled-up line. The excerpt omits other data drivers, reset coordination and instrumentation.

```csharp
public Motherboard()
{
    Cpu.Clock = Ppu.Clock = MasterClock;
    Cpu.ResetN = Ppu.ResetN = ResetN;
    Cpu.NmiN = Ppu.NmiN = NmiN;
    Cpu.Address = CpuAddress;
    Cpu.Read = Read;
    Cpu.M2 = M2;
    Cpu.M2Driven = M2Driven;
    Cpu.BusValid = CpuBusValid;

    Cpu.Data = Ppu.CpuData = Wram.Data = CpuData;
    Cpu.DataDriver = CpuData.AddDriver();
    Ppu.CpuDataDriver = CpuData.AddDriver();
    Wram.DataDriver = CpuData.AddDriver();

    Decoder.Address = CpuAddress;
    Decoder.M2 = M2;
    Decoder.M2Driven = M2Driven;
    Decoder.CpuBusValid = CpuBusValid;
    Decoder.WramCeN = WramCeN;
    Decoder.PpuCsN = PpuCsN;
    Decoder.RomSelN = RomSelN;

    Wram.ConnectAddress(CpuAddress, mask: 0x07FF);
    Wram.CeN = WramCeN;
    Wram.OeN = Ground;
    Wram.WeN = Read;
    Ppu.CpuCsN = PpuCsN;
    Cartridge.RomSelN = RomSelN;
}

public void StepClockEdge()
{
    MasterClock.Value = !MasterClock.Value;
    Cpu.Step();
    Ppu.Step();

    if (Cpu.ExternalTransferCompleted)
        CpuData.RetainCompletedTransfer(); // Uses the previous resolved bus.

    Cpu.DrivePins();
    Ppu.DrivePins();
    Decoder.Evaluate();
    Wram.Step(); // Closing writes still see the previous resolved data.
    CpuData.Resolve();
}
```

Each chip's `Step()` samples shared connections while they still carry their settled pre-edge values, aside from the new master clock. It can update private state immediately. `DrivePins()` publishes the outputs of that step. The wiring then evaluates the affected control and data dependencies. The RP2A03G qualifies a completed external transfer for that edge using its local clock, access and DMA state. The motherboard uses that indication once, while the previous resolved bus is still available. The bus refreshes only bits that were both driven and known. The completion indication is independent of the full-byte validity checks a consumer may need. Ordinary isolated `$4015` reads and forced reset deselection leave external retention alone. P10 defines special access and DMA qualifications. An undriven M2 during reset is tracked separately from its Boolean level.

The sampling rule above applies to the clock-triggered CPU and PPU work in the excerpt. A named hardware dependency may require another direct evaluation or bus resolution at the same timestamp. Only the chip's detection of a new clock transition advances its clocked state. Calls made to settle combinational outputs or apply an asynchronous strobe do not consume an additional master edge.

## U3 combinational decode

A small logical decoder represents the existing U3 circuitry. It has no retained state. Its inputs and outputs are the wires already shared in the constructor.

```csharp
public void Evaluate()
{
    ushort address = Address.Value;
    bool selected = M2.Value && M2Driven.Value && CpuBusValid.Value;
    WramCeN.Value = !selected || (address & 0xE000) != 0x0000;
    PpuCsN.Value = !selected || (address & 0xE000) != 0x2000;
    RomSelN.Value = !selected || (address & 0x8000) == 0;
}
```

`M2Driven` and `CpuBusValid` are digital drive qualifiers used to keep selects inactive outside a valid driven transaction. The actual M2 net is separate. A derived expression can serve as a local view of a signal when it has a single use. U3 has several named outputs, and a direct `Evaluate()` call gives them a clear update point after CPU pins change and before consumers inspect their controls. A shared wire keeps its ordinary typed value. [P06 decoder truth table](../Hardware/MotherboardEvidence.md#cpu-decode-and-memory) · [NESdev CE decoder](https://www.nesdev.org/wiki/CE_Decoder)

## CPU samples its own cycle boundary

```csharp
public void Step()
{
    if (Clock.Value == previousClock)
        return;

    previousClock = Clock.Value;
    phase = (phase + 1) % 24;
    if (phase == 0)
    {
        FinishPreviousCycle(Data.Value, Data.KnownMask);
        PrepareNextAddressAndDirection();
    }
    // Other CPU work is local to the RP2A03G.
}

public void DrivePins()
{
    M2.Value = phase >= 9;
    Address.Value = cycleAddress;
    Read.Value = cycleIsRead;
    byte mask = !cycleIsRead && phase >= 12 ? (byte)0xFF : (byte)0;
    DataDriver.Drive(writeData, mask);
}
```

This excerpt assumes a valid, driven CPU cycle. `FinishPreviousCycle` consumes data only for a qualified read. The chip owns `phi0` and derives it high at offset 12. The proposed ordinary write-data convention also starts drive at offset 12. During reset and DMA, the chip applies the relevant drive and completion rules. Phase 0 is a rising master edge in the P05 convention. [P05 M2 edge table](ClockEvidence.md#relative-edge-table-for-driven-m2) · [Cartridge connector bus timing](https://www.nesdev.org/wiki/Cartridge_connector#Signal_descriptions)

## SRAM follows pins

```csharp
private ushort Address => (ushort)(addressBus.Value & addressMask);

public void Step()
{
    bool writing = !CeN.Value && !WeN.Value;
    if (writeOpen && !writing)
    {
        if (Data.KnownMask == 0xFF)
            storage[writeAddress] = Data.Value;
        else
            ReportUndefinedWrite();
    }

    writeOpen = writing;
    if (writing)
        writeAddress = Address;

    if (!CeN.Value && !OeN.Value && WeN.Value)
        DataDriver.Drive(storage[Address], 0xFF);
    else
        DataDriver.Drive(0, 0);
}
```

The SRAM has no oscillator input. It remembers that a write window was open and the most recent address supplied during that window. When a new control level closes the window, the old address is in SRAM's write state and the old data is still on the resolved bus. New drivers may have changed their contributions, but bus resolution follows the closing sample. This also lets data change during the open window, such as when CPU write drive begins after M2 rises. SRAM uses the final settled byte at close rather than a byte from the opening of the window. Clearing `writeOpen` at close means another evaluation with the same controls cannot repeat the store. A new read drive contributes to the bus resolution at this same timestamp. Address validity is assumed in the example. [MB8416A truth table and write timing](https://www.artisantg.com/info/fujitsu_mb8416a_series_datasheet_202242214054.pdf)

## What the same-edge rules protect

| Hardware dependency | Rule |
|---|---|
| M2 falls at the end of a CPU read and deselects the data source | The CPU samples the previous resolved byte before publishing its new outputs. Re-resolving first could expose open bus or a different device. |
| SRAM write control and address or data change on one modeled edge | Publish controls and evaluate affected decode first. Each closing SRAM on that bus then evaluates the new controls while the bus still exposes its previous resolved value and known mask. Its pending write address identifies the old location. Resolve new bus drives only after those closing samples. |
| PPU AD changes purpose as ALE closes the address latch | Use the same local rule at the latch. Capture the settled address before letting the following data phase reuse AD. |
| Two chips sample or change a connected signal on the same edge | Run the input-consuming steps before publishing either chip's new pins. A documented same-edge dependency gets a local order. For example, the PPU must define how a $2002 read near vblank affects the status value and NMI before the board exposes the result. P12 owns that rule. |
| Warm reset coincides with a bus boundary | Preserve the accepted reset convention. Complete transfers that naturally close at the assertion edge. Cancel unfinished writes before forcing their strobes idle. Both chips sample the shared release at the scheduled edge. |

The shared clock and pins remove the old `UpdateConnections` copies. Separate sampling from output visibility where updating a shared output immediately would make the result depend on which chip runs first. SRAM needs only its normal `Step()` at the correct point. The decoder needs only an evaluation in dependency order. The board uses fixed direct calls for the paths it wires. [PPU vblank and status timing](https://www.nesdev.org/wiki/PPU_frame_timing)

## Verification

- VAL-003 reorders the independent CPU and PPU input-consuming steps and compares samples and settled outputs. It also checks that the CPU samples the old driven value before M2 falling withdraws it.
- VAL-SRAM-001 through VAL-SRAM-004 test closure, same-timestamp read drive, invalid closing samples and reset boundaries. [Fixture inputs and expected results](../Validation/ValidationStrategy.md#sram-and-shared-bus-ordering)
- VAL-002/003 check U3 against the P06 truth table, including undriven M2. Change a valid read address and check that the SRAM output reaches the settled bus within that same master transition.
- VAL-002/007 check single, partial, agreeing and conflicting drives, release and retained bits. A driver changing its contribution before `Resolve()` leaves the current sample available until publication.
- VAL-003/006 check ALE latch capture, PPU register interaction at the defined alignments, and reset ordering under VAL-008. VAL-009 compares settled results with and without observers.

The snippets illustrate the approved execution contract. Implementation method signatures may change while preserving those semantics.
