namespace SDNES.Hardware;

internal sealed class DataBusDriver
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
        DrivenValue = value;
        DriveMask = driveMask;
        KnownMask = (byte)(knownMask & driveMask);
    }

    public void Release()
    {
        Drive(0, 0);
    }
}
