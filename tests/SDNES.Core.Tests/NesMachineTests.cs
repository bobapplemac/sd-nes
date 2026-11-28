using System.Reflection;
using SDNES.Cartridges;
using SDNES.Hardware;

namespace SDNES.Core.Tests;

[TestClass]
public sealed class NesMachineTests
{
    [TestMethod]
    public void PowerAndStepRespectThePublishedSessionAndResetBoundaries()
    {
        using var machine = new NesMachine(ppuStartupOffset: 4);
        Assert.AreEqual(MachinePowerState.Off, machine.GetState().PowerState);
        Assert.ThrowsExactly<InvalidOperationException>(machine.PowerOn);
        machine.InsertCartridge(CreateCartridge());
        machine.PowerOn();
        MachineState initial = machine.GetState();
        Assert.AreNotEqual(Guid.Empty, initial.SessionId);
        Assert.AreEqual(0UL, initial.Edge);
        Assert.IsTrue(initial.ResetAsserted);
        Assert.ThrowsExactly<InvalidOperationException>(() => machine.InsertCartridge(CreateCartridge()));
        Assert.ThrowsExactly<InvalidOperationException>(machine.EjectCartridge);
        Assert.AreEqual(24UL, machine.StepCpuCycle().Edge);
        Assert.IsFalse(machine.GetState().ResetAsserted);
        Assert.AreEqual(28UL, machine.StepPpuDot().Edge);
        Assert.AreEqual(36UL, machine.StepPpuDot().Edge);

        Assert.AreEqual(37UL, machine.QueueReset().TargetEdge);
        Assert.AreEqual(36UL, machine.GetState().Edge);
        Assert.IsTrue(machine.StepCpuCycle().ResetAsserted);
        machine.QueueReset();
        Assert.IsFalse(machine.StepCpuCycle().ResetAsserted);
        Assert.AreEqual(72UL, machine.GetState().Edge);

        machine.PowerOff();
        Assert.AreEqual(MachinePowerState.Off, machine.GetState().PowerState);
        machine.PowerOn();
        Assert.AreNotEqual(initial.SessionId, machine.GetState().SessionId);
        Assert.AreEqual(0UL, machine.GetState().Edge);
        Assert.AreEqual(0, machine.GetInputSchedule().Count);
        Assert.IsTrue(initial.ResetAsserted);
    }

    [TestMethod]
    public void SameEdgeInputsApplyInAdmissionOrderAndReplayThroughPacedExecution()
    {
        using var manual = new NesMachine();
        using var paced = new NesMachine();
        foreach (NesMachine machine in new[] { manual, paced })
        {
            machine.InsertCartridge(CreateCartridge());
            machine.PowerOn();
            Assert.AreEqual(0UL, machine.QueueControllerButtons(2, ControllerButtons.A, 40).AdmissionOrder);
            Assert.AreEqual(1UL, machine.QueueControllerButtons(2, ControllerButtons.Right, 40).AdmissionOrder);
            Assert.AreEqual(2UL, machine.QueueReset(60).AdmissionOrder);
        }

        paced.SetPacing(10_000);
        paced.Start();
        Assert.ThrowsExactly<InvalidOperationException>(() => paced.StepEdges(1));
        Assert.IsTrue(SpinWait.SpinUntil(() => paced.GetState().Edge >= 96, TimeSpan.FromSeconds(5)));
        paced.Pause();
        MachineState afterPause = paced.GetState();
        paced.Pause();
        Assert.AreEqual(afterPause, paced.GetState());
        MachineState synchronous = manual.StepEdges(checked((int)afterPause.Edge));
        Assert.AreEqual(synchronous with { SessionId = afterPause.SessionId }, afterPause);
        Assert.AreEqual(ControllerButtons.Right, ReadFixtureBoard(paced).Controller2!.PressedButtons);
        Assert.AreEqual(ControllerButtons.Right, ReadFixtureBoard(manual).Controller2!.PressedButtons);
        CollectionAssert.AreEqual(manual.GetInputSchedule().ToArray(), paced.GetInputSchedule().ToArray());
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => paced.QueueReset(afterPause.Edge));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => paced.QueueControllerButtons(0, ControllerButtons.None));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => paced.SetPacing(double.NaN));
        Assert.AreEqual(3, paced.GetInputSchedule().Count);
    }

    [TestMethod]
    public void UndefinedSettledReadStopsWithTheLastSuccessfulSnapshot()
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(CreateCartridge());
        machine.PowerOn();
        machine.StepEdges(47);
        Motherboard board = ReadFixtureBoard(machine);
        ushort expectedAddress = board.CpuAddress.Value;
        DataBusDriver undefinedReadFixture = board.CpuData.ConnectDriver();
        undefinedReadFixture.DriveWithKnownMask(0, byte.MaxValue, 0);
        board.CpuData.Resolve();
        MachineState faulted = machine.StepEdges(1);

        Assert.AreEqual(47UL, faulted.Edge);
        Assert.AreEqual(MachinePowerState.Faulted, faulted.PowerState);
        Assert.AreEqual(new MachineFault(faulted.SessionId, 48, "CPU read", expectedAddress, 0), faulted.Fault);
        Assert.ThrowsExactly<InvalidOperationException>(() => machine.StepEdges(1));
        Assert.ThrowsExactly<InvalidOperationException>(machine.Start);
        Assert.ThrowsExactly<InvalidOperationException>(() => machine.QueueReset());
        Assert.AreEqual(faulted, machine.GetState());
        machine.PowerOff();
        machine.PowerOn();
        Assert.IsNull(machine.GetState().Fault);
    }

    [TestMethod]
    public void DisposedMachineRejectsNewCommands()
    {
        var machine = new NesMachine();
        machine.Dispose();
        machine.Dispose();
        Assert.ThrowsExactly<ObjectDisposedException>(machine.GetState);
        Assert.ThrowsExactly<ObjectDisposedException>(machine.PowerOn);
    }

    private static Motherboard ReadFixtureBoard(NesMachine machine) => (Motherboard)
        typeof(NesMachine).GetField("motherboard", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(machine)!;

    private static NromCartridge CreateCartridge()
    {
        byte[] prg = new byte[16_384];
        prg[0] = 0x4C; // JMP $8000
        prg[2] = 0x80;
        prg[0x3FFD] = 0x80;
        return NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Horizontal, prg, new byte[8_192]);
    }
}
