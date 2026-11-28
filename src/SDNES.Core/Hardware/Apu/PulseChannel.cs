namespace SDNES.Hardware.Apu;

internal sealed class PulseChannel(bool pulseOne)
{
    // The duty sequencer starts at 0 and counts down to 7 on its first reload.
    private static readonly byte[] DutyPattern = [0x80, 0xC0, 0xF0, 0x3F];
    private readonly VolumeEnvelope envelope = new();
    private byte duty;
    private bool sweepEnabled;
    private byte sweepDividerReload;
    private bool sweepNegate;
    private byte sweepShift;
    private byte sweepDivider;
    private bool sweepReloadPending;

    public LengthCounter Length { get; } = new();
    public ushort TimerPeriod { get; private set; }
    public ushort TimerDivider { get; private set; }
    public byte DutySelection => duty;
    public byte DutyIndex { get; private set; }
    public bool DutyHigh => (DutyPattern[duty] & (1 << DutyIndex)) != 0;
    public bool SweepEnabled => sweepEnabled;
    public byte SweepDividerReload => sweepDividerReload;
    public bool SweepNegate => sweepNegate;
    public byte SweepShift => sweepShift;
    public byte SweepDivider => sweepDivider;
    public bool SweepReloadPending => sweepReloadPending;
    public VolumeEnvelope Envelope => envelope;
    public byte DigitalLevel => DutyHigh && Length.Value != 0 && !SweepMutes ? envelope.Level : (byte)0;

    public int SweepTarget
    {
        get
        {
            int change = TimerPeriod >> sweepShift;
            if (!sweepNegate)
                return TimerPeriod + change;

            // Pulse 1 uses one's complement. Pulse 2 uses two's complement.
            int negateCarry = pulseOne ? 1 : 0;
            return Math.Max(0, TimerPeriod - change - negateCarry);
        }
    }

    public bool SweepMutes => TimerPeriod < 8 || SweepTarget > 0x07FF;

    public void LatchDutyAndEnvelope(byte data)
    {
        duty = (byte)(data >> 6);
        Length.LatchHaltWrite((data & 0x20) != 0);
        envelope.LatchControl(data);
    }

    public void LatchSweep(byte data)
    {
        sweepEnabled = (data & 0x80) != 0;
        sweepDividerReload = (byte)((data >> 4) & 7);
        sweepNegate = (data & 8) != 0;
        sweepShift = (byte)(data & 7);
        sweepReloadPending = true;
    }

    public void LatchTimerLow(byte data) => TimerPeriod = (ushort)((TimerPeriod & 0x0700) | data);

    public void LatchTimerHighAndLength(byte data)
    {
        TimerPeriod = (ushort)((TimerPeriod & 0x00FF) | ((data & 7) << 8));
        Length.LatchReloadWrite((byte)(data >> 3));
        DutyIndex = 0;
        envelope.RequestRestart();
    }

    public void ClockTimer()
    {
        if (TimerDivider == 0)
        {
            TimerDivider = TimerPeriod;
            DutyIndex = (byte)((DutyIndex - 1) & 7);
        }
        else
        {
            TimerDivider--;
        }
    }

    public void ClockQuarterFrame() => envelope.ClockQuarterFrame(Length.Halted);

    public void ClockHalfFrame()
    {
        Length.ClockHalfFrame();
        if (sweepDivider == 0 && sweepEnabled && sweepShift != 0 && !SweepMutes)
            TimerPeriod = (ushort)SweepTarget;

        if (sweepDivider == 0 || sweepReloadPending)
        {
            sweepDivider = sweepDividerReload;
            sweepReloadPending = false;
        }
        else
        {
            sweepDivider--;
        }
    }

    public void WarmReset()
    {
        Length.WarmReset();
        envelope.WarmReset();
        DutyIndex = 0;
        TimerDivider = TimerPeriod;
        sweepDivider = sweepDividerReload;
        sweepReloadPending = false;
    }
}
