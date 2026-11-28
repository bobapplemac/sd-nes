using SDNES.Hardware.Cpu;

namespace SDNES.Hardware;

internal sealed class Motherboard
{
    private readonly AddressBus16 latchedPpuLowAddress = new();
    private readonly AddressBus16 ciramAddress = new();
    private readonly CpuAddressDecoder cpuAddressDecoder;
    private readonly Sn74Ls373AddressLatch ppuAddressLatch;

    public MasterOscillator Oscillator { get; } = new();
    public ConsoleReset Reset { get; } = new();

    public AddressBus16 CpuAddress { get; } = new();
    public DataBus8 CpuData { get; } = new(initialRetainedValue: 0);
    public Signal CpuRead { get; } = new() { Value = true };
    public Signal M2 { get; } = new();
    public Signal M2Driven { get; } = new();
    public Signal CpuBusValid { get; } = new();
    public Signal WramChipEnableN { get; } = new() { Value = true };
    public Signal PpuCpuChipSelectN { get; } = new() { Value = true };
    public Signal CartridgeRomSelectN { get; } = new() { Value = true };
    public Signal NmiN { get; } = new() { Value = true };
    public Signal CartridgeIrqN { get; } = new() { Value = true };

    public AddressBus16 PpuUpperAddress { get; } = new();
    public DataBus8 PpuAddressData { get; } = new();
    public Signal PpuAle { get; } = new();
    public Signal PpuReadN { get; } = new() { Value = true };
    public Signal PpuWriteN { get; } = new() { Value = true };
    public Signal CiramChipEnableN { get; } = new() { Value = true };
    public Signal CiramA10 { get; } = new();
    public AddressBus16 PpuMemoryAddress { get; } = new();

    public Mb8416A Wram { get; }
    public Mb8416A Ciram { get; }
    public Rp2A03G Cpu { get; }

    public Motherboard()
    {
        var ground = new Signal();
        Cpu = new Rp2A03G(Oscillator.Clock, Reset.ResetN, NmiN, CartridgeIrqN, CpuAddress,
            CpuData, CpuRead, M2, M2Driven, CpuBusValid);
        cpuAddressDecoder = new CpuAddressDecoder(
            CpuAddress, M2, M2Driven, CpuBusValid,
            WramChipEnableN, PpuCpuChipSelectN, CartridgeRomSelectN);
        Wram = new Mb8416A(CpuAddress, CpuData, WramChipEnableN, outputEnableN: ground, writeEnableN: CpuRead);

        ppuAddressLatch = new Sn74Ls373AddressLatch(PpuAddressData, PpuAle, latchedPpuLowAddress);
        Ciram = new Mb8416A(ciramAddress, PpuAddressData, CiramChipEnableN, PpuReadN, PpuWriteN);
    }

    public void StepClockEdge()
    {
        Oscillator.AdvanceMasterTransition();
        Cpu.ClockCpuOnMasterEdge();
        if (Cpu.ExternalTransferCompleted)
            CpuData.RetainCompletedTransfer();

        Cpu.DriveCpuBusPins();
        SettleCpuMemoryPins();

        if (Cpu.CpuCycleBoundary)
        {
            AdvanceSharedResetAtCpuBoundary();
            if (Cpu.SampleResetLine())
            {
                Cpu.DriveCpuBusPins();
                SettleCpuMemoryPins();
            }
        }
    }

    public void SettleCpuMemoryPins()
    {
        cpuAddressDecoder.DecodeCpuAddress();
        Wram.EvaluatePins();
        CpuData.Resolve();
    }

    public void SettlePpuMemoryPins()
    {
        if (PpuAle.Value)
        {
            // A new address phase releases the previous memory drive. A closing write
            // still needs the old settled AD value before the address replaces it.
            Ciram.EvaluatePins();
            PpuAddressData.Resolve();
            ppuAddressLatch.LatchLowAddress();
            DrivePpuAndCiramAddressBuses();
            return;
        }

        DrivePpuAndCiramAddressBuses();
        Ciram.EvaluatePins();
        PpuAddressData.Resolve();
    }

    public void AdvanceSharedResetAtCpuBoundary()
    {
        // The caller has settled any natural closing strobes at this edge.
        Reset.AdvanceAtCpuCycleBoundary();
        if (!Reset.ResetN.Value)
        {
            Wram.CancelWriteWindow();
            Ciram.CancelWriteWindow();
        }
    }

    private void DrivePpuAndCiramAddressBuses()
    {
        // U2 supplies A0–A7. The cartridge routes the physical CIRAM A10 line.
        PpuMemoryAddress.Value = (ushort)((PpuUpperAddress.Value & 0x3F00) | latchedPpuLowAddress.Value);
        ciramAddress.Value = (ushort)((PpuMemoryAddress.Value & 0x03FF) | (CiramA10.Value ? 0x0400 : 0));
    }
}
