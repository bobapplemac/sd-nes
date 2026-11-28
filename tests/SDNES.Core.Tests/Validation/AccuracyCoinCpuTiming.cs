using System.Security.Cryptography;
using SDNES.Cartridges;
using SDNES.Observation;

namespace SDNES.Core.Tests.Validation;

[TestClass]
public sealed class AccuracyCoinCpuTiming
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    public void CpuBehaviorPageCompletesThroughTheReferenceBoard()
    {
        using var machine = new NesMachine();
        RunPinnedPage(machine, leftTaps: 9, page: 0x0E, caseCount: 8, testEdges: 205_000_000);
        AssertResults(machine,
        [
            ("Instruction Timing", 0x0460, 0x01),
            ("Implied Dummy Reads", 0x046D, 0x01),
            ("Branch Dummy Reads", 0x048B, 0x01),
            ("JSR Edge Cases", 0x047C, 0x01),
            ("Internal Data Bus", 0x0490, 0x01),
            // $05 is the pass variant for the shorter DMC load delay.
            ("DMA Landing on Write", 0x0496, 0x05),
            ("DMC Reload Timing", 0x0497, 0x01),
            ("DMC Playback Rate", 0x0498, 0x01)
        ]);
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    public void DmaPageCompletesWithTheProposedTimingRules()
    {
        using var machine = new NesMachine();
        RunPinnedPage(machine, leftTaps: 11, page: 0x0C, caseCount: 10, testEdges: 145_000_000);
        AssertResults(machine,
        [
            ("DMA + Open Bus", 0x046C, 0x01),
            ("DMA + $2002 Read", 0x0488, 0x05),
            ("DMA + $2007 Read", 0x044C, 0x01),
            ("DMA + $2007 Write", 0x044F, 0x01),
            ("DMA + $4015 Read", 0x045D, 0x01),
            ("DMA + $4016 Read", 0x045E, 0x05),
            ("DMC DMA Bus Conflicts", 0x046B, 0x01),
            ("DMC DMA + OAM DMA", 0x0477, 0x01),
            ("Explicit DMA Abort", 0x0479, 0x01),
            // $09 is the pass variant for this early RP2A03G reader.
            ("Implicit DMA Abort", 0x0478, 0x09)
        ]);
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    public void ApuPageCompletesWithTheProposedTimingRules()
    {
        using var machine = new NesMachine();
        StartPinnedPage(machine, leftTaps: 10, page: 0x0D, caseCount: 9);
        AssertCompletedPage(machine,
        [
            ("Length Counter", 0x0465, 0x01),
            ("Length Table", 0x0466, 0x01),
            ("Frame Counter IRQ", 0x0467, 0x01),
            ("Frame Counter 4-step", 0x0468, 0x01),
            ("Frame Counter 5-step", 0x0469, 0x01),
            ("Delta Modulation Channel", 0x046A, 0x01),
            // $09 denotes the passing variant with controller clocks during OAM DMA.
            ("APU Register Activation", 0x045C, 0x09),
            ("Controller Strobing", 0x045F, 0x01),
            ("Controller Clocking", 0x047A, 0x05)
        ]);
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    public void AdvancedBackgroundPageCompletesWithTheProposedTimingRules(int ppuStartupOffset)
    {
        using var machine = new NesMachine(ppuStartupOffset);
        RunPinnedPage(machine, leftTaps: 2, page: 0x14, caseCount: 5, testEdges: 195_000_000);
        AssertResults(machine,
        [
            ("Attributes As Tiles", 0x0481, 0x01),
            ("Stale BG Shift Registers", 0x0483, 0x01),
            ("BG Serial In", 0x0487, 0x01),
            ("ALE + Read", 0x0491, 0x01),
            ("Hybrid Addresses", 0x0492, 0x01)
        ]);
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    public void AdvancedSpritePageCompletesWithTheProposedTimingRules(int ppuStartupOffset)
    {
        using var machine = new NesMachine(ppuStartupOffset);
        StartPinnedPage(machine, leftTaps: 1, page: 0x15, caseCount: 4);
        AssertCompletedPage(machine,
        [
            ("Sprites On Scanline 0", 0x0484, 0x05), // Composite PPU pass variant.
            ("Stale Sprite Shift Regs", 0x048F, 0x01),
            ("Frozen OAM2 Increment", 0x0493, 0x01),
            ("Misaligned OAM2 Address", 0x0495, 0x01)
        ]);
    }

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    public void FrozenOam2IncrementCompletesWhenRunAloneAtOffsetSix()
    {
        using var machine = new NesMachine(ppuStartupOffset: 6);
        StartPinnedPage(machine, leftTaps: 1, page: 0x15, caseCount: 4, row: 2);
        StepWithoutFault(machine, 80_000_000);
        AssertResults(machine, [("Frozen OAM2 Increment", 0x0493, 0x01)]);
    }

    private static void RunPinnedPage(NesMachine machine, int leftTaps, byte page, byte caseCount, int testEdges)
    {
        StartPinnedPage(machine, leftTaps, page, caseCount);
        StepWithoutFault(machine, testEdges);
    }

    private static void StartPinnedPage(NesMachine machine, int leftTaps, byte page, byte caseCount, byte row = 0xFF)
    {
        string? fixturePath = Environment.GetEnvironmentVariable("SDNES_ACCURACYCOIN_ROM");
        if (string.IsNullOrWhiteSpace(fixturePath) || !File.Exists(fixturePath))
            Assert.Inconclusive("Set SDNES_ACCURACYCOIN_ROM to the pinned local AccuracyCoin image.");

        byte[] image = File.ReadAllBytes(fixturePath!);
        // Menu navigation and result addresses apply to the pinned fixture revision.
        Assert.AreEqual("76081AEAFA8E0DF857EB7CACE90A826CB562282AABED3B42123D5B8BD9A9D622",
            Convert.ToHexString(SHA256.HashData(image)));

        machine.InsertCartridge(CartridgeImageLoader.Load(image));
        machine.PowerOn();

        // Leave enough time for boot and for each press and release to reach a controller poll.
        const int ButtonIntervalEdges = 1_470_000;
        StepWithoutFault(machine, 28_589_440);
        for (int tap = 0; tap < leftTaps; tap++)
            TapButton(ControllerButtons.Left);
        if (row != 0xFF)
        {
            for (int selectedRow = 0; selectedRow <= row; selectedRow++)
                TapButton(ControllerButtons.Down);
        }

        // Verify the page and selected row before launching it.
        PhysicalMemoryRead menu = machine.InspectPhysicalMemory(MemoryRegion.Wram, 0x14, 4);
        CollectionAssert.AreEqual(new byte[] { page, 0x00, row, caseCount }, menu.Bytes.ToArray());
        machine.QueueControllerButtons(1, ControllerButtons.A);
        StepWithoutFault(machine, ButtonIntervalEdges);
        machine.QueueControllerButtons(1, ControllerButtons.None);

        void TapButton(ControllerButtons button)
        {
            machine.QueueControllerButtons(1, button);
            StepWithoutFault(machine, ButtonIntervalEdges);
            machine.QueueControllerButtons(1, ControllerButtons.None);
            StepWithoutFault(machine, ButtonIntervalEdges);
        }
    }

    private void AssertCompletedPage(NesMachine machine, (string Name, int Address, byte ExpectedResult)[] cases)
    {
        int firstAddress = cases.Min(result => result.Address);
        int lastAddress = cases.Max(result => result.Address);
        const int CheckIntervalEdges = 2_940_000;
        // Wait for final verdicts. $00 is unrun and $03 marks a running case.
        for (int check = 0; check < 128; check++)
        {
            StepWithoutFault(machine, CheckIntervalEdges);
            PhysicalMemoryRead results = machine.InspectPhysicalMemory(MemoryRegion.Wram, firstAddress, lastAddress - firstAddress + 1);
            if (cases.All(result => results.Bytes[result.Address - firstAddress] is not (0 or 3)))
                break;
        }
        AssertResults(machine, cases);
    }

    private void AssertResults(NesMachine machine, (string Name, int Address, byte ExpectedResult)[] cases)
    {
        int firstAddress = cases.Min(result => result.Address);
        int lastAddress = cases.Max(result => result.Address);
        PhysicalMemoryRead results = machine.InspectPhysicalMemory(MemoryRegion.Wram, firstAddress, lastAddress - firstAddress + 1);
        var failures = new List<string>();
        foreach ((string name, int address, byte expectedResult) in cases)
        {
            byte result = results.Bytes[address - firstAddress];
            string report = $"{name} at ${address:X4}: ${result:X2} by edge {results.Edge}";
            TestContext.WriteLine(report);
            if (result != expectedResult)
                failures.Add($"{report}, expected ${expectedResult:X2}");
        }
        Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
    }

    private static void StepWithoutFault(NesMachine machine, int edgeCount)
    {
        MachineState state = machine.StepEdges(edgeCount);
        Assert.IsNull(state.Fault, $"Fixture fault: {state.Fault}");
    }
}
