using SDNES.Cartridges;
using SDNES.Core.Tests.Hardware;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class PhysicalMemoryPageTests
{
    [TestMethod]
    public void WramPageUsesChipLocalOffsetsAcrossPartialRows()
    {
        var prg = new byte[16_384];
        byte[] program = [0xA9, 0x5A, 0x8D, 0x0F, 0x18, 0x4C, 0x05, 0x80]; // Store at CPU $180F, then loop.
        program.CopyTo(prg, 0);
        prg[0x3FFD] = 0x80;
        using var machine = new NesMachine();
        machine.InsertCartridge(NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Horizontal,
            prg, new byte[8192]));
        machine.PowerOn();
        using TraceCapture cpuAddress = machine.CreateTraceCapture(["Board.CpuAddress"], 128);
        MachineState settled = machine.StepEdges(480);

        PhysicalMemoryPage wram = PhysicalMemoryPage.Capture(machine, MemoryRegion.Wram, 0x0F, 18);
        Assert.IsTrue(cpuAddress.ReadAvailable().Records.Any(record => record.Reading.Value == 0x180F));
        Assert.AreEqual(MemoryRegion.Wram, wram.Region);
        Assert.AreEqual(settled.SessionId, wram.SessionId);
        Assert.AreEqual(settled.Edge, wram.Edge);
        Assert.AreEqual(0x0F, wram.ChipOffset);
        Assert.AreEqual(18, wram.Length);
        CollectionAssert.AreEqual(new[] { 0x0F, 0x10, 0x20 }, wram.Rows.Select(row => row.ChipOffset).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 16, 1 }, wram.Rows.Select(row => row.Bytes.Count).ToArray());
        CollectionAssert.AreEqual(new byte[] { 0x5A }, wram.Rows[0].Bytes.ToArray());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<byte>)wram.Rows[0].Bytes)[0] = 0xFF);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PhysicalMemoryPage.Capture(machine, MemoryRegion.Wram, 0x180F, 1));

        PhysicalMemoryPage empty = PhysicalMemoryPage.Capture(machine, MemoryRegion.Wram, 0x800, 0);
        Assert.AreEqual(0x800, empty.ChipOffset);
        Assert.AreEqual(0, empty.Length);
        Assert.HasCount(0, empty.Rows);
    }

    [TestMethod]
    public void ExplorerMemoryPageKeepsTheActiveRendererAtTheSameSettledBoundary()
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(ReferenceBoardTests.CreateProgramCartridge());
        machine.PowerOn();
        machine.StepEdges(1_440_000);
        string[] selectedSignals = ["Rp2C02G.RenderingEnabled", "Rp2C02G.OAMADDR", "Rp2C02G.OamDataLatch", "Rp2C02G.v"];
        MachineSnapshot before = machine.GetSnapshot(selectedSignals);
        Assert.AreEqual(1U, before.Signals["Rp2C02G.RenderingEnabled"].Value);

        HardwareExplorerSnapshot explorer = HardwareExplorerSnapshot.Capture(machine);
        MemoryRegion oam = explorer.Sections.Single(section => section.Label == "U5 · RP2C02G-0 PPU")
            .MemoryRegions.Single(region => region == MemoryRegion.PrimaryOam);
        PhysicalMemoryPage page = PhysicalMemoryPage.Capture(machine, oam, 7, 17);
        PhysicalMemoryRead raw = machine.InspectPhysicalMemory(oam, 7, 17);

        Assert.AreEqual(before.State.SessionId, page.SessionId);
        Assert.AreEqual(before.State.Edge, page.Edge);
        CollectionAssert.AreEqual(raw.Bytes.ToArray(), page.Rows.SelectMany(row => row.Bytes).ToArray());
        MachineSnapshot after = machine.GetSnapshot(selectedSignals);
        Assert.AreEqual(before.State, after.State);
        foreach (string signalId in selectedSignals)
            Assert.AreEqual(before.Signals[signalId], after.Signals[signalId]);
    }
}
