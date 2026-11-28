namespace SDNES.Hardware.Cpu;

internal sealed class UndefinedCpuReadException(ushort address, byte knownMask)
    : UndefinedHardwareSampleException("CPU read", address, knownMask)
{
    public ushort Address { get; } = address;
}
