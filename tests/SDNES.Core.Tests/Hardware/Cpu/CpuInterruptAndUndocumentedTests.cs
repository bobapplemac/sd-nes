using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware.Cpu;

namespace SDNES.Tests.Hardware.Cpu;

public sealed partial class CpuBusCycleTests
{
    private const string JamOpcodes = "02 12 22 32 42 52 62 72 92 B2 D2 F2";

    [TestMethod]
    public void AllOpcodeBytesReachAFetchOrTheDocumentedJamState()
    {
        byte[] jamOpcodes = JamOpcodes.Split(' ').Select(value => Convert.ToByte(value, 16)).ToArray();
        for (int opcode = 0; opcode <= byte.MaxValue; opcode++)
        {
            var fixture = new CpuBusFixture(0x8000, (byte)opcode, 0x10, 0x20);
            if (!jamOpcodes.Contains((byte)opcode))
            {
                fixture.RunInstruction();
                continue;
            }

            for (int cycle = 0; cycle < 8; cycle++)
                fixture.CompleteNextCycle(nmiN: false, irqN: false);

            fixture.ExpectAddresses(0x8000, 0x8001, 0xFFFF, 0xFFFE, 0xFFFE, 0xFFFF, 0xFFFF, 0xFFFF);
            Assert.IsTrue(fixture.Cycles.All(transfer => transfer.Read));
            Assert.IsFalse(fixture.Core.OpcodeFetchPending);
            Assert.AreEqual((ushort)0x8001, fixture.Core.ProgramCounter);
        }
    }

