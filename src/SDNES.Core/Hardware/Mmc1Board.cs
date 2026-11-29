using SDNES.Cartridges;

namespace SDNES.Hardware;

internal sealed class Mmc1Board
{
    private readonly Mmc1Cartridge cartridge;
    private readonly DataBus8 cpuData;
    private readonly DataBusDriver cpuOutput;
    private readonly DataBusDriver chrOutput;
    private readonly byte[] batteryRam;
    private readonly Mmc1Registers mmc1 = new();
    private ushort? writeAddress;

    public Mmc1Board(Mmc1Cartridge cartridge, DataBus8 cpuData, DataBus8 ppuData)
    {
        this.cartridge = cartridge;
        this.cpuData = cpuData;
        cpuOutput = cpuData.ConnectDriver();
        chrOutput = ppuData.ConnectDriver();
        batteryRam = new byte[cartridge.BatteryRamSize];
    }

    public bool DrivesCpuData => cpuOutput.DriveMask == byte.MaxValue;
    public bool CiramA10(ushort ppuAddress) => mmc1.CiramA10(ppuAddress);

    public void SettleCpuPins(ushort address, bool m2, bool read, ulong edge)
    {
        bool ramSelected = address is >= 0x6000 and < 0x8000 &&
            batteryRam.Length != 0 && mmc1.RamEnabled;
        bool writing = m2 && !read && (address >= 0x8000 || ramSelected);
        if (!writing && writeAddress is ushort closing)
        {
            writeAddress = null;
            if (closing >= 0x8000)
            {
                if ((cpuData.KnownMask & 0x81) != 0x81)
                    throw new UndefinedHardwareSampleException("MMC1 serial write", closing, cpuData.ReadFaultSample());
                mmc1.CloseWrite(closing, cpuData.Value, edge);
            }
            else
            {
                int offset = closing & 0x1FFF;
                if (cpuData.KnownMask != byte.MaxValue)
                    throw new UndefinedSramWriteException(offset, cpuData.ReadFaultSample());
                batteryRam[offset] = cpuData.Value;
            }
        }

        if (writing)
            writeAddress = address;
        // MMC1 asserts PRG ROM /CE only for reads. Register writes cannot contend.
        if (m2 && read && address >= 0x8000)
        {
            int offset = mmc1.PrgAddress(address, cartridge.PrgRom.Length,
                fixedPrg: cartridge.Board == Mmc1BoardKind.Serom);
            cpuOutput.Drive(cartridge.ReadPrg(offset));
        }
        else if (m2 && read && ramSelected)
        {
            cpuOutput.Drive(batteryRam[address & 0x1FFF]);
        }
        else
        {
            cpuOutput.Release();
        }
    }

    public void SettleChrPins(ushort address, bool selected, bool read)
    {
        if (selected && read)
            chrOutput.Drive(cartridge.ReadChr(mmc1.ChrAddress(address, cartridge.ChrRom.Length)));
        else
            chrOutput.Release();
    }

    public void CancelWriteWindow() => writeAddress = null;
}
