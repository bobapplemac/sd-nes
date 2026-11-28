namespace SDNES.Hardware.Apu;

// The frame interrupt's CPU request and readable status clear at different boundaries.
internal sealed class ApuStatusPort
{
    private bool clearFrameStatusAtNextGet;

    public bool FrameInterruptStatus { get; private set; }
    public bool FrameInterruptRequested { get; private set; }

    public void AssertFrameInterrupt(bool inhibited)
    {
        FrameInterruptStatus = true;
        FrameInterruptRequested = !inhibited;
        clearFrameStatusAtNextGet = false;
    }

    public void ClearFrameInterrupt()
    {
        FrameInterruptStatus = false;
        FrameInterruptRequested = false;
        clearFrameStatusAtNextGet = false;
    }

    public void ClockGetBoundary()
    {
        if (clearFrameStatusAtNextGet)
            ClearFrameInterrupt();
    }

    public byte SampleStatusAndAcknowledgeFrameInterrupt(byte retainedInternalData)
    {
        byte status = (byte)(retainedInternalData & 0x20);
        if (FrameInterruptStatus)
        {
            status |= 0x40;
            clearFrameStatusAtNextGet = true;
        }

        FrameInterruptRequested = false;
        return status;
    }
}
