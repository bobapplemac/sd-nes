using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Cartridges;
using SDNES.Hardware;
using SDNES.Observation;

namespace SDNES.Tests.Cartridges;

[TestClass]
public sealed class CartridgeImageTests
{
    [TestMethod]
    [DataRow(1, false)]
    [DataRow(1, true)]
    [DataRow(2, false)]
    [DataRow(2, true)]
    public void BothContainerFormatsAndExplicitInputsConstructIdenticalRomChips(int prgBanks, bool vertical)
    {
        byte[] legacy = MakeImage(prgBanks, vertical, nes20: false);
        byte[] nes20 = MakeImage(prgBanks, vertical, nes20: true);
        int prgSize = prgBanks * 16384;
        byte[] program = [
            0xA5, 0x00,       // LDA $00
            0xAD, 0xFF, 0xBF, // LDA $BFFF
            0x85, 0x00,       // STA $00
            0xAD, 0xFF, 0xFF, // LDA $FFFF
            0x85, 0x01,       // STA $01
            0x4C, 0x0C, 0x80  // JMP $800C
        ];
        program.CopyTo(legacy, 16);
        legacy[16 + prgSize - 4] = 0x00;
        legacy[16 + prgSize - 3] = 0x80;
        if (prgBanks == 2)
            legacy[16 + 16384 - 1] = 0x5A;
        legacy.AsSpan(16).CopyTo(nes20.AsSpan(16));
        nes20[12] = 2;
        nes20[15] = 1;
        using var stream = new MemoryStream(nes20);

        NromCartridge legacyCartridge = CartridgeImageLoader.Load(legacy);
        NromCartridge modernCartridge = CartridgeImageLoader.Load(stream);
        var explicitCartridge = NromCartridge.Create(
            prgBanks == 1 ? NromVariant.Nrom128 : NromVariant.Nrom256,
            vertical ? NametableMirroring.Vertical : NametableMirroring.Horizontal,
            legacy.AsSpan(16, prgSize), legacy.AsSpan(16 + prgSize));

        Assert.IsTrue(stream.CanRead);
        byte lowerPrgSentinel = prgBanks == 1 ? (byte)0x3C : (byte)0x5A;
        TraceRecord[] explicitPinTrace = CaptureCpuPins(explicitCartridge, lowerPrgSentinel);
        foreach (NromCartridge cartridge in new[] { legacyCartridge, modernCartridge })
        {
            Assert.AreEqual(explicitCartridge.Variant, cartridge.Variant);
            Assert.AreEqual(explicitCartridge.Mirroring, cartridge.Mirroring);
            Assert.IsTrue(explicitCartridge.PrgRom.SequenceEqual(cartridge.PrgRom));
            Assert.IsTrue(explicitCartridge.ChrRom.SequenceEqual(cartridge.ChrRom));
            CollectionAssert.AreEqual(explicitPinTrace, CaptureCpuPins(cartridge, lowerPrgSentinel));
        }

        var board = new Motherboard(modernCartridge);
        Assert.AreEqual((byte)0xA5, board.Cartridge!.PrgRom.ReadPhysicalByte(0));
        Assert.AreEqual((byte)0xC7, board.Cartridge.ChrRom.ReadPhysicalByte(0));
    }

