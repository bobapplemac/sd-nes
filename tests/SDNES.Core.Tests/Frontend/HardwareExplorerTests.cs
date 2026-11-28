using SDNES.Core.Tests.Hardware;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class HardwareExplorerTests
{
    [TestMethod]
    public void ExplorerGroupsSettledReadingsByPhysicalHardware()
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(ReferenceBoardTests.CreateProgramCartridge());
        machine.PowerOn();

        HardwareExplorerSnapshot before = HardwareExplorerSnapshot.Capture(machine);
        Assert.AreEqual(0UL, before.State.Edge);
        Assert.AreEqual(MachinePowerState.Paused, before.State.PowerState);
        Assert.AreEqual("NES-CPU-07", before.Configuration?.Motherboard);

        HardwareExplorerSection clockAndReset = before.Sections.Single(section => section.Label == "Master clock and reset");
        HardwareExplorerSignal clock = clockAndReset.Signals.Single(signal => signal.Description.Id == "Board.MasterClock");
        HardwareExplorerSignal reset = clockAndReset.Signals.Single(signal => signal.Description.Id == "Board.ResetN");
        Assert.IsTrue(reset.Description.ActiveLow);
        Assert.AreEqual<SignalReading?>(new SignalReading(0, 1, 1, 0), reset.Reading);

        HardwareExplorerSection cpu = before.Sections.Single(section => section.Label == "U6 · RP2A03G CPU and DMA");
        HardwareExplorerSignal m2 = cpu.Signals.Single(signal => signal.Description.Id == "Rp2A03G.M2");
        Assert.AreEqual<SignalDirection?>(SignalDirection.Output, m2.Description.Direction);
        Assert.AreEqual<SignalReading?>(new SignalReading(0, 0, 0, 0), m2.Reading);
        HardwareExplorerSection apu = before.Sections.Single(section => section.Label == "U6 · RP2A03G APU");
        Assert.IsTrue(apu.Signals.Any(signal => signal.Description.Id == "Apu.Pulse1.TimerDivider"));
        HardwareExplorerSection decoder = before.Sections.Single(section => section.Label == "U3 · CPU address decoder");
        Assert.IsNotNull(decoder.ModelingNote);
        HardwareExplorerSignal cpuBusValid = decoder.Signals.Single(signal => signal.Description.Id == "Board.CpuBusValid");
        Assert.AreEqual<SignalReading?>(new SignalReading(0, 1, 1, 0), cpuBusValid.Reading);
        Assert.IsTrue(decoder.Signals.Any(signal => signal.Description.Id == "Board.WramChipEnableN"));

        CollectionAssert.AreEquivalent(Enum.GetValues<MemoryRegion>(),
            before.Sections.SelectMany(section => section.MemoryRegions).ToArray());
        Assert.AreEqual(0UL, machine.GetState().Edge);
        machine.StepEdges(1);
        HardwareExplorerSnapshot after = HardwareExplorerSnapshot.Capture(machine);
        Assert.AreEqual(before.State.SessionId, after.State.SessionId);
        Assert.AreEqual(1UL, after.State.Edge);
        Assert.AreEqual("1", DigitalReadout.FromSignal(clock.Description, clock.Reading).HexadecimalValue);

        MachineSnapshot settled = machine.GetSnapshot();
        HardwareExplorerSignal[] readings = after.Sections.SelectMany(section => section.Signals).ToArray();
        HardwareExplorerSignal afterClock = readings.Single(signal => signal.Description.Id == "Board.MasterClock");
        Assert.AreEqual("0", DigitalReadout.FromSignal(afterClock.Description, afterClock.Reading).HexadecimalValue);
        CollectionAssert.AreEquivalent(machine.GetSignalDescriptions().ToArray(),
            readings.Select(signal => signal.Description).ToArray());
        foreach (HardwareExplorerSignal signal in readings)
            Assert.AreEqual<SignalReading?>(settled.Signals[signal.Description.Id], signal.Reading);
    }

    [TestMethod]
    public void PoweredOffExplorerKeepsTheHardwareNamesWithoutDisplayingStaleReadings()
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(ReferenceBoardTests.CreateProgramCartridge());
        machine.PowerOn();
        machine.PowerOff();

        HardwareExplorerSnapshot poweredOff = HardwareExplorerSnapshot.Capture(machine);
        Assert.AreEqual(MachinePowerState.Off, poweredOff.State.PowerState);
        Assert.IsNull(poweredOff.Configuration);
        HardwareExplorerSignal[] signals = poweredOff.Sections.SelectMany(section => section.Signals).ToArray();
        Assert.HasCount(machine.GetSignalDescriptions().Count, signals);
        foreach (HardwareExplorerSignal signal in signals)
            Assert.IsNull(signal.Reading, signal.Description.Id);
    }
}
