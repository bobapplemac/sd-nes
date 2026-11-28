using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Cartridges;
using SDNES.Hardware;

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
        nes20[12] = 2;
        nes20[15] = 1;
        using var stream = new MemoryStream(nes20);

        NromCartridge legacyCartridge = CartridgeImageLoader.Load(legacy);
        NromCartridge modernCartridge = CartridgeImageLoader.Load(stream);
        int prgSize = prgBanks * 16384;
        var explicitCartridge = NromCartridge.Create(
            prgBanks == 1 ? NromVariant.Nrom128 : NromVariant.Nrom256,
            vertical ? NametableMirroring.Vertical : NametableMirroring.Horizontal,
            legacy.AsSpan(16, prgSize), legacy.AsSpan(16 + prgSize));

        Assert.IsTrue(stream.CanRead);
        foreach (NromCartridge cartridge in new[] { legacyCartridge, modernCartridge })
        {
            Assert.AreEqual(explicitCartridge.Variant, cartridge.Variant);
            Assert.AreEqual(explicitCartridge.Mirroring, cartridge.Mirroring);
            Assert.IsTrue(explicitCartridge.PrgRom.SequenceEqual(cartridge.PrgRom));
            Assert.IsTrue(explicitCartridge.ChrRom.SequenceEqual(cartridge.ChrRom));
        }

        var board = new Motherboard(modernCartridge);
        Assert.AreEqual((byte)0xA5, board.Cartridge!.PrgRom.ReadPhysicalByte(0));
        Assert.AreEqual((byte)0xC7, board.Cartridge.ChrRom.ReadPhysicalByte(0));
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
