using SDNES.Hardware.Apu;

namespace SDNES.Hardware.Cpu;

internal sealed class Rp2A03G(
    Signal masterClock,
    Signal resetN,
    Signal nmiN,
    Signal cartridgeIrqN,
    AddressBus16 address,
    DataBus8 dataBus,
    Signal read,
    Signal m2,
    Signal m2Driven,
    Signal busValid)
{
    private const int MasterTransitionsPerCpuCycle = 24;
    private const int M2RisePhase = 9;
    private const int WriteDriveStartPhase = 12;
    private const ushort ApuStatusAddress = 0x4015;

    private readonly DataBusDriver dataDriver = dataBus.ConnectDriver();
    private bool previousMasterClockLevel = masterClock.Value;
    private bool previousResetN = resetN.Value;
    private byte internalRetainedData;

    public CpuCore Core { get; } = new();
    public ApuStatusPort ApuStatus { get; } = new();
    public int CpuCyclePhase { get; private set; }
    public bool CpuCycleBoundary { get; private set; }
    public bool ExternalTransferCompleted { get; private set; }
    public bool DmaGetCycle { get; private set; } = true;

    public void ClockCpuOnMasterEdge()
    {
        if (masterClock.Value == previousMasterClockLevel)
            return;

        previousMasterClockLevel = masterClock.Value;
        CpuCyclePhase = (CpuCyclePhase + 1) % MasterTransitionsPerCpuCycle;
        CpuCycleBoundary = CpuCyclePhase == 0;
        ExternalTransferCompleted = false;

        if (!CpuCycleBoundary || !resetN.Value)
            return;

        CompleteCpuCycle();
        DmaGetCycle = !DmaGetCycle;
        if (DmaGetCycle)
            ApuStatus.ClockGetBoundary();
    }

    public bool SampleResetLine()
    {
        if (previousResetN == resetN.Value)
            return false;

        previousResetN = resetN.Value;
        if (resetN.Value)
        {
            DmaGetCycle = true;
            Core.PrepareResetSequence();
        }
        else
        {
            ApuStatus.ClearFrameInterrupt();
        }

        return true;
    }

    public void DriveCpuBusPins()
    {
        // M2's early rise precedes the core's write-data phase by three transitions.
        m2Driven.Value = resetN.Value;
        m2.Value = m2Driven.Value && CpuCyclePhase >= M2RisePhase;
        busValid.Value = resetN.Value;
        address.Value = Core.BusAddress;
        read.Value = Core.BusRead;

        if (busValid.Value && !read.Value && CpuCyclePhase >= WriteDriveStartPhase)
            dataDriver.Drive(Core.BusWriteData);
        else
            dataDriver.Release();
    }

    private void CompleteCpuCycle()
    {
        bool irqN = cartridgeIrqN.Value && !ApuStatus.FrameInterruptRequested;
        Core.SampleInterruptLines(nmiN.Value, irqN);

        if (!Core.BusRead)
        {
            internalRetainedData = Core.BusWriteData;
            ExternalTransferCompleted = true;
            Core.CompleteBusCycle(0);
            return;
        }

        if (Core.BusAddress == ApuStatusAddress)
        {
            // The peripheral supplies the internal data path while the external bus floats.
            byte status = ApuStatus.SampleStatusAndAcknowledgeFrameInterrupt(internalRetainedData);
            Core.CompleteBusCycle(status);
            return;
        }

        if (dataBus.KnownMask != byte.MaxValue)
            throw new UndefinedCpuReadException(Core.BusAddress, dataBus.KnownMask);

        internalRetainedData = dataBus.Value;
        ExternalTransferCompleted = true;
        Core.CompleteBusCycle(internalRetainedData);
    }
}
