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
        string? fixturePath = Environment.GetEnvironmentVariable("SDNES_ACCURACYCOIN_ROM");
        if (string.IsNullOrWhiteSpace(fixturePath) || !File.Exists(fixturePath))
            Assert.Inconclusive("Set SDNES_ACCURACYCOIN_ROM to the pinned local AccuracyCoin image.");

        byte[] image = File.ReadAllBytes(fixturePath!);
        // Menu navigation and result addresses apply to the pinned fixture revision.
        Assert.AreEqual("76081AEAFA8E0DF857EB7CACE90A826CB562282AABED3B42123D5B8BD9A9D622",
            Convert.ToHexString(SHA256.HashData(image)));

        using var machine = new NesMachine();
        machine.InsertCartridge(CartridgeImageLoader.Load(image));
        machine.PowerOn();

        // Leave enough time for boot and for each press and release to reach a controller poll.
        const int ButtonIntervalEdges = 1_470_000;
        StepWithoutFault(machine, 28_589_440);
        for (int tap = 0; tap < 9; tap++)
        {
            machine.QueueControllerButtons(1, ControllerButtons.Left);
            StepWithoutFault(machine, ButtonIntervalEdges);
            machine.QueueControllerButtons(1, ControllerButtons.None);
            StepWithoutFault(machine, ButtonIntervalEdges);
        }

        // Page $0E, all-tests row $FF, eight cases. Verify selection before launching it.
        PhysicalMemoryRead menu = machine.InspectPhysicalMemory(MemoryRegion.Wram, 0x14, 4);
        CollectionAssert.AreEqual(new byte[] { 0x0E, 0x00, 0xFF, 0x08 }, menu.Bytes.ToArray());
        machine.QueueControllerButtons(1, ControllerButtons.A);
        StepWithoutFault(machine, ButtonIntervalEdges);
        machine.QueueControllerButtons(1, ControllerButtons.None);
        StepWithoutFault(machine, 205_000_000);

        const int FirstResultAddress = 0x0460;
        (string Name, int Address, byte ExpectedResult)[] cases =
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
        ];
        PhysicalMemoryRead results = machine.InspectPhysicalMemory(MemoryRegion.Wram,
            FirstResultAddress, 0x0498 - FirstResultAddress + 1);
        var failures = new List<string>();
        foreach ((string name, int address, byte expectedResult) in cases)
        {
            byte result = results.Bytes[address - FirstResultAddress];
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
