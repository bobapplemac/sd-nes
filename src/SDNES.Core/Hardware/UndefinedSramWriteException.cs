namespace SDNES.Hardware;

internal sealed class UndefinedSramWriteException(int physicalAddress, HardwareFaultSample sample)
    : UndefinedHardwareSampleException("SRAM write", physicalAddress, sample)
{
    public int PhysicalAddress { get; } = physicalAddress;
}
