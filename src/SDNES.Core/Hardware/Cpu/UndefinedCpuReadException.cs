namespace SDNES.Hardware.Cpu;

internal sealed class UndefinedCpuReadException(ushort address, HardwareFaultSample sample, string access)
    : UndefinedHardwareSampleException(access, address, sample)
{
    public ushort Address { get; } = address;
}
