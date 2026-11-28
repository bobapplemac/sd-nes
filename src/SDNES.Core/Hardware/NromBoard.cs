using SDNES.Cartridges;

namespace SDNES.Hardware;

internal sealed class NromBoard
{
    private readonly AddressBus16 ppuUpperAddress;
    private readonly Signal ciramChipEnableN;
    private readonly Signal ciramA10;
    private readonly Signal chrChipEnableN = new() { Value = true };
    private readonly ushort ciramAddressSourceMask;

    public MaskRom PrgRom { get; }
    public MaskRom ChrRom { get; }

    public NromBoard(
        NromCartridge cartridge,
        AddressBus16 cpuAddress,
        DataBus8 cpuData,
        Signal romSelectN,
        AddressBus16 ppuUpperAddress,
        AddressBus16 ppuMemoryAddress,
        DataBus8 ppuAddressData,
        Signal ppuReadN,
        Signal ciramChipEnableN,
        Signal ciramA10)
    {
        this.ppuUpperAddress = ppuUpperAddress;
        this.ciramChipEnableN = ciramChipEnableN;
        this.ciramA10 = ciramA10;

        // NROM omits CPU A14 on a 16 KiB PRG chip. A 32 KiB chip connects it.
        // /ROMSEL selects PRG even for CPU writes, so the ROM can contend.
        PrgRom = new MaskRom(cartridge.PrgRom, cpuAddress, cpuData, romSelectN, outputEnableN: new Signal());
        ChrRom = new MaskRom(cartridge.ChrRom, ppuMemoryAddress, ppuAddressData, chrChipEnableN, ppuReadN);
        ciramAddressSourceMask = cartridge.Mirroring == NametableMirroring.Horizontal
            ? (ushort)0x0800
            : (ushort)0x0400;
    }

    public void DriveNametableAndChrSelectPins()
    {
        ushort upperAddress = ppuUpperAddress.Value;
        bool nametableSpace = (upperAddress & 0x2000) != 0;
        chrChipEnableN.Value = nametableSpace;
        ciramChipEnableN.Value = !nametableSpace;
        ciramA10.Value = (upperAddress & ciramAddressSourceMask) != 0;
    }
}
