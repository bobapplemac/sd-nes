using System.Buffers.Binary;
using System.Security.Cryptography;
using SDNES.Cartridges;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Validation;

[TestClass]
public sealed class LocalNromDemonstrations
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    [DataRow("Donkey Kong (World) (Rev A).nes", "Donkey Kong (World) (Rev 1).nes",
        "D222DBBA5BD3716BBF62CA91167C6A9D15C60065", NromVariant.Nrom128, NametableMirroring.Horizontal,
        0xE40B593Bu, 0x053014FFu, 0xF56A5B10u, 0xA21D7C2Eu, 0x6F97C721u,
        "48B25F4AC922FF4004A4DFC4773D78295CD0BEDC3CC15632CD4830AC79EB97F2")]
    [DataRow("Super Mario Bros. (World).nes", "Super Mario Bros. (World).nes",
        "FACEE9C577A5262DBE33AC4930BB0B58C8C037F7", NromVariant.Nrom256, NametableMirroring.Vertical,
        0x3337EC46u, 0x393A432Fu, 0x5CF548D3u, 0x867B51ADu, 0xD445F698u,
        "4CED559481F3AA0AFC6EAE883AA9E0FFE4834CDE17196A6D80C25169428248B8")]
    public void EquivalentContainersBootToAnIdenticalNonuniformFrame(
        string legacyFile, string newerFile, string sha1, NromVariant variant, NametableMirroring mirroring,
        uint legacyFileCrc, uint newerFileCrc, uint prgCrc, uint chrCrc, uint payloadCrc, string expectedFrameHash)
    {
        string directory = FindLocalFixtureRoot();
        var payload = new FixturePayload(variant == NromVariant.Nrom128 ? 16_384 : 32_768, 8_192,
            prgCrc, chrCrc, payloadCrc, sha1);
        byte[] legacyImage = VerifyFixture(Path.Combine(directory, "ines", legacyFile), nes20: false, legacyFileCrc, payload);
        byte[] newerImage = VerifyFixture(Path.Combine(directory, "nes2", newerFile), nes20: true, newerFileCrc, payload);
        NromCartridge legacy = CartridgeImageLoader.Load(legacyImage);
        NromCartridge newer = CartridgeImageLoader.Load(newerImage);
        Assert.AreEqual(variant, legacy.Variant);
        Assert.AreEqual(variant, newer.Variant);
        Assert.AreEqual(mirroring, legacy.Mirroring);
        Assert.AreEqual(mirroring, newer.Mirroring);
        Assert.IsTrue(legacy.PrgRom.SequenceEqual(newer.PrgRom));
        Assert.IsTrue(legacy.ChrRom.SequenceEqual(newer.ChrRom));
        Assert.IsTrue(legacy.PrgRom.SequenceEqual(legacyImage.AsSpan(16, payload.PrgSize)));
        Assert.IsTrue(legacy.ChrRom.SequenceEqual(legacyImage.AsSpan(16 + payload.PrgSize, payload.ChrSize)));

        DisplayFrame legacyFrame = RunUntilVisibleFrame(legacy);
        DisplayFrame newerFrame = RunUntilVisibleFrame(newer);
        Assert.AreEqual(legacyFrame.Frame, newerFrame.Frame);
        Assert.AreEqual(legacyFrame.FirstEdge, newerFrame.FirstEdge);
        Assert.AreEqual(legacyFrame.LastEdge, newerFrame.LastEdge);
        CollectionAssert.AreEqual(legacyFrame.DigitalPixels.ToArray(), newerFrame.DigitalPixels.ToArray());
        CollectionAssert.AreEqual(legacyFrame.OpaqueArgbPixels.ToArray(), newerFrame.OpaqueArgbPixels.ToArray());
        var pixelBytes = new byte[legacyFrame.OpaqueArgbPixels.Count * sizeof(uint)];
        for (int index = 0; index < legacyFrame.OpaqueArgbPixels.Count; index++)
            BinaryPrimitives.WriteUInt32LittleEndian(pixelBytes.AsSpan(index * sizeof(uint)), legacyFrame.OpaqueArgbPixels[index]);
        string frameHash = Convert.ToHexString(SHA256.HashData(pixelBytes));
        Assert.AreEqual(expectedFrameHash, frameHash);
        TestContext.WriteLine($"{variant} {mirroring} {sha1} frame {legacyFrame.Frame} " +
            $"edges {legacyFrame.FirstEdge}–{legacyFrame.LastEdge} host ARGB SHA-256 {frameHash}");
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    [DataRow("ines", false, 0x6D72C53Au)]
    [DataRow("nes2", true, 0xD16EA396u)]
    public void TetrisRemainsAnUnsupportedMapperInTheReferenceScope(string subdirectory, bool nes20, uint fileCrc)
    {
        string path = Path.Combine(FindLocalFixtureRoot(), subdirectory, "Tetris (USA).nes");
        var payload = new FixturePayload(32_768, 16_384, 0x943DFBBE, 0x251AF21C, 0x1394F57E,
            "FD9079CB5E8479EB06D93C2AE5175BFCE871746A");
        byte[] image = VerifyFixture(path, nes20, fileCrc, payload);
        NotSupportedException error = Assert.ThrowsExactly<NotSupportedException>(() => CartridgeImageLoader.Load(image));
        StringAssert.Contains(error.Message, "Mapper 1");
    }

    private static byte[] VerifyFixture(string path, bool nes20, uint fileCrc, FixturePayload expected)
    {
        AssumeFileAvailable(path);
        byte[] image = File.ReadAllBytes(path);
        Assert.HasCount(16 + expected.PrgSize + expected.ChrSize, image, "Container size");
        Assert.IsTrue(image.AsSpan(0, 4).SequenceEqual("NES\u001A"u8), "Header magic");
        Assert.AreEqual(nes20 ? 8 : 0, image[7] & 0x0C, "Header format bits");
        Assert.AreEqual(expected.PrgSize, image[4] * 16_384, "Declared PRG-ROM size");
        Assert.AreEqual(expected.ChrSize, image[5] * 8_192, "Declared CHR-ROM size");

        ReadOnlySpan<byte> payload = image.AsSpan(16);
        Assert.AreEqual(expected.Sha1, Convert.ToHexString(SHA1.HashData(payload)), "Canonical payload identity");
        Assert.AreEqual(expected.PayloadCrc, ComputeCrc32(payload), "Payload CRC32");
        Assert.AreEqual(expected.PrgCrc, ComputeCrc32(payload[..expected.PrgSize]), "PRG-ROM CRC32");
        Assert.AreEqual(expected.ChrCrc, ComputeCrc32(payload[expected.PrgSize..]), "CHR-ROM CRC32");
        Assert.AreEqual(fileCrc, ComputeCrc32(image), "Whole-file CRC32 of the documented container");
        return image;
    }

    private static uint ComputeCrc32(ReadOnlySpan<byte> bytes)
    {
        const uint ReflectedCrc32Polynomial = 0xEDB88320;
        uint remainder = uint.MaxValue;
        foreach (byte value in bytes)
        {
            remainder ^= value;
            for (int bit = 0; bit < 8; bit++)
            {
                bool lowBitSet = (remainder & 1) != 0;
                remainder >>= 1;
                if (lowBitSet)
                    remainder ^= ReflectedCrc32Polynomial;
            }
        }
        return ~remainder;
    }

    private sealed record FixturePayload(int PrgSize, int ChrSize, uint PrgCrc, uint ChrCrc, uint PayloadCrc, string Sha1);

    private static DisplayFrame RunUntilVisibleFrame(NromCartridge cartridge)
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(cartridge);
        machine.PowerOn();
        using ObservationReader<VideoEvent> video = machine.OpenVideoReader(32_000);
        var assembler = new VideoFrameAssembler();
        const int EdgeBudget = 32_000_000;
        const int BatchEdges = 125_000;
        for (int elapsed = 0; elapsed < EdgeBudget; elapsed += BatchEdges)
        {
            MachineState machineState = machine.StepEdges(BatchEdges);
            Assert.IsNull(machineState.Fault);
            ObservationBatch<VideoEvent> batch = video.ReadAvailable();
            Assert.AreEqual(0UL, batch.DroppedCount);
            foreach (DisplayFrame frame in assembler.AcceptVideoBatch(batch))
            {
                if (frame.OpaqueArgbPixels.Any(pixel => pixel != frame.OpaqueArgbPixels[0]))
                    return frame;
            }
        }
        throw new AssertFailedException($"No nonuniform frame within {EdgeBudget} master edges.");
    }

    private static string FindLocalFixtureRoot()
    {
        string? directory = Environment.GetEnvironmentVariable("SDNES_LOCAL_NROM_ROOT");
        if (string.IsNullOrWhiteSpace(directory))
            Assert.Inconclusive("Set SDNES_LOCAL_NROM_ROOT for the optional, read-only commercial image demonstrations.");
        return directory!;
    }

    private static void AssumeFileAvailable(string path)
    {
        if (!File.Exists(path))
            Assert.Inconclusive($"The optional local fixture '{Path.GetFileName(path)}' is unavailable.");
    }
}
