using SDNES.Cartridges;
using SDNES.Hardware;

namespace SDNES.Core.Tests.Hardware;

[TestClass]
public sealed class ReferenceBoardTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    public void ResetReleaseEstablishesTheSelectedCpuAndPpuClockRelationship(int ppuOffset)
    {
        var board = new Motherboard(CreateProgramCartridge(), ppuStartupOffset: ppuOffset);
        for (int edge = 1; edge <= 24 + ppuOffset + 16; edge++)
        {
            board.StepClockEdge();
            Assert.AreEqual(edge >= 24, board.M2Driven.Value, $"edge {edge}");
            Assert.AreEqual(edge >= 33, board.M2.Value, $"edge {edge}");
            bool expectedDotBoundary = edge >= 24 + ppuOffset && (edge - 24 - ppuOffset) % 8 == 0;
            Assert.AreEqual(expectedDotBoundary, board.Ppu.DotBoundary, $"edge {edge}");
            if (expectedDotBoundary)
                Assert.AreEqual((edge - 24 - ppuOffset) / 8, board.Ppu.Dot);
        }
    }

    [TestMethod]
    public void IndexedPageCrossingClearsThePpuWriteToggleOnTheTentativeRead()
    {
        byte[] prg = new byte[16_384];
        byte[] program =
        [
            0x2C, 0x02, 0x20, 0x10, 0xFB, // BIT $2002 / BPL, first vblank
            0x2C, 0x02, 0x20, 0x10, 0xFB, // BIT $2002 / BPL, after warmup
            0xA2, 0x03,                   // LDX #$03
            0xA9, 0x12,                   // LDA #$12
            0x8D, 0x05, 0x20,             // STA $2005, marks the next scroll write as second
            0xBD, 0xFF, 0x3F,             // LDA $3FFF,X, tentative $3F02 then corrected $4002
            0x4C, 0x14, 0x80              // JMP $8014
        ];
        program.CopyTo(prg, 0);
        prg[0x3FFD] = 0x80;
        var board = new Motherboard(NromCartridge.Create(
            NromVariant.Nrom128, NametableMirroring.Horizontal, prg, new byte[8192]));

        bool sawTentativeStatusRead = false;
        for (int edge = 0; edge < 1_500_000; edge++)
        {
            board.StepClockEdge();
            if (board.CpuAddress.Value == 0x3F02)
            {
                if (board.Cpu.CpuCyclePhase == 0)
                    Assert.IsTrue(board.Ppu.SecondScrollWrite);
                if (board.M2.Value)
                {
                    Assert.IsTrue(board.CpuRead.Value);
                    Assert.IsFalse(board.PpuCpuChipSelectN.Value);
                    Assert.IsFalse(board.Ppu.SecondScrollWrite);
                    sawTentativeStatusRead = true;
                }
            }
            else if (board.CpuAddress.Value == 0x4002 && board.M2.Value)
            {
                Assert.IsTrue(sawTentativeStatusRead);
                Assert.IsTrue(board.CpuRead.Value);
                Assert.IsTrue(board.PpuCpuChipSelectN.Value);
                return;
            }
        }
        Assert.Fail("The indexed read did not reach its corrected external address.");
    }

    [TestMethod]
    public void ProgramBootsThroughThePhysicalResetVectorAndProducesColorSoundAndNmi()
    {
        var board = new Motherboard(CreateProgramCartridge());
        bool observedNmiLow = false;
        bool observedPulse = false;
        bool observedProgrammedColor = false;
        for (int edge = 0; edge < 2_200_000; edge++)
        {
            board.StepClockEdge();
            observedNmiLow |= !board.NmiN.Value;
            observedPulse |= board.Cpu.Apu.ChannelLevels.Pulse1 == 0x0F;
            observedProgrammedColor |= board.Ppu.PixelAtThisEdge is { Color: 0x30 };
            if (observedNmiLow && observedPulse && observedProgrammedColor && board.Wram.ReadPhysicalByte(1) > 0)
                break;
        }

        Assert.IsTrue(observedNmiLow);
        Assert.IsTrue(observedPulse);
        Assert.IsTrue(observedProgrammedColor);
        Assert.AreEqual((byte)0x30, board.Ppu.ReadPhysicalPalette(0));
        Assert.AreEqual((byte)0x42, board.Wram.ReadPhysicalByte(0));
        Assert.AreEqual((byte)1, board.Wram.ReadPhysicalByte(1));

        board.Reset.RequestWarmReset();
        for (int edge = 0; edge < 48; edge++)
            board.StepClockEdge();
        Assert.IsTrue(board.Reset.ResetN.Value);
        Assert.AreEqual((byte)0x42, board.Wram.ReadPhysicalByte(0));
        Assert.AreEqual((byte)0x30, board.Ppu.ReadPhysicalPalette(0));
        Assert.IsFalse(board.Ppu.NmiEnabled);
    }

    internal static NromCartridge CreateProgramCartridge()
    {
        byte[] prg = new byte[16384];
        byte[] resetProgram =
        [
            0xA9, 0x42, 0x85, 0x00,             // LDA #$42 / STA $00
            0x2C, 0x02, 0x20, 0x10, 0xFB,       // BIT $2002 / BPL (first vblank)
            0x2C, 0x02, 0x20, 0x10, 0xFB,       // BIT $2002 / BPL (after warmup)
            0xA9, 0x3F, 0x8D, 0x06, 0x20,       // $2006 high
            0xA9, 0x00, 0x8D, 0x06, 0x20,       // $2006 low
            0xA9, 0x30, 0x8D, 0x07, 0x20,       // $2007 writes backdrop palette
            0xA9, 0x01, 0x8D, 0x15, 0x40,       // Enable pulse 1
            0xA9, 0xBF, 0x8D, 0x00, 0x40,       // Duty, constant volume, length halt
            0xA9, 0x20, 0x8D, 0x02, 0x40,       // Timer period low
            0xA9, 0x00, 0x8D, 0x03, 0x40,       // Timer high and length reload
            0xA9, 0x80, 0x8D, 0x00, 0x20,       // Enable PPU NMI
            0xA9, 0x08, 0x8D, 0x01, 0x20,       // Enable background
            0x4C, 0x3B, 0x80                    // JMP to itself
        ];
        resetProgram.CopyTo(prg, 0);
        byte[] nmiHandler = [0xE6, 0x01, 0x40]; // INC $01 / RTI
        nmiHandler.CopyTo(prg, 0x100);
        prg[0x3FFB] = 0x81;
        prg[0x3FFD] = 0x80;
        return NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Vertical, prg, new byte[8192]);
    }
}
