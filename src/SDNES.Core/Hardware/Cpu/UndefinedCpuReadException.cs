namespace SDNES.Hardware.Cpu;

internal sealed class UndefinedCpuReadException(ushort address, byte knownMask, string access)
    : UndefinedHardwareSampleException(access, address, knownMask)
{
    public ushort Address { get; } = address;
}
