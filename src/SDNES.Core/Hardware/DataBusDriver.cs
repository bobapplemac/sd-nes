namespace SDNES.Hardware;

internal sealed class DataBusDriver(DataBus8 bus)
{
    public byte DrivenValue { get; private set; }
    public byte DriveMask { get; private set; }
    public byte KnownMask { get; private set; }

    public void Drive(byte value, byte driveMask = byte.MaxValue)
    {
        DriveWithKnownMask(value, driveMask, driveMask);
    }

    public void DriveWithKnownMask(byte value, byte driveMask, byte knownMask)
    {
        byte knownDrivenMask = (byte)(knownMask & driveMask);
        if (DrivenValue == value && DriveMask == driveMask && KnownMask == knownDrivenMask)
            return;

        DrivenValue = value;
        DriveMask = driveMask;
        KnownMask = knownDrivenMask;
        bus.MarkDriveChanged();
    }

    public void Release()
    {
        Drive(0, 0);
    }
}
