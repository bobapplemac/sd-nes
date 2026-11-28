namespace SDNES.Hardware.Apu;

internal sealed class LengthCounter
{
    // The documented lengths count down to zero in the digital model.
    private static readonly byte[] ReloadLengths =
    [
        10, 254, 20, 2, 40, 4, 80, 6, 160, 8, 60, 10, 14, 12, 26, 14,
        12, 16, 24, 18, 48, 20, 96, 22, 192, 24, 72, 26, 16, 28, 32, 30
    ];

    private bool enabled;
    private bool? pendingHalt;
    private byte? pendingReload;
    private bool decrementedThisBoundary;

    public bool Enabled => enabled;
    public bool Halted { get; private set; }
    public byte Value { get; private set; }

    public void SetEnabled(bool channelEnabled)
    {
        enabled = channelEnabled;
        if (!enabled)
        {
            Value = 0;
            pendingReload = null;
        }
    }

    public void LatchHaltWrite(bool halt) => pendingHalt = halt;

    public void LatchReloadWrite(byte index)
    {
        if (enabled)
            pendingReload = ReloadLengths[index];
    }

    public void ClockHalfFrame()
    {
        if (!Halted && Value != 0)
        {
            Value--;
            decrementedThisBoundary = true;
        }
    }

    public void ApplyLengthRegisterWrites()
    {
        // The half-frame update sees the old halt and count. A real decrement
        // consumes the shared update opportunity, even when 1 became 0.
        if (pendingReload is byte reload && !decrementedThisBoundary)
            Value = reload;
        if (pendingHalt is bool halt)
            Halted = halt;

        pendingReload = null;
        pendingHalt = null;
        decrementedThisBoundary = false;
    }

    public void WarmReset()
    {
        SetEnabled(false);
        pendingHalt = null;
        decrementedThisBoundary = false;
    }
}
