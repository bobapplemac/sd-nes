namespace SDNES.Hardware;

internal sealed class UndefinedSramWriteException(int physicalAddress, byte knownMask)
    : UndefinedHardwareSampleException("SRAM write", physicalAddress, knownMask)
{
    public int PhysicalAddress { get; } = physicalAddress;
}
