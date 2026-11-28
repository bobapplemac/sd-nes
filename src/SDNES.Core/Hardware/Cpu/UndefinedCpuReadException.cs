namespace SDNES.Hardware.Cpu;

internal sealed class UndefinedCpuReadException(ushort address, byte knownMask)
    : InvalidOperationException($"CPU read at ${address:X4} has undefined data (known mask ${knownMask:X2}).")
{
    public ushort Address { get; } = address;
    public byte KnownMask { get; } = knownMask;
}
