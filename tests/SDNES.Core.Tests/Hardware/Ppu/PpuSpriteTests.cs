using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware.Ppu;

namespace SDNES.Tests.Hardware.Ppu;

public sealed partial class PpuRegisterAndTimingTests
{
    [TestMethod]
    public void OamAddressWriteDuringSpriteIdleSeedsTheNextEvaluation()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        fixture.WriteRegister(3, 0x29);
        fixture.WriteRegister(4, 0xA5);
        fixture.WriteRegister(3, 0);
        fixture.WriteRegister(1, 0x08);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 310);

        Assert.AreEqual((0, 310), (fixture.Ppu.Scanline, fixture.Ppu.Dot));
        fixture.WriteRegister(3, 0x29);
        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0, fixture.Ppu.OamAddress);

        fixture.AdvanceDots(14);
        Assert.AreEqual((0, 325), (fixture.Ppu.Scanline, fixture.Ppu.Dot));
        byte[] primaryOamBeforeWrite = Enumerable.Range(0, 256).Select(fixture.Ppu.ReadPhysicalOam).ToArray();
        fixture.WriteRegister(3, 0x29);
        fixture.AdvanceDots(341 - 325 + 65);

        Assert.AreEqual((1, 65), (fixture.Ppu.Scanline, fixture.Ppu.Dot));
        Assert.AreEqual((byte)0x29, fixture.Ppu.OamAddress);
        Assert.AreEqual((byte)0xA5, fixture.ReadRegister(4));
        CollectionAssert.AreEqual(primaryOamBeforeWrite,
            Enumerable.Range(0, 256).Select(fixture.Ppu.ReadPhysicalOam).ToArray());
    }

    [TestMethod]
    public void OamDataAlternatesBetweenPrimaryAndSecondaryAfterEvaluationWraps()
    {
        const byte lastRejectedSpriteY = 0xE3;
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        for (int sprite = 0; sprite < 64; sprite++)
        {
            fixture.WriteRegister(3, (byte)(sprite * 4));
            fixture.WriteRegister(4, sprite < 2 ? (byte)0 : lastRejectedSpriteY);
        }
        fixture.WriteRegister(3, 0);
        fixture.WriteRegister(1, 0x08);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 205);

        Assert.AreEqual((0, 205), (fixture.Ppu.Scanline, fixture.Ppu.Dot));
        Assert.AreEqual(lastRejectedSpriteY, fixture.Ppu.ReadPhysicalSecondaryOam(8));
        Assert.AreEqual((byte)0, fixture.ReadRegister(4));
        fixture.AdvanceDots(1);
        Assert.AreEqual(lastRejectedSpriteY, fixture.ReadRegister(4));
        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0, fixture.ReadRegister(4));
        fixture.AdvanceDots(1);
        Assert.AreEqual(lastRejectedSpriteY, fixture.ReadRegister(4));
        Assert.AreEqual(lastRejectedSpriteY, fixture.Ppu.ReadPhysicalSecondaryOam(8));
    }

    [TestMethod]
    public void OutOfRangeMisalignedOamCandidateRealignsTheNextSpriteAddress()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        fixture.WriteRegister(3, 0x01);
        fixture.WriteRegister(4, 0x80);
        fixture.WriteRegister(3, 0x04);
        fixture.WriteRegister(4, 0x20);
        fixture.WriteRegister(4, 0x40);
        fixture.WriteRegister(1, 0x08);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 64);
        fixture.WriteRegister(3, 0x01);
        fixture.AdvanceDots(1);
        Assert.AreEqual((0, 65), (fixture.Ppu.Scanline, fixture.Ppu.Dot));
        Assert.AreEqual((byte)0x80, fixture.ReadRegister(4));

        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0x04, fixture.Ppu.OamAddress);
        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0x20, fixture.ReadRegister(4));
    }

    [TestMethod]
    [DataRow((byte)0x00, (byte)0x05)]
    [DataRow((byte)0x40, (byte)0x04)]
    public void LastCopiedSpriteByteQualifiesRealignmentOfAMisalignedOamAddress(
        byte copiedX, byte expectedNextAddress)
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        fixture.WriteRegister(3, 0x04);
        fixture.WriteRegister(4, copiedX);
        fixture.WriteRegister(1, 0x08);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 64);
        fixture.WriteRegister(3, 0x01);

        fixture.AdvanceDots(8);
        Assert.AreEqual((0, 72), (fixture.Ppu.Scanline, fixture.Ppu.Dot));
        Assert.AreEqual(copiedX, fixture.Ppu.ReadPhysicalSecondaryOam(3));
        Assert.AreEqual(expectedNextAddress, fixture.Ppu.OamAddress);
    }

    [TestMethod]
    [DataRow(338)]
    [DataRow(340)]
    public void ForcedBlankingOnEitherSideOfDot339ExposesTheCurrentSpriteCounterGate(int disableAfterDot)
    {
        const int spriteX = 128;
        const int blankedVisibleDots = 16;
        var fixture = SpriteFixture(spriteX, attributes: 0, mask: 0x1E);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + disableAfterDot);
        Assert.AreEqual(0, fixture.Ppu.Scanline);
        Assert.AreEqual(disableAfterDot, fixture.Ppu.Dot);
        // Both writes follow the sprite fetch. Only the earlier write covers dot 339.
        fixture.WriteRegister(1, 0);
        fixture.AdvanceDots(341 - disableAfterDot + blankedVisibleDots);
        Assert.AreEqual(1, fixture.Ppu.Scanline);
        Assert.AreEqual(blankedVisibleDots, fixture.Ppu.Dot);
        Assert.IsFalse(fixture.Ppu.RenderingEnabled);
        fixture.WriteRegister(1, 0x1E);

        int firstSpritePixel = -1;
        for (int x = blankedVisibleDots; x < 255; x++)
        {
            fixture.AdvanceDots(1);
            if (fixture.Ppu.PixelAtThisEdge is { Color: 0x25 } pixel)
            {
                firstSpritePixel = pixel.X;
                break;
            }
        }

        // The baseline currently pauses X countdown while rendering is masked.
        // Keep the two inputs distinct for the pending dot-339 gate decision.
        Assert.AreEqual(spriteX + blankedVisibleDots, firstSpritePixel);
    }

    [TestMethod]
    public void PreRenderFetchExposesWhetherStaleSecondaryOamSuppliesTheTile()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        byte[] oam = OffscreenOam();
        oam[0] = 239;
        oam[1] = 1;
        oam[2] = 0;
        oam[3] = 8;
        LoadPrimaryOam(fixture, oam);
        fixture.WriteRegister(1, 0x14);

        // Evaluation on line 239 left the sprite in secondary OAM. The pre-render
        // line has no new evaluation before its first sprite pattern fetch.
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 261 * 341 + 261);
        Assert.AreEqual(261, fixture.Ppu.Scanline);
        Assert.AreEqual(261, fixture.Ppu.Dot);
        Assert.AreEqual((byte)239, fixture.Ppu.ReadPhysicalSecondaryOam(0));
        Assert.AreEqual((byte)1, fixture.Ppu.ReadPhysicalSecondaryOam(1));
        Assert.AreEqual((byte)8, fixture.Ppu.ReadPhysicalSecondaryOam(3));
        Assert.IsTrue(fixture.Board.PpuAle.Value);

        // The current model suppresses the pre-render slot and fetches tile $FF.
        Assert.AreEqual((ushort)0x0FF0, fixture.Board.PpuMemoryAddress.Value);
        fixture.AdvanceDots(2);
        Assert.AreEqual((ushort)0x0FF8, fixture.Board.PpuMemoryAddress.Value);
    }

    [TestMethod]
    public void EvaluationReadsPrimaryAndWritesSecondaryOnAlternatingDots()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        byte[] oam = OffscreenOam();
        for (int sprite = 0; sprite < 8; sprite++)
        {
            oam[sprite * 4] = 0;
            oam[sprite * 4 + 1] = (byte)(sprite + 0x10);
        }
        oam[9 * 4 + 1] = 0; // An out-of-range ninth Y moves the next comparison to a tile byte.
        LoadPrimaryOam(fixture, oam);
        fixture.WriteRegister(1, 0x18);

        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 64);
        Assert.AreEqual(byte.MaxValue, fixture.ReadRegister(4));
        Assert.AreEqual(byte.MaxValue, fixture.Ppu.ReadPhysicalSecondaryOam(0));

        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0, fixture.ReadRegister(4));
        Assert.AreEqual(byte.MaxValue, fixture.Ppu.ReadPhysicalSecondaryOam(0));
        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0, fixture.Ppu.ReadPhysicalSecondaryOam(0));

        fixture.AdvanceDots(130 - fixture.Ppu.Dot);
        Assert.IsFalse(fixture.Ppu.SpriteOverflow);
        Assert.AreEqual((byte)0x17, fixture.Ppu.ReadPhysicalSecondaryOam(29));
        fixture.AdvanceDots(2);
        Assert.IsTrue(fixture.Ppu.SpriteOverflow);
    }

    [TestMethod]
    [DataRow(0, 0x00, 0x1E, 0x25, true)]
    [DataRow(0, 0x20, 0x1E, 0x11, true)]
    [DataRow(0, 0x00, 0x18, 0x0F, false)]
    [DataRow(0, 0x00, 0x1C, 0x25, false)]
    [DataRow(254, 0x00, 0x1E, 0x25, true)]
    [DataRow(255, 0x00, 0x1E, 0x25, false)]
    public void SpriteZeroComparisonUsesOpaquePixelsAfterClippingAndIgnoresX255(
        int x, int attributes, int mask, int selectedColor, bool expectedHit)
    {
        var fixture = SpriteFixture((byte)x, (byte)attributes, (byte)mask);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 341 + x + 1);

        Assert.AreEqual(new DigitalPixel((byte)x, 1, (byte)selectedColor, 0), fixture.Ppu.PixelAtThisEdge);
        Assert.IsFalse(fixture.Ppu.SpriteZeroHit);
        fixture.StepPpuEdge();
        Assert.IsNull(fixture.Ppu.PixelAtThisEdge);
        for (int transition = 0; transition < 7; transition++)
            fixture.StepPpuEdge();
        Assert.AreEqual(expectedHit, fixture.Ppu.SpriteZeroHit);
    }

    [TestMethod]
    public void HigherPriorityBehindBackgroundSpriteStillHidesTheNextSprite()
    {
        var fixture = SpriteFixture(x: 8, attributes: 0x20, mask: 0x1E, overlap: true);
        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 341 + 9);

        Assert.AreEqual(new DigitalPixel(8, 1, 0x11, 0), fixture.Ppu.PixelAtThisEdge);
        fixture.AdvanceDots(1);
        Assert.IsTrue(fixture.Ppu.SpriteZeroHit);
    }

    [TestMethod]
    public void TallFlippedSpriteFetchUsesTheSelectedBankAndBottomRow()
    {
        byte[] chr = new byte[8192];
        chr[0x1037] = 0x01; // Vertical flip selects the last row. Horizontal flip starts at bit 0.
        var fixture = new PpuFixture(chrRom: chr);
        fixture.AdvanceDots(261 * 341 + 1);
        byte[] oam = OffscreenOam();
        oam[0] = 0;
        oam[1] = 3;
        oam[2] = 0xC0;
        oam[3] = 0;
        LoadPrimaryOam(fixture, oam);
        WritePpuByte(fixture, 0x3F11, 0x27);
        fixture.WriteRegister(0, 0x20);
        fixture.WriteRegister(1, 0x14);

        fixture.AdvanceDots(341 - fixture.Ppu.Dot + 261);
        Assert.AreEqual((ushort)0x1037, fixture.Board.PpuMemoryAddress.Value);
        Assert.IsTrue(fixture.Board.PpuAle.Value);
        fixture.AdvanceDots(2);
        Assert.AreEqual((ushort)0x103F, fixture.Board.PpuMemoryAddress.Value);

        fixture.AdvanceDots(342 - fixture.Ppu.Dot);
        Assert.AreEqual(new DigitalPixel(0, 1, 0x27, 0), fixture.Ppu.PixelAtThisEdge);
    }

    private static PpuFixture SpriteFixture(byte x, byte attributes, byte mask, bool overlap = false)
    {
        byte[] chr = new byte[8192];
        Array.Fill(chr, byte.MaxValue, 0, 8); // Opaque background tile zero on each row.
        chr[0x10] = 0x80;
        var fixture = new PpuFixture(chrRom: chr);
        fixture.AdvanceDots(261 * 341 + 1);
        byte[] oam = OffscreenOam();
        oam[0] = 0;
        oam[1] = 1;
        oam[2] = attributes;
        oam[3] = x;
        if (overlap)
        {
            oam[4] = 0;
            oam[5] = 1;
            oam[6] = 1;
            oam[7] = x;
        }
        LoadPrimaryOam(fixture, oam);
        WritePpuByte(fixture, 0x3F00, 0x0F);
        WritePpuByte(fixture, 0x3F01, 0x11);
        WritePpuByte(fixture, 0x3F11, 0x25);
        WritePpuByte(fixture, 0x3F15, 0x35);
        fixture.WriteRegister(5, 0);
        fixture.WriteRegister(5, 0);
        fixture.WriteRegister(1, mask);
        return fixture;
    }

    private static byte[] OffscreenOam()
    {
        byte[] contents = new byte[256];
        Array.Fill(contents, byte.MaxValue);
        return contents;
    }

    private static void LoadPrimaryOam(PpuFixture fixture, byte[] contents)
    {
        fixture.WriteRegister(3, 0);
        foreach (byte value in contents)
            fixture.WriteRegister(4, value);
    }
}
