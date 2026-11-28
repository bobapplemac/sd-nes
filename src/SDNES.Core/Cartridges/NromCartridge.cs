namespace SDNES.Cartridges;

public sealed class NromCartridge
{
    internal const int Nrom128PrgSize = 16 * 1024;
    internal const int Nrom256PrgSize = 32 * 1024;
    internal const int ChrRomSize = 8 * 1024;

    private readonly byte[] prgRom;
    private readonly byte[] chrRom;

    private NromCartridge(
        NromVariant variant, NametableMirroring mirroring, ReadOnlySpan<byte> prgRom, ReadOnlySpan<byte> chrRom)
    {
        Variant = variant;
        Mirroring = mirroring;
        this.prgRom = prgRom.ToArray();
        this.chrRom = chrRom.ToArray();
    }

    public NromVariant Variant { get; }
    public NametableMirroring Mirroring { get; }
    internal ReadOnlySpan<byte> PrgRom => prgRom;
    internal ReadOnlySpan<byte> ChrRom => chrRom;

    public static NromCartridge Create(
        NromVariant variant, NametableMirroring mirroring, ReadOnlySpan<byte> prgRom, ReadOnlySpan<byte> chrRom)
    {
        int requiredPrgSize = variant switch
        {
            NromVariant.Nrom128 => Nrom128PrgSize,
            NromVariant.Nrom256 => Nrom256PrgSize,
            _ => throw new ArgumentOutOfRangeException(nameof(variant))
        };
        if (mirroring is not (NametableMirroring.Horizontal or NametableMirroring.Vertical))
            throw new ArgumentOutOfRangeException(nameof(mirroring));
        if (prgRom.Length != requiredPrgSize)
            throw new ArgumentException($"{variant} requires {requiredPrgSize} PRG-ROM bytes.", nameof(prgRom));
        if (chrRom.Length != ChrRomSize)
            throw new ArgumentException($"NROM requires {ChrRomSize} CHR-ROM bytes.", nameof(chrRom));

        return new NromCartridge(variant, mirroring, prgRom, chrRom);
    }
}
