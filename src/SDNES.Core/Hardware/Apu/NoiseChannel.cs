namespace SDNES.Hardware.Apu;

internal sealed class NoiseChannel
{
    // The published periods are in CPU cycles. The divider clocks on APU GETs.
    private static readonly ushort[] CpuCyclePeriods =
        [4, 8, 16, 32, 64, 96, 128, 160, 202, 254, 380, 508, 762, 1016, 2034, 4068];
    private readonly VolumeEnvelope envelope = new();
    private byte periodIndex;
    private bool shortMode;
    private int timerDivider = CpuCyclePeriods[0] / 2 - 1;

    public LengthCounter Length { get; } = new();
    public byte PeriodIndex => periodIndex;
    public int TimerDivider => timerDivider;
    public bool ShortMode => shortMode;
    public byte EnvelopeLevel => envelope.Level;
    public ushort ShiftRegister { get; private set; } = 1;
    public byte DigitalLevel => (ShiftRegister & 1) == 0 && Length.Value != 0 ? envelope.Level : (byte)0;

    public void LatchEnvelopeAndLengthHalt(byte data)
    {
        envelope.LatchControl(data);
        Length.LatchHaltWrite((data & 0x20) != 0);
    }

    public void LatchTimerAndMode(byte data)
    {
        periodIndex = (byte)(data & 0x0F);
        shortMode = (data & 0x80) != 0;
    }

    public void LatchLengthReload(byte data)
    {
        Length.LatchReloadWrite((byte)(data >> 3));
        envelope.RequestRestart();
    }

    public void ClockQuarterFrame() => envelope.ClockQuarterFrame(Length.Halted);

    public void ClockTimer()
    {
        if (timerDivider != 0)
        {
            timerDivider--;
            return;
        }

        timerDivider = CpuCyclePeriods[periodIndex] / 2 - 1;
        int feedbackTap = shortMode ? 6 : 1;
        int feedback = (ShiftRegister ^ (ShiftRegister >> feedbackTap)) & 1;
        ShiftRegister = (ushort)((ShiftRegister >> 1) | (feedback << 14));
    }

    public void WarmReset()
    {
        Length.WarmReset();
        envelope.WarmReset();
        periodIndex = 0;
        timerDivider = CpuCyclePeriods[0] / 2 - 1;
    }
}
