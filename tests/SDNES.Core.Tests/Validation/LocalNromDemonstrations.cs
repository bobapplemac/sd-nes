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
        "D222DBBA5BD3716BBF62CA91167C6A9D15C60065", NromVariant.Nrom128, NametableMirroring.Horizontal)]
    [DataRow("Super Mario Bros. (World).nes", "Super Mario Bros. (World).nes",
        "FACEE9C577A5262DBE33AC4930BB0B58C8C037F7", NromVariant.Nrom256, NametableMirroring.Vertical)]
    public void EquivalentContainersBootToAnIdenticalNonuniformFrame(
        string legacyFile, string newerFile, string sha1, NromVariant variant, NametableMirroring mirroring)
    {
        string directory = FindLocalFixtureRoot();
        NromCartridge legacy = LoadKnownPayload(Path.Combine(directory, "ines", legacyFile), sha1);
        NromCartridge newer = LoadKnownPayload(Path.Combine(directory, "nes2", newerFile), sha1);
        Assert.AreEqual(variant, legacy.Variant);
        Assert.AreEqual(variant, newer.Variant);
        Assert.AreEqual(mirroring, legacy.Mirroring);
        Assert.AreEqual(mirroring, newer.Mirroring);
        Assert.IsTrue(legacy.PrgRom.SequenceEqual(newer.PrgRom));
        Assert.IsTrue(legacy.ChrRom.SequenceEqual(newer.ChrRom));

        DisplayFrame legacyFrame = RunUntilVisibleFrame(legacy);
        DisplayFrame newerFrame = RunUntilVisibleFrame(newer);
        Assert.AreEqual(legacyFrame.Frame, newerFrame.Frame);
        Assert.AreEqual(legacyFrame.FirstEdge, newerFrame.FirstEdge);
        Assert.AreEqual(legacyFrame.LastEdge, newerFrame.LastEdge);
        CollectionAssert.AreEqual(legacyFrame.OpaqueArgbPixels.ToArray(), newerFrame.OpaqueArgbPixels.ToArray());
        var pixelBytes = new byte[legacyFrame.OpaqueArgbPixels.Count * sizeof(uint)];
        for (int index = 0; index < legacyFrame.OpaqueArgbPixels.Count; index++)
            BinaryPrimitives.WriteUInt32LittleEndian(pixelBytes.AsSpan(index * sizeof(uint)), legacyFrame.OpaqueArgbPixels[index]);
        string frameHash = Convert.ToHexString(SHA256.HashData(pixelBytes));
        TestContext.WriteLine($"{variant} {mirroring} {sha1} frame {legacyFrame.Frame} " +
            $"edges {legacyFrame.FirstEdge}–{legacyFrame.LastEdge} host ARGB SHA-256 {frameHash}");
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    [DataRow("ines")]
    [DataRow("nes2")]
    public void TetrisRemainsAnUnsupportedMapperInTheReferenceScope(string subdirectory)
    {
        string path = Path.Combine(FindLocalFixtureRoot(), subdirectory, "Tetris (USA).nes");
        AssumeFileAvailable(path);
        using FileStream image = File.OpenRead(path);
        NotSupportedException error = Assert.ThrowsExactly<NotSupportedException>(() => CartridgeImageLoader.Load(image));
        StringAssert.Contains(error.Message, "Mapper 1");
    }

    private static NromCartridge LoadKnownPayload(string path, string sha1)
    {
        AssumeFileAvailable(path);
        byte[] image = File.ReadAllBytes(path);
        NromCartridge cartridge = CartridgeImageLoader.Load(image);
        Assert.AreEqual(sha1, Convert.ToHexString(SHA1.HashData(image.AsSpan(16))));
        return cartridge;
    }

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
            foreach (VideoEvent videoEvent in batch.Records)
            {
                DisplayFrame? frame = assembler.AcceptVideoEvent(videoEvent);
                if (frame is not null && frame.OpaqueArgbPixels.Any(pixel => pixel != frame.OpaqueArgbPixels[0]))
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
