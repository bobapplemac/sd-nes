namespace SDNES.Hardware;

internal sealed class MaskRom
{
    private readonly AddressBus16 address;
    private readonly Signal chipEnableN;
    private readonly Signal outputEnableN;
    private readonly DataBusDriver dataDriver;
    private readonly byte[] storage;
    private readonly int physicalAddressMask;

    public MaskRom(
        ReadOnlySpan<byte> contents,
        AddressBus16 address,
        DataBus8 dataBus,
        Signal chipEnableN,
        Signal outputEnableN)
    {
        if (contents.Length == 0 || contents.Length > 65536 || (contents.Length & (contents.Length - 1)) != 0)
            throw new ArgumentException("ROM size must fit the address bus and be a power of two.", nameof(contents));

        this.address = address;
        this.chipEnableN = chipEnableN;
        this.outputEnableN = outputEnableN;
        storage = contents.ToArray();
        physicalAddressMask = contents.Length - 1;
        dataDriver = dataBus.ConnectDriver();
    }

    public void EvaluatePins()
    {
        if (!chipEnableN.Value && !outputEnableN.Value)
            dataDriver.Drive(storage[address.Value & physicalAddressMask]);
        else
            dataDriver.Release();
    }

    public byte ReadPhysicalByte(int physicalAddress)
    {
        return storage[physicalAddress];
    }
}
