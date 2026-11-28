namespace SDNES.Presentation;

public sealed record NesPalettePreset(string Id, string Name, NesRgbPalette Colors);

public static class BuiltInNesPalettes
{
    public static NesPalettePreset Default { get; } = new("persune-2c02g-us", "Persune 2C02G (US)",
        ReadPalette("2C02G_U_wiki.pal"));

    public static IReadOnlyList<NesPalettePreset> All { get; } = Array.AsReadOnly<NesPalettePreset>(
    [
        new("sd-nes", "SD-NES", NesRgbPalette.SdNes),
        Default,
        new("persune-gvusb2-ntsc-m", "Persune GV-USB2 (NTSC-M)",
            ReadPalette("2C02G_aps_ela_NTSC_persune_GVUSB2_NTSC_M.pal"))
    ]);

    private static NesRgbPalette ReadPalette(string fileName)
    {
        using Stream stream = typeof(BuiltInNesPalettes).Assembly.GetManifestResourceStream(
            $"SDNES.Presentation.Palettes.{fileName}")
            ?? throw new InvalidOperationException($"Missing bundled palette {fileName}.");
        var rgb = new byte[NesRgbPalette.FullPaletteBytes];
        stream.ReadExactly(rgb);
        if (stream.ReadByte() != -1)
            throw new InvalidDataException($"Unexpected data after the final emphasis bank of {fileName}.");
        return NesRgbPalette.FromPal(rgb);
    }
}
