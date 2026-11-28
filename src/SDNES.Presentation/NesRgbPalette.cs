namespace SDNES.Presentation;

public sealed class NesRgbPalette
{
    private const int ColorsPerBank = 64;
    private const int EmphasisBanks = 8;
    private const int BasePaletteBytes = ColorsPerBank * 3;
    public const int FullPaletteBytes = BasePaletteBytes * EmphasisBanks;

    private readonly uint[] opaqueArgb;

    private NesRgbPalette(uint[] opaqueArgb) => this.opaqueArgb = opaqueArgb;

    public static NesRgbPalette SdNes { get; } = CreateSdNesPalette();

    public static NesRgbPalette FromPal(ReadOnlySpan<byte> rgb)
    {
        if (rgb.Length is not (BasePaletteBytes or FullPaletteBytes))
            throw new InvalidDataException("An NES .pal file must contain exactly 192 or 1536 bytes of RGB data.");

        var colors = new uint[ColorsPerBank * EmphasisBanks];
        for (int index = 0; index < colors.Length; index++)
        {
            int rgbOffset = 3 * (rgb.Length == BasePaletteBytes ? index % ColorsPerBank : index);
            byte red = rgb[rgbOffset];
            byte green = rgb[rgbOffset + 1];
            byte blue = rgb[rgbOffset + 2];
            int emphasis = index / ColorsPerBank;
            // A 64-color file specifies no emphasis banks. Use the SD-NES display approximation for those banks.
            colors[index] = rgb.Length == BasePaletteBytes && emphasis != 0
                ? NtscDisplayPalette.ApplyEmphasis(red / 255.0, green / 255.0, blue / 255.0, (byte)emphasis)
                : 0xFF000000U | ((uint)red << 16) | ((uint)green << 8) | blue;
        }
        return new NesRgbPalette(colors);
    }

    public uint ToOpaqueArgb(byte paletteCode, byte emphasis)
    {
        if (paletteCode >= ColorsPerBank)
            throw new ArgumentOutOfRangeException(nameof(paletteCode));
        if (emphasis >= EmphasisBanks)
            throw new ArgumentOutOfRangeException(nameof(emphasis));
        return opaqueArgb[emphasis * ColorsPerBank + paletteCode];
    }

    private static NesRgbPalette CreateSdNesPalette()
    {
        var colors = new uint[ColorsPerBank * EmphasisBanks];
        for (byte emphasis = 0; emphasis < EmphasisBanks; emphasis++)
        for (byte code = 0; code < ColorsPerBank; code++)
            colors[emphasis * ColorsPerBank + code] = NtscDisplayPalette.ToOpaqueArgb(code, emphasis);
        return new NesRgbPalette(colors);
    }
}
