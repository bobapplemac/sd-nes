namespace SDNES.Hardware.Apu;

internal sealed class DeltaModulationChannel
{
    private static readonly ushort[] CpuCyclePeriods =
        [428, 380, 340, 320, 286, 254, 226, 214, 190, 160, 142, 128, 106, 84, 72, 54];

    private bool interruptEnabled;
    private bool loopSample;
    private byte rateIndex;
    private ushort sampleStartAddress = 0xC000;
    private ushort sampleLength = 1;
    private int timerDivider = CpuCyclePeriods[0];
    private byte? sampleBuffer;
    private byte outputShiftRegister;
    private bool outputSilent = true;
    private byte? pendingDirectLevel;
    private int loadDelay;
    private int stopDelay;
    private bool terminalFetchInAbortWindow;

    public byte DigitalLevel { get; private set; }
    public ushort SampleStartAddress => sampleStartAddress;
    public ushort SampleLength => sampleLength;
    public ushort ReaderAddress { get; private set; }
    public ushort BytesRemaining { get; private set; }
    public byte? SampleBuffer => sampleBuffer;
    public byte OutputShiftRegister => outputShiftRegister;
    public bool OutputSilent => outputSilent;
    public int BitsRemaining { get; private set; } = 8;
    public byte RateIndex => rateIndex;
    public bool LoopSample => loopSample;
    public bool InterruptEnabled => interruptEnabled;
    public ushort ReloadPeriodCpuCycles => CpuCyclePeriods[rateIndex];
    public int TimerCyclesRemaining => timerDivider;
    public bool InterruptRequested { get; private set; }
    public bool BufferEmpty => !sampleBuffer.HasValue;
    public DmcHaltRequest HaltRequest { get; private set; }
    public bool StopReaderAtBoundary { get; private set; }

    public void LatchRateControl(byte data)
    {
        interruptEnabled = (data & 0x80) != 0;
        loopSample = (data & 0x40) != 0;
        rateIndex = (byte)(data & 0x0F);
        if (!interruptEnabled)
            InterruptRequested = false;
    }

    public void LatchDirectLevel(byte data) => pendingDirectLevel = (byte)(data & 0x7F);
    public void LatchSampleStart(byte data) => sampleStartAddress = (ushort)(0xC000 | (data << 6));
    public void LatchSampleLength(byte data) => sampleLength = (ushort)((data << 4) | 1);

    public void LatchReaderEnable(bool enabled, bool writeOnGet)
    {
        InterruptRequested = false;
        if (!enabled)
        {
            if (stopDelay == 0)
                stopDelay = writeOnGet ? 3 : 2;
        }
        else if (BytesRemaining == 0)
        {
            RestartReader();
            // A load first halts on the second GET after the register write.
            loadDelay = writeOnGet ? 4 : 3;
        }
    }

    public void ClockCpuBoundary()
    {
        HaltRequest = DmcHaltRequest.None;
        StopReaderAtBoundary = false;
        if (loadDelay > 0 && --loadDelay == 0 && BufferEmpty && BytesRemaining != 0)
            HaltRequest = DmcHaltRequest.Load;

        // Expiry clocks the bit. The next CPU boundary captures the rate for
        // the next interval, after a $4010 write in the expiry cycle closes.
        if (timerDivider == 0)
            timerDivider = ReloadPeriodCpuCycles;
        if (--timerDivider == 0)
            ClockOutputBit();

        // A concurrent delta clock still shifts once. The direct load wins at the DAC.
        if (pendingDirectLevel is byte directLevel)
        {
            DigitalLevel = directLevel;
            pendingDirectLevel = null;
        }

        if (stopDelay > 0 && --stopDelay == 0)
        {
            StopReaderAtBoundary = true;
            if (HaltRequest == DmcHaltRequest.Reload)
                HaltRequest = DmcHaltRequest.AbortedReload;
            BytesRemaining = 0;
            loadDelay = 0;
        }
    }

    public void LatchFetchedByte(byte data)
    {
        if (BytesRemaining == 0)
            return;

        sampleBuffer = data;
        ReaderAddress = ReaderAddress == 0xFFFF ? (ushort)0x8000 : (ushort)(ReaderAddress + 1);
        if (--BytesRemaining != 0)
            return;

        if (loopSample)
        {
            RestartReader();
            return;
        }

        InterruptRequested = interruptEnabled;
        // Same-boundary fetches do not schedule another get on the early 2A03G.
        terminalFetchInAbortWindow = sampleLength == 1 && BitsRemaining == 1 && timerDivider == 2;
    }

    public void WarmReset()
    {
        DigitalLevel &= 1;
        InterruptRequested = false;
        BytesRemaining = 0;
        ReaderAddress = 0;
        timerDivider = ReloadPeriodCpuCycles;
        sampleBuffer = null;
        outputShiftRegister = 0;
        outputSilent = true;
        BitsRemaining = 8;
        pendingDirectLevel = null;
        loadDelay = 0;
        stopDelay = 0;
        HaltRequest = DmcHaltRequest.None;
        StopReaderAtBoundary = false;
        terminalFetchInAbortWindow = false;
    }

    private void RestartReader()
    {
        ReaderAddress = sampleStartAddress;
        BytesRemaining = sampleLength;
    }

    private void ClockOutputBit()
    {
        if (!outputSilent)
        {
            if ((outputShiftRegister & 1) != 0 && DigitalLevel <= 125)
                DigitalLevel += 2;
            else if ((outputShiftRegister & 1) == 0 && DigitalLevel >= 2)
                DigitalLevel -= 2;
            outputShiftRegister >>= 1;
        }

        if (--BitsRemaining != 0)
            return;

        BitsRemaining = 8;
        outputSilent = BufferEmpty;
        if (sampleBuffer is byte nextByte)
        {
            outputShiftRegister = nextByte;
            sampleBuffer = null;
            if (terminalFetchInAbortWindow)
                HaltRequest = DmcHaltRequest.AbortedReload;
            else if (BytesRemaining != 0 && loadDelay == 0 && HaltRequest == DmcHaltRequest.None)
                HaltRequest = DmcHaltRequest.Reload;
        }
        terminalFetchInAbortWindow = false;
    }
}

internal enum DmcHaltRequest
{
    None,
    Load,
    Reload,
    AbortedReload
}
