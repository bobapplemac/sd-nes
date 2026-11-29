# ARC-003 — P07 signal resolution baseline

Revision 0.3 follow-up | D11 approved by the owner

## Driven values and inspection

Resolve each bus bit from the participants enabled at that point in simulated time. A participant declares its value and which bits it drives. A zero bit with its drive bit set is driven low. With the drive bit clear it contributes no value. Use a known-value mask if an enabled driver can present undefined data. Read-only inspection reports drive, contention and defined-value information from committed state.

| Inputs for a bit | Resolved digital behavior |
|---|---|
| No active driver | Use the documented net pull or retained value of that bus. With neither, mark the value undefined and the net undriven. |
| Known drivers all agree | Resolve to their common value. |
| Drivers disagree or a driver presents undefined data | Record the conflict or undefined drive. Apply a documented consumer- or board-specific rule where specified. Otherwise the sampled value is undefined. |
| Active-low open-drain interrupt with pull-up | Any asserting sink drives low. Release by all sinks gives a pulled high level. |

Drive and value are separate. The CPU's M2 pin remains observable as undriven while reset is asserted. Motherboard chip selects stay inactive under the P06 transaction-validity rule. If a transaction requires a defined address, control or data sample and there is no applicable resolution rule, produce a deterministic diagnostic at the sampling boundary. A data-sample fault copies the bus value and all masks at the failing sample, including when that sample uses the old bus before resolving new drivers. Mere observation of an undriven net is valid. [API-R005](MachineApi.md#lifecycle-and-deterministic-execution) defines fault state and publication.

## Shared data connection

Every consumer reads the same settled bus. At construction the board allocates one drive slot per output and gives it to the component that owns that output. A slot holds a packed value and drive mask. The component changes its own slot and releases it with mask zero. Setting or releasing a slot leaves the current resolved sample available. The board calls `Resolve` after the affected drivers have presented their outputs. No device assigns directly to the resolved bus value. A single-driver clock, reset or address connection needs only its ordinary typed value. It uses no drive array or resolve call.

Illustrative C# inside the shared CPU data bus. The compact excerpt assumes defined contributions. A defined-value mask on a slot can mark other active bits unknown where required. `lowWinsMask` is supplied for a specific qualifying contention path. Its bits apply only where the enabled participants match that rule.

```csharp
public void Resolve(byte lowWinsMask = 0)
{
    int high = 0;
    int low = 0;
    foreach (var driver in drivers)
    {
        high |= driver.Value & driver.Mask;
        low |= ~driver.Value & driver.Mask;
    }

    DrivenMask = (byte)(high | low);
    ConflictMask = (byte)(high & low);
    KnownMask = (byte)(~(ConflictMask & ~lowWinsMask) & 0xFF);
    Value = (byte)((high & ~low) | (retained & ~DrivenMask));
}

public void RetainCompletedTransfer()
{
    int refresh = DrivenMask & KnownMask;
    retained = (byte)((retained & ~refresh) | (Value & refresh));
}
```

`KnownMask` above includes undriven bits because this bus has the specified retained byte. A bus without a pull or retention rule leaves undriven bits undefined. Always check the known-value mask when sampling required data. A conflict bit remains visible when a qualified rule resolves it. Retention runs once for a qualified external transfer using that transfer's resolved sample. Every known driven bit refreshes independently, even when another bit is undefined. Consumer acceptance of a complete byte is a separate check. Resolving signals, reading the shared value, or publishing observations does not refresh retention. The 2A03 internal latch and PPU I/O latch remain owned by their chips. [VAL-BUS-001](../Validation/ValidationStrategy.md#sram-and-shared-bus-ordering)

## NES-specific baselines

| Boundary | Initial policy and ownership |
|---|---|
| External CPU data bus | Retain the most recent defined externally driven bits from completed bus transfers, including writes and DMA, when no device drives those bits on a later read. Use a zero byte as the cold seed and retain the byte on warm reset. Model retention across normal transfers and defer analog CPU bus decay. Resolve each external bit before merging with the retained value. |
| Internal 2A03 data bus | Keep the internal retained value distinct from the external CPU bus. A normal $4015 read supplies its undriven bit from the internal bus and leaves the external retained byte untouched. P10 specifies the detailed drive, isolation and refresh rules during DMA and internal I/O. |
| Standard NES-001 controller reads | For each active port buffer, bits D0–D4 are driven. An ordinary pad supplies the serial result on D0 and the unused inputs in the standard unexpanded configuration resolve to CPU-visible zero on D1–D4. D5–D7 retain external CPU bus values. P13 owns pad strobes and shifts. P10 owns DMA overlap. |
| PPU CPU-facing latch | Preserve a separate PPU-owned I/O latch. Reads from write-only PPU registers return the latch. Partially defined reads combine register data with the applicable retained latch bits as specified by P12. The PPU presents the resulting byte to the CPU under its read drive conditions. Use zero on cold power-on and warm reset as the initial deterministic baseline. |
| PPU retention duration | Use a deterministic per-bit approximation of four nominal NTSC frame durations (2,858,944 master transitions), with decay to zero. Refresh only bits driven into the latch by the particular operation. Evaluate elapsed simulated time when observing or sampling the latch. Inspection changes neither the stored state nor the refresh timestamp. |
| NROM PRG contention | Preserve separate CPU and ROM drives when the board enables PRG ROM on writes. Use low-dominant resolution for conflicting bits on this CPU-to-ROM write path and expose the conflict mask. ROM remains immutable. P13 verifies which board signals enable the ROM during writes. This rule applies only to this specified contention path. |

The CPU retention baseline is shared by Mesen and Nintendulator. Mesen distinguishes internal and external behavior at $4015 and models per-bit PPU latch decay. Nintendulator retains a PPU read latch without comparable decay in the inspected source. The chosen PPU timeout is an SD-NES approximation of Mesen's several-frame policy, with elapsed master transitions defining the boundary. The CPU and PPU retention rules are separate. Use established fixtures to refine them if a discrepancy materially affects behavior. [NESdev open bus](https://www.nesdev.org/wiki/Open_bus_behavior) · [NESdev controller reading](https://www.nesdev.org/wiki/Controller_Reading) · [NESdev bus conflict](https://www.nesdev.org/wiki/Bus_conflict) · [Mesen 2.1.1 memory manager](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesMemoryManager.cpp) · [Mesen 2.1.1 PPU](https://github.com/SourMesen/Mesen2/blob/2.1.1/Core/NES/NesPpu.cpp) · [Nintendulator CPU and PPU source, viewed 2026-11-27](https://github.com/quietust/nintendulator/tree/master/src)

## Acceptance cases

- VAL-002 exercises no drive, a pulled net, one driver, agreeing drivers, conflicting drivers, and an undefined driven bit. Reverse driver enumeration and compare results.
- VAL-007 checks a controller sample with retained CPU byte $A0 and serial bit 1. Expect result $A1, controller drive mask $1F and no drive of the upper three bits by the controller. Test an inactive buffer separately.
- VAL-007 checks an enabled NROM write with CPU data $A5 and ROM data $3C. Expect resolved value $24 and conflict mask $99 under the board rule. The ROM byte remains $3C.
- VAL-006 checks PPU latch bit refresh and decay immediately before and at the timeout and checks that CPU and PPU retained values can differ. Qualify the established `ppu_open_bus` fixture in P17.
- VAL-005/008 check $4015 external isolation, interrupt pull-up and the bus effects of DMA through their component contracts. VAL-009 confirms that inspection leaves subsequent state and traces equivalent.
