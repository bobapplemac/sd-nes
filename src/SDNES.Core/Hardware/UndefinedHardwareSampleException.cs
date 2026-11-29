namespace SDNES.Hardware;

internal class UndefinedHardwareSampleException(string access, int? address, HardwareFaultSample sample)
    : InvalidOperationException(address is int location
        ? $"{access} at ${location:X4} has undefined data (known mask ${sample.KnownMask:X2})."
        : $"{access} has undefined data (known mask ${sample.KnownMask:X2}).")
{
    public string Access { get; } = access;
    public int? SampleAddress { get; } = address;
    public HardwareFaultSample Sample { get; } = sample;
    public byte KnownMask => Sample.KnownMask;
}
