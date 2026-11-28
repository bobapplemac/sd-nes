using System.Security.Cryptography;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class NesRgbPaletteTests
{
    [TestMethod]
    public void DefaultUsesPersuneUsAndRetainsTheSavedSdNesPresetId()
    {
        Assert.AreEqual("persune-2c02g-us", BuiltInNesPalettes.Default.Id);
        Assert.AreSame(BuiltInNesPalettes.Default,
            BuiltInNesPalettes.All.Single(preset => preset.Id == "persune-2c02g-us"));
        Assert.AreSame(NesRgbPalette.SdNes,
            BuiltInNesPalettes.All.Single(preset => preset.Id == "sd-nes").Colors);
    }

    [TestMethod]
    public void BasePalettePreservesRgbAndDerivesNtscEmphasis()
    {
        var rgb = new byte[192];
        rgb[0] = 0x12;
        rgb[1] = 0x34;
        rgb[2] = 0x56;
        rgb[^3] = rgb[^2] = rgb[^1] = 0xFF;
        NesRgbPalette palette = NesRgbPalette.FromPal(rgb);
        Assert.AreEqual(0xFF123456U, palette.ToOpaqueArgb(0, 0));
        Assert.AreEqual(0xFFFFFFFFU, palette.ToOpaqueArgb(0x3F, 0));
        Assert.AreEqual(0xFFFFD1D1U, palette.ToOpaqueArgb(0x3F, 1));
        Assert.AreEqual(0xFFD1FFD1U, palette.ToOpaqueArgb(0x3F, 2));
        Assert.AreEqual(0xFFD1D1FFU, palette.ToOpaqueArgb(0x3F, 4));
        Assert.AreEqual(0xFFABABABU, palette.ToOpaqueArgb(0x3F, 7));
    }

    [TestMethod]
    public void FullPaletteUsesExactRgbForEveryColorAndEmphasisCombination()
    {
        var rgb = new byte[1536];
        for (byte emphasis = 0; emphasis < 8; emphasis++)
        for (byte code = 0; code < 64; code++)
        {
            int offset = (emphasis * 64 + code) * 3;
            rgb[offset] = code;
            rgb[offset + 1] = emphasis;
            rgb[offset + 2] = (byte)(0xFF - code);
        }
        NesRgbPalette palette = NesRgbPalette.FromPal(rgb);
        for (byte emphasis = 0; emphasis < 8; emphasis++)
        for (byte code = 0; code < 64; code++)
            Assert.AreEqual(0xFF000000U | ((uint)code << 16) | ((uint)emphasis << 8) | (uint)(0xFF - code),
                palette.ToOpaqueArgb(code, emphasis));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(191)]
    [DataRow(193)]
    [DataRow(1535)]
    [DataRow(1537)]
    public void InvalidPaletteLengthsAreRejected(int bytes) =>
        Assert.ThrowsExactly<InvalidDataException>(() => NesRgbPalette.FromPal(new byte[bytes]));

    [TestMethod]
    [DataRow("persune-2c02g-us", "4E1AAD3F53A8385A4028383EF571A969F2255928E4D057FEF7A29CB671A77430")]
    [DataRow("persune-gvusb2-ntsc-m", "A1A51EE3465982E79488653B54C3A40C095ED9F316AF69D5E72804AD68B10B94")]
    public void BundledPresetsMatchPinnedUpstreamRgbBytes(string id, string upstreamSha256)
    {
        NesRgbPalette palette = BuiltInNesPalettes.All.Single(preset => preset.Id == id).Colors;
        var rgb = new byte[1536];
        for (byte emphasis = 0; emphasis < 8; emphasis++)
        for (byte code = 0; code < 64; code++)
        {
            uint color = palette.ToOpaqueArgb(code, emphasis);
            int offset = (emphasis * 64 + code) * 3;
            rgb[offset] = (byte)(color >> 16);
            rgb[offset + 1] = (byte)(color >> 8);
            rgb[offset + 2] = (byte)color;
        }
        Assert.AreEqual(upstreamSha256, Convert.ToHexString(SHA256.HashData(rgb)));
    }
}
