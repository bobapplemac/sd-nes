namespace SDNES.Hardware;

// U7/U8 invert the controller port inputs and drive only CPU D0–D4.
internal sealed class ControllerReadBuffer(Signal readEnableN, Signal serialDataN, DataBus8 cpuData)
{
    private const byte PortDriveMask = 0x1F;
    private readonly DataBusDriver dataDriver = cpuData.ConnectDriver();
    public byte DrivenValue => dataDriver.DrivenValue;
    public byte KnownMask => dataDriver.KnownMask;

    public void DriveCpuDataPins()
    {
        if (readEnableN.Value)
            dataDriver.Release();
        else
            dataDriver.Drive(serialDataN.Value ? (byte)0 : (byte)1, PortDriveMask);
    }
}
