namespace SDNES.Hardware;

internal class UndefinedHardwareSampleException(string access, int? address, byte knownMask)
    : InvalidOperationException(address is int location
        ? $"{access} at ${location:X4} has undefined data (known mask ${knownMask:X2})."
        : $"{access} has undefined data (known mask ${knownMask:X2}).")
{
    public string Access { get; } = access;
    public int? SampleAddress { get; } = address;
    public byte KnownMask { get; } = knownMask;
}
