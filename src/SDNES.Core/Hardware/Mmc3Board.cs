using SDNES.Cartridges;

namespace SDNES.Hardware;

internal sealed class Mmc3Board
{
    private readonly Mmc3Cartridge cartridge;
    private readonly Mmc3Registers mmc3;
    private readonly DataBus8 cpuData;
    private readonly DataBus8 ppuData;
    private readonly DataBusDriver cpuOutput;
    private readonly DataBusDriver chrOutput;
    private readonly byte[] prgRam;
    private readonly byte[] chrRam;
    private ushort? cpuWrite;
    private int? chrWrite;
    private bool previousM2;

    public Mmc3Board(Mmc3Cartridge cartridge, DataBus8 cpuData, DataBus8 ppuData)
    {
        this.cartridge = cartridge;
        this.cpuData = cpuData;
        this.ppuData = ppuData;
        mmc3 = new(cartridge.AlternateIrq, cartridge.InitialMirroring == NametableMirroring.Horizontal);
        cpuOutput = cpuData.ConnectDriver();
        chrOutput = ppuData.ConnectDriver();
        prgRam = new byte[cartridge.PrgRamSize];
        chrRam = new byte[cartridge.ChrRamSize];
    }

    public bool DrivesCpuData => cpuOutput.DriveMask == byte.MaxValue;
    internal byte ReadPrgRamByte(int offset) => prgRam[offset];
    public bool IrqN => mmc3.IrqN;
    public bool CiramA10(ushort address) => mmc3.CiramA10(address);
    public void SetPpuAddress(ushort upper) => mmc3.SetA12((upper & 0x1000) != 0);

    public void SettleCpuPins(ushort address, bool m2, bool accessSelected, bool read)
    {
        if (previousM2 && !m2)
            mmc3.M2Falling();
        previousM2 = m2;

        bool ramSelected = address is >= 0x6000 and < 0x8000 && prgRam.Length != 0 && mmc3.RamEnabled;
        bool writing = accessSelected && !read && (address >= 0x8000 || (ramSelected && mmc3.RamWritable));
        if (!writing && cpuWrite is ushort closing)
        {
            cpuWrite = null;
            if (cpuData.KnownMask != byte.MaxValue)
                throw new UndefinedHardwareSampleException("MMC3 CPU write", closing, cpuData.ReadFaultSample());
            if (closing >= 0x8000)
                mmc3.Write(closing, cpuData.Value);
            else
                prgRam[closing & 0x1FFF] = cpuData.Value;
        }
        if (writing)
            cpuWrite = address;

        if (accessSelected && read && address >= 0x8000)
            cpuOutput.Drive(cartridge.ReadPrg(mmc3.PrgAddress(address, cartridge.PrgRom.Length)));
        else if (accessSelected && read && ramSelected)
            cpuOutput.Drive(prgRam[address & 0x1FFF]);
        else
            cpuOutput.Release();
    }

    public void SettleChrPins(ushort address, bool selected, bool read, bool write)
    {
        int size = chrRam.Length == 0 ? cartridge.ChrRom.Length : chrRam.Length;
        int offset = mmc3.ChrAddress(address, size);
        if (selected && write && chrRam.Length != 0)
            chrWrite = offset;
        else if (chrWrite is int closing)
        {
            chrWrite = null;
            if (ppuData.KnownMask != byte.MaxValue)
                throw new UndefinedSramWriteException(closing, ppuData.ReadFaultSample());
            chrRam[closing] = ppuData.Value;
        }

        if (selected && read)
            chrOutput.Drive(chrRam.Length == 0 ? cartridge.ReadChr(offset) : chrRam[offset]);
        else
            chrOutput.Release();
    }

    public void CancelWriteWindows()
    {
        cpuWrite = null;
        chrWrite = null;
    }
}
