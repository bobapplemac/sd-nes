namespace SDNES.Hardware.Apu;

internal sealed class TriangleChannel
{
    private byte linearReloadValue;
    private bool linearReloadPending;
    private ushort timerPeriod;
    private ushort timerDivider;

    public LengthCounter Length { get; } = new();
    public ushort TimerPeriod => timerPeriod;
    public ushort TimerDivider => timerDivider;
    public byte LinearReloadValue => linearReloadValue;
    public bool LinearReloadPending => linearReloadPending;
    public byte LinearCounter { get; private set; }
    public byte SequenceIndex { get; private set; }
    public byte DigitalLevel => SequenceIndex < 16 ? (byte)(15 - SequenceIndex) : (byte)(SequenceIndex - 16);

    public void LatchLinearControl(byte data)
    {
        Length.LatchHaltWrite((data & 0x80) != 0);
        linearReloadValue = (byte)(data & 0x7F);
    }

    public void LatchTimerLow(byte data) => timerPeriod = (ushort)((timerPeriod & 0x0700) | data);

    public void LatchTimerHighAndLength(byte data)
    {
        timerPeriod = (ushort)((timerPeriod & 0x00FF) | ((data & 7) << 8));
        Length.LatchReloadWrite((byte)(data >> 3));
        linearReloadPending = true;
    }

    public void ClockQuarterFrame()
    {
        if (linearReloadPending)
            LinearCounter = linearReloadValue;
        else if (LinearCounter != 0)
            LinearCounter--;

        if (!Length.Halted)
            linearReloadPending = false;
    }

    public void ClockTimer()
    {
        if (timerDivider != 0)
        {
            timerDivider--;
            return;
        }

        timerDivider = timerPeriod;
        // A closed gate holds the sequencer and its DAC value.
        if (Length.Value != 0 && LinearCounter != 0)
            SequenceIndex = (byte)((SequenceIndex + 1) & 31);
    }

    public void WarmReset()
    {
        Length.WarmReset();
        LinearCounter = 0;
        linearReloadPending = false;
        SequenceIndex = 0;
        timerDivider = timerPeriod;
    }
}