    [TestMethod]
    [DataRow(1, 0)]
    [DataRow(2, 1)]
    public void StreamLoaderReadsShortChunksWithoutSeekingAndReportsTrailingData(int prgBanks, int trailingBytes)
    {
        byte[] image = MakeImage(prgBanks, vertical: true, nes20: prgBanks == 2);
        using var stream = new ShortReadStream(trailingBytes == 0 ? image : [.. image, 0]);
        if (trailingBytes != 0)
        {
            var error = Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load(stream));
            StringAssert.Contains(error.Message, "after its declared CHR-ROM");
        }
        else
        {
            NromCartridge cartridge = CartridgeImageLoader.Load(stream);
            Assert.AreEqual((byte)0x3C, cartridge.PrgRom[^1]);
            Assert.AreEqual((byte)0x96, cartridge.ChrRom[^1]);
        }
        Assert.IsTrue(stream.CanRead);
    }

    [TestMethod]
    [DataRow(10, 1, "byte 10", false)]
    [DataRow(11, 1, "byte 11", false)]
    [DataRow(12, 1, "byte 12", false)]
    [DataRow(12, 4, "byte 12", true)]
    [DataRow(13, 1, "byte 13", true)]
    [DataRow(14, 1, "byte 14", false)]
    [DataRow(14, 4, "byte 14", true)]
    [DataRow(15, 0x41, "byte 15", false)]
    [DataRow(15, 0x80, "byte 15", true)]
    public void Nes20ReportsTheSpecificUnsupportedOrMalformedField(int byteIndex, int value, string field, bool malformed)
    {
        byte[] image = MakeImage(1, vertical: false, nes20: true);
        image[byteIndex] = (byte)value;
        Exception error = malformed
            ? Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load(image))
            : Assert.ThrowsExactly<NotSupportedException>(() => CartridgeImageLoader.Load(image));
        StringAssert.Contains(error.Message, field);
    }

    [TestMethod]
    public void Nes20ExponentEncodingIsInBytes()
    {
        byte[] image = MakeImage(2, vertical: false, nes20: true);
        image[4] = 15 << 2; // 32768 bytes
        image[5] = 13 << 2; // 8192 bytes
        image[9] = 0xFF;

        NromCartridge cartridge = CartridgeImageLoader.Load(image);

        Assert.AreEqual(NromVariant.Nrom256, cartridge.Variant);
        Assert.AreEqual(32768, cartridge.PrgRom.Length);
        Assert.AreEqual(8192, cartridge.ChrRom.Length);
    }

    [TestMethod]
    public void ImageRejectsMalformedLengthsAndUnsupportedBoards()
    {
        byte[] image = MakeImage(1, vertical: false, nes20: true);
        Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load(image[..15]));
        Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load(image[..^1]));
        Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load([.. image, 0]));

        image[0] = 0;
        Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load(image));
        image[0] = (byte)'N';

        image[6] = 0x10;
        Assert.ThrowsExactly<NotSupportedException>(() => CartridgeImageLoader.Load(image));
        image[6] = 0x04;
        Assert.ThrowsExactly<NotSupportedException>(() => CartridgeImageLoader.Load(image));
        image[6] = 0;

        image[8] = 0x10;
        Assert.ThrowsExactly<NotSupportedException>(() => CartridgeImageLoader.Load(image));
        image[8] = 0;

        image[4] = 0xFF;
        image[9] = 0x0F;
        Assert.ThrowsExactly<InvalidDataException>(() => CartridgeImageLoader.Load(image));
    }

    [TestMethod]
    public void ExplicitConstructionRejectsInvalidInputsAndCopiesTheProvidedBytes()
    {
        byte[] prg = new byte[16384];
        byte[] chr = new byte[8192];
        prg[0] = 0xA5;
        chr[0] = 0xC7;
        var cartridge = NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Horizontal, prg, chr);
        prg[0] = 0;
        chr[0] = 0;

        Assert.AreEqual((byte)0xA5, cartridge.PrgRom[0]);
        Assert.AreEqual((byte)0xC7, cartridge.ChrRom[0]);
        Assert.ThrowsExactly<ArgumentException>(() =>
            NromCartridge.Create(NromVariant.Nrom256, NametableMirroring.Horizontal, prg, chr));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            NromCartridge.Create(NromVariant.Nrom128, (NametableMirroring)2, prg, chr));
    }

    private static TraceRecord[] CaptureCpuPins(NromCartridge cartridge, byte lowerPrgSentinel)
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(cartridge);
        machine.PowerOn();
        using TraceCapture trace = machine.CreateTraceCapture(
            ["Board.CpuAddress", "Board.CpuData", "Board.CartridgeRomSelectN", "Board.WramChipEnableN", "Rp2A03G.Read"],
            512);

        Assert.IsNull(machine.StepEdges(750).Fault);
        CollectionAssert.AreEqual(new[] { lowerPrgSentinel, (byte)0x3C },
            machine.InspectPhysicalMemory(MemoryRegion.Wram, 0, 2).Bytes.ToArray());
        ObservationBatch<TraceRecord> batch = trace.ReadAvailable();
        Assert.AreEqual(0UL, batch.DroppedCount);
        return batch.Records.ToArray();
    }

    private sealed class ShortReadStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, 3)]);
    }

    private static byte[] MakeImage(int prgBanks, bool vertical, bool nes20)
    {
        int prgSize = prgBanks * 16384;
        byte[] image = new byte[16 + prgSize + 8192];
        "NES\u001A"u8.CopyTo(image);
        image[4] = (byte)prgBanks;
        image[5] = 1;
        image[6] = vertical ? (byte)1 : (byte)0;
        image[7] = nes20 ? (byte)8 : (byte)0;
        image[16] = 0xA5;
        image[16 + prgSize - 1] = 0x3C;
        image[16 + prgSize] = 0xC7;
        image[^1] = 0x96;
        return image;
    }
}
