using SDNES.Cartridges;

namespace SDNES.Performance;

public static class BenchmarkFixture
{
    public static byte[] MakeNromImage()
    {
        var image = new byte[16 + 16_384 + 8_192];
        "NES\x1A"u8.CopyTo(image);
        image[4] = image[5] = 1;
        byte[] program =
        [
            0x78,                         // SEI
            0xA9, 0, 0x8D, 0x00, 0x20,   // Disable NMI and rendering.
            0x8D, 0x01, 0x20,
            0x2C, 0x02, 0x20, 0x10, 0xFB, // Wait for two vblanks before writing PPU registers.
            0x2C, 0x02, 0x20, 0x10, 0xFB,
            0xA9, 0x3F, 0x8D, 0x06, 0x20, 0xA9, 0, 0x8D, 0x06, 0x20,
            0xA9, 0x0F, 0x8D, 0x07, 0x20, 0xA9, 0x21, 0x8D, 0x07, 0x20,
            0xA9, 0, 0x8D, 0x05, 0x20, 0x8D, 0x05, 0x20,
            0xA9, 1, 0x8D, 0x15, 0x40,   // Enable a continuous pulse on channel 1.
            0xA9, 0xBF, 0x8D, 0x00, 0x40, 0xA9, 0xFD, 0x8D, 0x02, 0x40,
            0xA9, 0xF8, 0x8D, 0x03, 0x40,
            0xA9, 0x1E, 0x8D, 0x01, 0x20  // Enable backgrounds and sprites.
        ];
        program.CopyTo(image, 16);
        int loop = 16 + program.Length;
        image[loop] = 0x4C;
        image[loop + 1] = (byte)program.Length;
        image[loop + 2] = 0x80;
        image[16 + 0x3FFD] = 0x80;
        for (int row = 0; row < 8; row++)
            image[16 + 16_384 + row] = row % 2 == 0 ? (byte)0xAA : (byte)0x55;
        return image;
    }

    public static NromCartridge Cartridge() => CartridgeImageLoader.Load(MakeNromImage());
}
