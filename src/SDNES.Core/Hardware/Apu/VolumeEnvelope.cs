namespace SDNES.Hardware.Apu;

internal sealed class VolumeEnvelope
{
    private byte periodOrConstantVolume;
    private bool useConstantVolume;
    private byte divider;
    private byte decayLevel;
    private bool restartPending;

    public byte Level => useConstantVolume ? periodOrConstantVolume : decayLevel;
    public byte PeriodOrConstantVolume => periodOrConstantVolume;
    public bool ConstantVolumeSelected => useConstantVolume;
    public bool RestartPending => restartPending;
    public byte Divider => divider;
    public byte DecayLevel => decayLevel;

    public void LatchControl(byte data)
    {
        periodOrConstantVolume = (byte)(data & 0x0F);
        useConstantVolume = (data & 0x10) != 0;
    }

    public void RequestRestart() => restartPending = true;

    public void ClockQuarterFrame(bool loop)
    {
        if (restartPending)
        {
            restartPending = false;
            decayLevel = 15;
            divider = periodOrConstantVolume;
        }
        else if (divider != 0)
        {
            divider--;
        }
        else
        {
            divider = periodOrConstantVolume;
            if (decayLevel != 0)
                decayLevel--;
            else if (loop)
                decayLevel = 15;
        }
    }

    public void WarmReset()
    {
        divider = periodOrConstantVolume;
        decayLevel = 0;
        restartPending = false;
    }
}
