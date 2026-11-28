using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware;

namespace SDNES.Tests.Hardware.Cpu;

[TestClass]
public sealed class Rp2A03GTests
{
    [TestMethod]
    public void ColdReleaseReturnsM2DriveAndStartsSevenResetReads()
    {
        var console = new CpuBoardFixture(0xEA);
        var resetReads = new List<ushort>();

        for (int edge = 1; edge <= 192; edge++)
        {
            console.StepClockEdge();
            Motherboard board = console.Board;
            Assert.AreEqual(edge >= 24, board.M2Driven.Value, $"Edge {edge}");
            Assert.AreEqual(edge >= 24 && edge % 24 >= 9, board.M2.Value, $"Edge {edge}");
            if (edge > 24 && edge % 24 == 9)
            {
                Assert.IsTrue(board.CpuRead.Value);
                resetReads.Add(board.CpuAddress.Value);
            }
        }

        ushort[] expectedReads = [0x0000, 0x0000, 0x0100, 0x01FF, 0x01FE, 0xFFFC, 0xFFFD];
        CollectionAssert.AreEqual(expectedReads, resetReads);
        Assert.AreEqual((ushort)0x8000, console.Board.CpuAddress.Value);
        Assert.AreEqual((byte)0xFD, console.Board.Cpu.Core.StackPointer);
    }

    [TestMethod]
    public void CpuWriteDriveFollowsM2RiseAndCompletesThroughTheWramPins()
    {
        var console = new CpuBoardFixture(0xA9, 0x96, 0x85, 0x10, 0xE6, 0x10);
        var risingWriteWindows = 0;
        var publishedWriteBytes = new List<byte>();

        while (console.Board.Oscillator.MasterTransition < 432)
        {
            console.StepClockEdge();
            Motherboard board = console.Board;
            if (board.CpuAddress.Value != 0x0010 || board.CpuRead.Value)
                continue;

            if (board.Cpu.CpuCyclePhase == 9)
            {
                risingWriteWindows++;
                Assert.IsTrue(board.M2.Value);
                Assert.AreEqual((byte)0, board.CpuData.DrivenMask);
            }
            else if (board.Cpu.CpuCyclePhase == 12)
            {
                publishedWriteBytes.Add(board.CpuData.Value);
                Assert.AreEqual(byte.MaxValue, board.CpuData.DrivenMask);
            }
        }

        Assert.AreEqual(3, risingWriteWindows);
        byte[] expected = [0x96, 0x96, 0x97];
        CollectionAssert.AreEqual(expected, publishedWriteBytes);
        Assert.AreEqual((byte)0x97, console.Board.Wram.ReadPhysicalByte(0x0010));
    }

    [TestMethod]
    public void ApuStatusUsesInternalBitFiveAndLeavesExternalDataUnchanged()
    {
        var console = new CpuBoardFixture(0xAD, 0x15, 0x40, 0xEA);
        Motherboard board = console.Board;
        var externalFixtureDriver = board.CpuData.ConnectDriver();
        while (board.Oscillator.MasterTransition < 273)
            console.StepClockEdge();

        Assert.AreEqual((ushort)0x4015, board.CpuAddress.Value);
        Assert.IsTrue(board.CpuRead.Value);
        board.Cpu.ApuStatus.AssertFrameInterrupt(inhibited: false);

        // Emulate a distinct retained external value while the CPU
        // is disconnected from these data lines by its status decode.
        externalFixtureDriver.Drive(0x20);
        board.CpuData.Resolve();
        board.CpuData.RetainCompletedTransfer();
        externalFixtureDriver.Release();
        board.CpuData.Resolve();

        while (board.Oscillator.MasterTransition < 288)
            console.StepClockEdge();

        Assert.AreEqual((byte)0x40, board.Cpu.Core.A);
        Assert.AreEqual((byte)0x20, board.CpuData.Value);
        Assert.IsFalse(board.Cpu.ExternalTransferCompleted);
        Assert.IsFalse(board.Cpu.ApuStatus.FrameInterruptRequested);
    }

    private sealed class CpuBoardFixture
    {
        private readonly MaskRom programRom;
        public Motherboard Board { get; } = new();

        public CpuBoardFixture(params byte[] instructions)
        {
            byte[] program = new byte[32768];
            instructions.CopyTo(program, 0);
            program[0x7FFC] = 0x00;
            program[0x7FFD] = 0x80;
            programRom = new MaskRom(program, Board.CpuAddress, Board.CpuData,
                Board.CartridgeRomSelectN, outputEnableN: new Signal());
        }

        public void StepClockEdge()
        {
            Board.StepClockEdge();
            // I09 places this physical ROM evaluation directly in the board's settle sequence.
            programRom.EvaluatePins();
            Board.CpuData.Resolve();
        }
    }
}