    [TestMethod]
    public void ResetLeavesRamUnwrittenAndRecoversAJammedCore()
    {
        var fixture = new CpuBusFixture(0x8122, 0x02);
        fixture.Core.LoadIndexX(1);
        fixture.Core.TransferXToStackPointer();
        fixture.Core.LoadAccumulator(0x64);
        fixture.Core.RestoreStatusFromStack(0x49);
        fixture.Memory[0xFFFC] = 0x34;
        fixture.Memory[0xFFFD] = 0xC0;
        fixture.Memory[0x0101] = 0xA5;
        for (int cycle = 0; cycle < 6; cycle++)
            fixture.CompleteNextCycle();

        fixture.Core.PrepareResetSequence();
        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8123, 0x8123, 0x0101, 0x0100, 0x01FF, 0xFFFC, 0xFFFD);
        Assert.IsTrue(fixture.Cycles.All(transfer => transfer.Read));
        Assert.AreEqual((byte)0xA5, fixture.Memory[0x0101]);
        Assert.AreEqual((byte)0xFE, fixture.Core.StackPointer);
        Assert.AreEqual((byte)0x64, fixture.Core.A);
        Assert.AreEqual((byte)1, fixture.Core.X);
        Assert.AreEqual((byte)0x4D, fixture.Core.ProcessorStatus);
        Assert.AreEqual((ushort)0xC034, fixture.Core.BusAddress);
    }

    [TestMethod]
    public void CliWithAnAssertedIrqLetsOneFollowingInstructionExecute()
    {
        var fixture = new CpuBusFixture(0x8000, 0x58, 0xE8, 0xEA);
        SetIrqVectorAndStack(fixture);
        fixture.Core.SetStatusFlag(ProcessorStatusFlag.InterruptDisable, true);

        for (int cycle = 0; cycle < 4; cycle++)
            fixture.CompleteNextCycle(irqN: false);

        Assert.AreEqual((byte)0xFE, fixture.Core.X);
        Assert.AreEqual((ushort)0x8002, fixture.Core.BusAddress);
        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8002, 0x8002, 0x01FD, 0x01FC, 0x01FB, 0xFFFE, 0xFFFF);
        Assert.AreEqual((ushort)0x9040, fixture.Core.BusAddress);
        Assert.AreEqual((byte)0, (byte)(fixture.Memory[0x01FB] & 0x14));
    }

    [TestMethod]
    public void SeiUsesOldIPollButPushesNewIFlag()
    {
        var fixture = new CpuBusFixture(0x8000, 0x78, 0xEA);
        SetIrqVectorAndStack(fixture);
        fixture.CompleteNextCycle(irqN: false);
        fixture.CompleteNextCycle();
        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8001, 0x8001, 0x01FD, 0x01FC, 0x01FB, 0xFFFE, 0xFFFF);
        Assert.AreEqual((byte)0x04, (byte)(fixture.Memory[0x01FB] & 0x14));
    }

    [TestMethod]
    public void RtiPollsAStillAssertedIrqUsingTheRestoredIFlag()
    {
        var fixture = new CpuBusFixture(0x9000, 0x40, 0xEA);
        fixture.Core.LoadIndexX(0xFA);
        fixture.Core.TransferXToStackPointer();
        fixture.Core.RestoreStatusFromStack(0x04);
        fixture.Memory[0x01FB] = 0x20;
        fixture.Memory[0x01FC] = 0x34;
        fixture.Memory[0x01FD] = 0x81;
        fixture.Memory[0xFFFE] = 0x40;
        fixture.Memory[0xFFFF] = 0x90;

        for (int cycle = 0; cycle < 6; cycle++)
            fixture.CompleteNextCycle(irqN: false);

        Assert.AreEqual((ushort)0x8134, fixture.Core.BusAddress);
        fixture.RunInstruction();
        fixture.ExpectAddresses(0x8134, 0x8134, 0x01FD, 0x01FC, 0x01FB, 0xFFFE, 0xFFFF);
    }

    [TestMethod]
    public void PlpUsesOldIAtItsPollAndPreservesThePulledStatus()
    {
        var fixture = new CpuBusFixture(0x8000, 0x28, 0xE8, 0xEA);
        SetIrqVectorAndStack(fixture);
        fixture.Core.SetStatusFlag(ProcessorStatusFlag.InterruptDisable, true);
        fixture.Memory[0x01FE] = 0x21;

        for (int cycle = 0; cycle < 6; cycle++)
            fixture.CompleteNextCycle(irqN: false);

        Assert.AreEqual((byte)0xFE, fixture.Core.X);
        Assert.AreEqual((byte)0x81, fixture.Core.ProcessorStatus);
        fixture.RunInstruction();
        fixture.ExpectAddresses(0x8002, 0x8002, 0x01FE, 0x01FD, 0x01FC, 0xFFFE, 0xFFFF);
    }

    [TestMethod]
    // IRQ is sampled at each cycle close. The branch polls before the
    // displacement read and, on a crossing, before the high-byte correction.
    [DataRow(0x8000, false, 0x8002, 2, 1, true)]
    [DataRow(0x8000, false, 0x8002, 2, 2, false)]
    [DataRow(0x8000, true, 0x8004, 3, 1, true)]
    [DataRow(0x8000, true, 0x8004, 3, 2, false)]
    [DataRow(0x8000, true, 0x8004, 3, 3, false)]
    [DataRow(0x80FD, true, 0x8101, 4, 1, true)]
    [DataRow(0x80FD, true, 0x8101, 4, 2, false)]
    [DataRow(0x80FD, true, 0x8101, 4, 3, true)]
    [DataRow(0x80FD, true, 0x8101, 4, 4, false)]
    public void BranchAcceptsAnIrqPulseOnlyAtItsHardwarePolls(int branchAddress, bool branchTaken,
        int nextOpcodeAddress, int branchCycles, int irqPulseCycle, bool irqAccepted)
    {
        var fixture = new CpuBusFixture((ushort)branchAddress, 0xD0, 0x02); // BNE +2
        SetIrqVectorAndStack(fixture);
        fixture.Core.SetStatusFlag(ProcessorStatusFlag.Zero, !branchTaken);
        ushort nextOpcode = (ushort)nextOpcodeAddress;
        fixture.Memory[nextOpcode] = 0xE8; // INX makes execution of the next opcode visible.

        for (int cycle = 1; cycle <= branchCycles; cycle++)
            fixture.CompleteNextCycle(irqN: cycle != irqPulseCycle);

        Assert.AreEqual(nextOpcode, fixture.Core.BusAddress);
        fixture.RunInstruction();

        if (irqAccepted)
        {
            fixture.ExpectAddresses(nextOpcode, nextOpcode, 0x01FD, 0x01FC, 0x01FB, 0xFFFE, 0xFFFF);
            Assert.AreEqual((ushort)0x9040, fixture.Core.BusAddress);
            Assert.AreEqual((byte)0xFD, fixture.Core.X);
            Assert.AreEqual((byte)(nextOpcode >> 8), fixture.Memory[0x01FD]);
            Assert.AreEqual((byte)nextOpcode, fixture.Memory[0x01FC]);
        }
        else
        {
            fixture.ExpectAddresses(nextOpcode, (ushort)(nextOpcode + 1));
            Assert.AreEqual((ushort)(nextOpcode + 1), fixture.Core.BusAddress);
            Assert.AreEqual((byte)0xFE, fixture.Core.X);
        }
    }

    [TestMethod]
    [DataRow(4, 0xFFFA)]
    [DataRow(5, 0xFFFE)]
    public void NmiCanReplaceTheBrkVectorBeforeButNotAfterSelection(int nmiCycle, int expectedVector)
    {
        var fixture = new CpuBusFixture(0x8000, 0x00, 0xEA);
        SetIrqVectorAndStack(fixture);
        fixture.Memory[0xFFFA] = 0x34;
        fixture.Memory[0xFFFB] = 0x95;
        for (int cycle = 1; cycle <= 7; cycle++)
            fixture.CompleteNextCycle(nmiN: cycle != nmiCycle);

        fixture.ExpectAddresses(0x8000, 0x8001, 0x01FD, 0x01FC, 0x01FB,
            (ushort)expectedVector, (ushort)(expectedVector + 1));
        Assert.AreEqual((byte)0x10, (byte)(fixture.Memory[0x01FB] & 0x10));
        Assert.AreEqual((byte)0x02, fixture.Memory[0x01FC]);
    }

    [TestMethod]
    public void NmiCanReplaceAnAcceptedIrqWithoutSettingTheStackBreakBit()
    {
        var fixture = new CpuBusFixture(0x8000, 0xEA, 0xEA);
        SetIrqVectorAndStack(fixture);
        fixture.Memory[0xFFFA] = 0x34;
        fixture.Memory[0xFFFB] = 0x95;
        fixture.CompleteNextCycle(irqN: false);
        fixture.CompleteNextCycle();
        fixture.Cycles.Clear();

        for (int cycle = 1; cycle <= 7; cycle++)
            fixture.CompleteNextCycle(nmiN: cycle != 4);

        fixture.ExpectAddresses(0x8001, 0x8001, 0x01FD, 0x01FC, 0x01FB, 0xFFFA, 0xFFFB);
        Assert.AreEqual((byte)0x01, fixture.Memory[0x01FC]);
        Assert.AreEqual((byte)0, (byte)(fixture.Memory[0x01FB] & 0x10));
    }

    [TestMethod]
    [DataRow(0x8B)]
    [DataRow(0xAB)]
    public void UnstableImmediateUsesTheFixedFixtureMask(int opcode)
    {
        var fixture = new CpuBusFixture(0x8000, (byte)opcode, 0xFF);
        fixture.Core.LoadAccumulator(1);
        fixture.Core.LoadIndexX(0xFF);
        fixture.RunInstruction();

        Assert.AreEqual((byte)0xEF, fixture.Core.A);
        Assert.AreEqual(opcode == 0xAB ? (byte)0xEF : byte.MaxValue, fixture.Core.X);
        Assert.AreEqual((byte)0x80, fixture.Core.ProcessorStatus);
    }

    [TestMethod]
    [DataRow(false, 0x01)]
    [DataRow(true, 0xA5)]
    public void HeldIndexedReadChangesShxDataWithoutChangingTheCrossedAddress(bool held, int expectedByte)
    {
        var fixture = new CpuBusFixture(0x8000, 0x9E, 0xFE, 0x12);
        fixture.Core.LoadIndexX(0xA5);
        fixture.Core.LoadIndexY(3);
        for (int cycle = 0; cycle < 3; cycle++)
            fixture.CompleteNextCycle();

        Assert.AreEqual((ushort)0x1201, fixture.Core.BusAddress);
        if (held)
            fixture.Core.HoldReadCycle();

        fixture.CompleteNextCycle();
        fixture.CompleteNextCycle();

        Assert.AreEqual(new BusTransfer(0x0101, false, (byte)expectedByte), fixture.Cycles[4]);
    }

    private static void SetIrqVectorAndStack(CpuBusFixture fixture)
    {
        fixture.Memory[0xFFFE] = 0x40;
        fixture.Memory[0xFFFF] = 0x90;
        fixture.Core.LoadIndexX(0xFD);
        fixture.Core.TransferXToStackPointer();
        fixture.Core.RestoreStatusFromStack(0);
    }
}
