namespace SDNES.Cartridges;

public static class CartridgeImageLoader
{
    private const int HeaderSize = 16;
    private const string TrailingDataMessage = "The image contains data after its declared CHR-ROM.";

    public static NromCartridge Load(ReadOnlySpan<byte> image)
    {
        if (image.Length < HeaderSize)
            throw TruncatedSection("header");

        NromHeader header = ParseHeader(image[..HeaderSize]);
        int chrRomOffset = HeaderSize + header.PrgSize;
        int declaredImageLength = chrRomOffset + header.ChrSize;
        if (image.Length < chrRomOffset)
            throw TruncatedSection("PRG-ROM");
        if (image.Length < declaredImageLength)
            throw TruncatedSection("CHR-ROM");
        if (image.Length > declaredImageLength)
            throw new InvalidDataException(TrailingDataMessage);

        return NromCartridge.Create(header.Variant, header.Mirroring,
            image[HeaderSize..chrRomOffset], image[chrRomOffset..]);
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
            throw new InvalidDataException(TrailingDataMessage);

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
        if (!nes20 && headerFormat != 0)
            throw new NotSupportedException("Header byte 7 declares an unsupported iNES format.");
        if (!nes20 && header[10..].ContainsAnyExcept((byte)0))
            throw new NotSupportedException("Nonzero legacy header bytes 10–15 make the iNES format ambiguous.");

        int mapper = (flags6 >> 4) | (flags7 & 0xF0);
        if (nes20)
            mapper |= (header[8] & 0x0F) << 8;

        if (mapper != 0)
            throw new NotSupportedException($"Mapper {mapper} is outside the initial NROM scope.");
        if (nes20 && (header[8] >> 4) != 0)
            throw new NotSupportedException("Only mapper 0 submapper 0 is supported.");
        if ((flags7 & 3) != 0)
            throw new NotSupportedException("Only the standard NES console type is supported.");
        if ((flags6 & 0x02) != 0)
            throw new NotSupportedException("Header byte 6 declares battery-backed memory.");
        if ((flags6 & 0x04) != 0)
            throw new NotSupportedException("Header byte 6 declares a trainer.");
        if ((flags6 & 0x08) != 0)
            throw new NotSupportedException("Header byte 6 declares four-screen mirroring.");

        if (nes20)
            ValidateNes20Extensions(header);
        else
            ValidateInesExtensions(header);

        int prgSize = ReadRomSize(header[4], nes20 ? header[9] & 0x0F : 0, NromCartridge.Nrom128PrgSize, "PRG-ROM");
        int chrSize = ReadRomSize(header[5], nes20 ? header[9] >> 4 : 0, NromCartridge.ChrRomSize, "CHR-ROM");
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
        if (header[10] != 0)
            throw new NotSupportedException("NES 2.0 byte 10 declares PRG RAM or nonvolatile memory.");
        if (header[11] != 0)
            throw new NotSupportedException("NES 2.0 byte 11 declares CHR RAM or nonvolatile memory.");
        if ((header[12] & 0xFC) != 0)
            throw new InvalidDataException("NES 2.0 timing byte 12 has reserved bits set.");
        if (header[12] is not (0 or 2))
            throw new NotSupportedException($"NES 2.0 timing mode {header[12]} from byte 12 excludes NTSC.");
        if (header[13] != 0)
            throw new InvalidDataException("NES 2.0 byte 13 must be zero for a standard console.");
        if ((header[14] & 0xFC) != 0)
            throw new InvalidDataException("NES 2.0 miscellaneous ROM byte 14 has reserved bits set.");
        if (header[14] != 0)
            throw new NotSupportedException($"NES 2.0 byte 14 declares {header[14]} miscellaneous ROMs.");
        if ((header[15] & 0x80) != 0)
            throw new InvalidDataException("NES 2.0 expansion device byte 15 has its reserved high bit set.");
        if (header[15] > 1)
            throw new NotSupportedException($"NES 2.0 byte 15 declares unsupported expansion device ${header[15]:X2}.");
    }

    private static int ReadRomSize(byte lowSize, int highSize, int unitSize, string section)
    {
        if (highSize != 0x0F)
            return ((highSize << 8) | lowSize) * unitSize;

        // NES 2.0 exponent notation is in bytes. Check before shifting.
        int exponent = lowSize >> 2;
        int multiplier = (lowSize & 3) * 2 + 1;
        if (exponent >= 31 || multiplier > (int.MaxValue >> exponent))
            throw new InvalidDataException($"The NES 2.0 {section} size exceeds supported image lengths.");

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
            throw TruncatedSection(section, exception);
        }
    }

    private static InvalidDataException TruncatedSection(string section, EndOfStreamException? cause = null) =>
        new($"The cartridge image has a truncated {section}.", cause);

    private readonly record struct NromHeader(NromVariant Variant, NametableMirroring Mirroring, int PrgSize, int ChrSize);
}
