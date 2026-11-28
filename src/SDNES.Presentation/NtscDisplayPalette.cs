namespace SDNES.Presentation;

// A host display mapping for digital NTSC palette codes. The PPU produces no RGB values.
public static class NtscDisplayPalette
{
    private static readonly double[] ChromaLightness = [0.27, 0.46, 0.68, 0.83];
    private static readonly double[] ChromaSaturation = [0.80, 0.82, 0.80, 0.66];
    private static readonly byte[] NeutralSteps = [0x64, 0xAD, 0xF8, 0xFF];
    private static readonly byte[] DarkNeutralSteps = [0, 0, 0x46, 0xA8];
    private const double EmphasisAttenuation = 0.82;

    public static uint ToOpaqueArgb(byte paletteCode, byte emphasis)
    {
        if (paletteCode > 0x3F)
            throw new ArgumentOutOfRangeException(nameof(paletteCode));
        if (emphasis > 7)
            throw new ArgumentOutOfRangeException(nameof(emphasis));

        int luminance = paletteCode >> 4;
        int hue = paletteCode & 0x0F;
        double red;
        double green;
        double blue;
        if (hue is 0 or >= 13)
        {
            byte neutral = hue switch
            {
                0 => NeutralSteps[luminance],
                13 => DarkNeutralSteps[luminance],
                _ => 0
            };
            red = green = blue = neutral / 255.0;
        }
        else
        {
            // Twelve hues on a wheel, with code 1 near blue and code 6 near red.
            double hueSector = ((222 + (hue - 1) * 30) % 360) / 60.0;
            double lightness = ChromaLightness[luminance];
            double chroma = (1 - Math.Abs(2 * lightness - 1)) * ChromaSaturation[luminance];
            double intermediate = chroma * (1 - Math.Abs(hueSector % 2 - 1));
            (red, green, blue) = (int)hueSector switch
            {
                0 => (chroma, intermediate, 0.0),
                1 => (intermediate, chroma, 0.0),
                2 => (0.0, chroma, intermediate),
                3 => (0.0, intermediate, chroma),
                4 => (intermediate, 0.0, chroma),
                _ => (chroma, 0.0, intermediate)
            };
            double brightnessOffset = lightness - chroma / 2;
            red += brightnessOffset;
            green += brightnessOffset;
            blue += brightnessOffset;
        }

        return ApplyEmphasis(red, green, blue, emphasis);
    }

    // This display approximation attenuates the other two channels for each NTSC emphasis bit.
    internal static uint ApplyEmphasis(double red, double green, double blue, byte emphasis)
    {
        if ((emphasis & 1) != 0)
        {
            green *= EmphasisAttenuation;
            blue *= EmphasisAttenuation;
        }
        if ((emphasis & 2) != 0)
        {
            red *= EmphasisAttenuation;
            blue *= EmphasisAttenuation;
        }
        if ((emphasis & 4) != 0)
        {
            red *= EmphasisAttenuation;
            green *= EmphasisAttenuation;
        }

        return 0xFF000000U | (ToDisplayByte(red) << 16) | (ToDisplayByte(green) << 8) | ToDisplayByte(blue);
    }

    private static uint ToDisplayByte(double intensity) =>
        (uint)Math.Round(Math.Clamp(intensity, 0, 1) * 255, MidpointRounding.AwayFromZero);
}
