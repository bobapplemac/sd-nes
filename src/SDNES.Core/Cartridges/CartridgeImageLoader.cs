namespace SDNES.Cartridges;

public static class CartridgeImageLoader
{
    private const int HeaderSize = 16;

    public static NromCartridge Load(ReadOnlySpan<byte> image)
    {
        if (image.Length < HeaderSize)
            throw new InvalidDataException("The iNES/NES 2.0 header is truncated.");

        NromHeader header = ParseHeader(image[..HeaderSize]);
        if (image.Length != HeaderSize + header.PrgSize + header.ChrSize)
            throw new InvalidDataException("The image length does not match its PRG-ROM and CHR-ROM declarations.");

        return NromCartridge.Create(header.Variant, header.Mirroring,
            image.Slice(HeaderSize, header.PrgSize), image[(HeaderSize + header.PrgSize)..]);
    }

    public static NromCartridge Load(Stream image)
    {
        ArgumentNullException.ThrowIfNull(image);

        Span<byte> headerBytes = stackalloc byte[HeaderSize];
        ReadDeclaredBytes(image, headerBytes, "header");
        NromHeader header = ParseHeader(headerBytes);
        byte[] prgRom = new byte[header.PrgSize];
        byte[] chrRom = new byte[header.ChrSize];
        ReadDeclaredBytes(image, prgRom, "PRG-ROM");
        ReadDeclaredBytes(image, chrRom, "CHR-ROM");
        if (image.ReadByte() != -1)
            throw new InvalidDataException("The image contains data after its declared CHR-ROM.");

        return NromCartridge.Create(header.Variant, header.Mirroring, prgRom, chrRom);
    }

    private static NromHeader ParseHeader(ReadOnlySpan<byte> header)
    {
        if (!header[..4].SequenceEqual("NES\u001A"u8))
            throw new InvalidDataException("The iNES/NES 2.0 magic is missing.");

        byte flags6 = header[6];
        byte flags7 = header[7];
        int headerFormat = flags7 & 0x0C;
        bool nes20 = headerFormat == 0x08;
        if (!nes20 && (headerFormat != 0 || header[10..].ContainsAnyExcept((byte)0)))
            throw new NotSupportedException("The image uses an ambiguous or unsupported legacy header.");

        int mapper = (flags6 >> 4) | (flags7 & 0xF0);
        if (nes20)
            mapper |= (header[8] & 0x0F) << 8;

        if (mapper != 0)
            throw new NotSupportedException($"Mapper {mapper} is outside the initial NROM scope.");
        if (nes20 && (header[8] >> 4) != 0)
            throw new NotSupportedException("Only mapper 0 submapper 0 is supported.");
        if ((flags7 & 3) != 0)
            throw new NotSupportedException("Only the standard NES console type is supported.");
        if ((flags6 & 0x0E) != 0)
            throw new NotSupportedException("Battery RAM, trainers and four-screen mirroring are outside the supported NROM configurations.");

        if (nes20)
            ValidateNes20Extensions(header);
        else
            ValidateInesExtensions(header);

        int prgSize = ReadRomSize(header[4], nes20 ? header[9] & 0x0F : 0, NromCartridge.Nrom128PrgSize);
        int chrSize = ReadRomSize(header[5], nes20 ? header[9] >> 4 : 0, NromCartridge.ChrRomSize);
        NromVariant variant = prgSize switch
        {
            NromCartridge.Nrom128PrgSize => NromVariant.Nrom128,
            NromCartridge.Nrom256PrgSize => NromVariant.Nrom256,
            _ => throw new NotSupportedException($"NROM requires 16 or 32 KiB of PRG-ROM. Header declares {prgSize} bytes.")
        };
        if (chrSize != NromCartridge.ChrRomSize)
            throw new NotSupportedException($"NROM requires 8 KiB of CHR-ROM. Header declares {chrSize} bytes.");

        var mirroring = (flags6 & 1) == 0 ? NametableMirroring.Horizontal : NametableMirroring.Vertical;
        return new NromHeader(variant, mirroring, prgSize, chrSize);
    }

    private static void ValidateInesExtensions(ReadOnlySpan<byte> header)
    {
        if (header[8] != 0)
            throw new NotSupportedException("The iNES header declares PRG RAM.");
        if ((header[9] & 0xFE) != 0)
            throw new InvalidDataException("The iNES timing byte contains reserved bits.");
        if ((header[9] & 1) != 0)
            throw new NotSupportedException("The iNES header declares PAL-only timing.");
    }

    private static void ValidateNes20Extensions(ReadOnlySpan<byte> header)
    {
        if (header[10] != 0 || header[11] != 0)
            throw new NotSupportedException("The NES 2.0 header declares extra RAM or nonvolatile memory.");
        if ((header[12] & 0xFC) != 0 || header[13] != 0 || (header[14] & 0xFC) != 0 || (header[15] & 0xC0) != 0)
            throw new InvalidDataException("The NES 2.0 header contains reserved metadata bits for a standard console.");
        if (header[12] is not (0 or 2))
            throw new NotSupportedException("The NES 2.0 timing declaration does not include NTSC.");
        if (header[14] != 0 || header[15] > 1)
            throw new NotSupportedException("The NES 2.0 header declares miscellaneous ROMs or a different controller type.");
    }

    private static int ReadRomSize(byte lowSize, int highSize, int unitSize)
    {
        if (highSize != 0x0F)
            return ((highSize << 8) | lowSize) * unitSize;

        // NES 2.0 exponent notation is in bytes. Check before shifting.
        int exponent = lowSize >> 2;
        int multiplier = (lowSize & 3) * 2 + 1;
        if (exponent >= 31 || multiplier > (int.MaxValue >> exponent))
            throw new InvalidDataException("The NES 2.0 ROM size exceeds supported image lengths.");

        return multiplier << exponent;
    }

    private static void ReadDeclaredBytes(Stream image, Span<byte> destination, string section)
    {
        try
        {
            image.ReadExactly(destination);
        }
        catch (EndOfStreamException exception)
        {
            throw new InvalidDataException($"The cartridge image has a truncated {section}.", exception);
        }
    }

    private readonly record struct NromHeader(NromVariant Variant, NametableMirroring Mirroring, int PrgSize, int ChrSize);
}
