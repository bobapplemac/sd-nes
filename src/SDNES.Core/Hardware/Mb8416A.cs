namespace SDNES.Hardware;

// Fujitsu MB8416A, 2 KiB asynchronous SRAM used for WRAM and CIRAM.
internal sealed class Mb8416A(
    AddressBus16 address,
    DataBus8 dataBus,
    Signal chipEnableN,
    Signal outputEnableN,
    Signal writeEnableN)
{
    public const int Capacity = 2048;
    private const int PhysicalAddressMask = Capacity - 1;

    private readonly byte[] storage = new byte[Capacity];
    private readonly DataBusDriver dataDriver = dataBus.ConnectDriver();
    private bool writeWindowOpen;
    private int writeAddress;

    public void EvaluatePins()
    {
        int physicalAddress = address.Value & PhysicalAddressMask;
        bool writeEnabled = !chipEnableN.Value && !writeEnableN.Value;

        if (writeWindowOpen && !writeEnabled)
        {
            writeWindowOpen = false;
            // The new control pins close the window. Data still belongs to the old window.
            if (dataBus.KnownMask != byte.MaxValue)
                throw new UndefinedSramWriteException(writeAddress, dataBus.ReadFaultSample());

            storage[writeAddress] = dataBus.Value;
        }

        if (writeEnabled)
        {
            writeWindowOpen = true;
            writeAddress = physicalAddress;
        }

        if (!chipEnableN.Value && !outputEnableN.Value && writeEnableN.Value)
            dataDriver.Drive(storage[physicalAddress]);
        else
            dataDriver.Release();
    }

    public void CancelWriteWindow()
    {
        // Reset-induced pin release must not complete a write that never reached its boundary.
        writeWindowOpen = false;
    }

    public byte ReadPhysicalByte(int physicalAddress)
    {
        return storage[physicalAddress];
    }
}
