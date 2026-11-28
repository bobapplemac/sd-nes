namespace SDNES.Hardware;

internal sealed class UndefinedSramWriteException(int physicalAddress, byte knownMask)
    : InvalidOperationException($"SRAM write at ${physicalAddress:X4} has undefined data (known mask ${knownMask:X2}).")
{
    public int PhysicalAddress { get; } = physicalAddress;
    public byte KnownMask { get; } = knownMask;
}
