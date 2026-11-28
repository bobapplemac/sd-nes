using SDNES.Cartridges;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class GameControllerInputTests
{
    [TestMethod]
    public void ButtonTransitionsReachTheSelectedPhysicalPadAtAdmittedEdges()
    {
        using NesMachine machine = CreateControllerPollingMachine();
        machine.PowerOn();
        var playerOne = new GameControllerInput(machine, 1);
        var playerTwo = new GameControllerInput(machine, 2);

        ScheduledInput firstPress = playerOne.SetButton(ControllerButtons.A, pressed: true);
        ScheduledInput secondPress = playerOne.SetButton(ControllerButtons.B, pressed: true);
        ScheduledInput otherPad = playerTwo.SetButton(ControllerButtons.A, pressed: true);
        Assert.AreEqual(new ScheduledInput(1, 0, MachineInputKind.ControllerButtons, 1, ControllerButtons.A), firstPress);
        Assert.AreEqual(new ScheduledInput(1, 1, MachineInputKind.ControllerButtons, 1, ControllerButtons.A | ControllerButtons.B), secondPress);
        Assert.AreEqual(new ScheduledInput(1, 2, MachineInputKind.ControllerButtons, 2, ControllerButtons.A), otherPad);
        machine.StepEdges(1_000);
        ExpectSerialBits(1, 1, 1);

        ScheduledInput release = playerOne.SetButton(ControllerButtons.A, pressed: false);
        Assert.AreEqual(new ScheduledInput(1_001, 3, MachineInputKind.ControllerButtons, 1, ControllerButtons.B), release);
        machine.StepEdges(1_000);
        ExpectSerialBits(0, 1, 1);

        ScheduledInput focusRelease = playerOne.ReleaseAll();
        Assert.AreEqual(new ScheduledInput(2_001, 4, MachineInputKind.ControllerButtons, 1, ControllerButtons.None), focusRelease);
        machine.StepEdges(1_000);
        ExpectSerialBits(0, 0, 1);

        void ExpectSerialBits(params byte[] expected)
        {
            byte[] bits = machine.InspectPhysicalMemory(MemoryRegion.Wram, 0, 3).Bytes
                .Select(value => (byte)(value & 1)).ToArray();
            CollectionAssert.AreEqual(expected, bits);
        }
    }

    [TestMethod]
    public void APreviousGameViewCannotPressOrReleaseButtonsAfterColdPowerOn()
    {
        using NesMachine machine = CreateControllerPollingMachine();
        machine.PowerOn();
        Guid originalSession = machine.GetState().SessionId;
        var oldView = new GameControllerInput(machine, 1);
        var unusedOldView = new GameControllerInput(machine, 2);
        oldView.SetButton(ControllerButtons.A, pressed: true);

        Assert.IsFalse(machine.StepEdges(48).ResetAsserted);
        machine.QueueReset();
        Assert.IsTrue(machine.StepCpuCycle().ResetAsserted);
        Assert.AreEqual(originalSession, machine.GetState().SessionId);
        Assert.AreEqual(ControllerButtons.A | ControllerButtons.B,
            oldView.SetButton(ControllerButtons.B, pressed: true).Buttons);

        machine.PowerOff();
        machine.PowerOn();
        var freshView = new GameControllerInput(machine, 1);
        ScheduledInput freshPress = freshView.SetButton(ControllerButtons.B, pressed: true);
        Assert.AreEqual(new ScheduledInput(1, 0, MachineInputKind.ControllerButtons, 1, ControllerButtons.B), freshPress);
        Assert.ThrowsExactly<InvalidOperationException>(() => oldView.ReleaseAll());
        Assert.ThrowsExactly<InvalidOperationException>(() => unusedOldView.SetButton(ControllerButtons.A, pressed: true));
        Assert.HasCount(1, machine.GetInputSchedule());

        machine.StepEdges(1_000);
        byte[] bits = machine.InspectPhysicalMemory(MemoryRegion.Wram, 0, 3).Bytes
            .Select(value => (byte)(value & 1)).ToArray();
        CollectionAssert.AreEqual(new byte[] { 0, 1, 0 }, bits);
    }

    [TestMethod]
    public void RejectedPressLeavesTheHeldMaskUnchanged()
    {
        using NesMachine machine = CreateControllerPollingMachine();
        var input = new GameControllerInput(machine, 1);
        Assert.ThrowsExactly<InvalidOperationException>(() => input.SetButton(ControllerButtons.A, pressed: true));

        machine.PowerOn();
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => input.SetButton(ControllerButtons.A | ControllerButtons.B, pressed: true));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new GameControllerInput(machine, 3));
        ScheduledInput accepted = input.SetButton(ControllerButtons.B, pressed: true);
        Assert.AreEqual(ControllerButtons.B, accepted.Buttons);
        Assert.HasCount(1, machine.GetInputSchedule());
    }

    private static NesMachine CreateControllerPollingMachine()
    {
        var prg = new byte[16_384];
        byte[] program =
        [
            0xA9, 1, 0x8D, 0x16, 0x40,       // Strobe both NES controllers.
            0xA9, 0, 0x8D, 0x16, 0x40,
            0xAD, 0x16, 0x40, 0x85, 0,       // Controller 1 A and B.
            0xAD, 0x16, 0x40, 0x85, 1,
            0xAD, 0x17, 0x40, 0x85, 2,       // Controller 2 A.
            0x4C, 0, 0x80
        ];
        program.CopyTo(prg, 0);
        prg[0x3FFD] = 0x80;
        var machine = new NesMachine();
        machine.InsertCartridge(NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Horizontal,
            prg, new byte[8_192]));
        return machine;
    }
}
