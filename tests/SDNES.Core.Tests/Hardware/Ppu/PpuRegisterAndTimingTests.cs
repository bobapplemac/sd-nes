using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Cartridges;
using SDNES.Hardware;
using SDNES.Hardware.Ppu;

namespace SDNES.Tests.Hardware.Ppu;

[TestClass]
public sealed partial class PpuRegisterAndTimingTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    public void FirstRegularDotUsesTheSelectedMasterPhase(int startupOffset)
    {
        var fixture = new PpuFixture(startupOffset);
        while (fixture.Board.Oscillator.MasterTransition < (ulong)(startupOffset + 7))
            fixture.StepPpuEdge();
        Assert.AreEqual(0, fixture.Ppu.Dot);

        fixture.StepPpuEdge();
        Assert.AreEqual(1, fixture.Ppu.Dot);
        Assert.IsTrue(fixture.Ppu.DotBoundary);
        fixture.Ppu.AdvanceDot();
        Assert.AreEqual(1, fixture.Ppu.Dot);
    }

    [TestMethod]
    public void BlankAndRenderingFrameLengthsFollowTheNtscOddFrameRule()
    {
        var blank = new PpuFixture();
        blank.AdvanceDots(89341);
        Assert.AreEqual(261, blank.Ppu.Scanline);
        Assert.AreEqual(340, blank.Ppu.Dot);
        blank.AdvanceDots(1);
        Assert.IsTrue(blank.Ppu.OddFrame);
        blank.AdvanceDots(89342);
        Assert.AreEqual(0, blank.Ppu.Scanline);
        Assert.AreEqual(0, blank.Ppu.Dot);
        Assert.IsFalse(blank.Ppu.OddFrame);

        var rendered = new PpuFixture();
        rendered.AdvanceDots(261 * 341 + 1);
        rendered.WriteRegister(1, 0x18);
        rendered.AdvanceDots(340);
        Assert.IsTrue(rendered.Ppu.OddFrame);
        rendered.AdvanceDots(89340);
        Assert.AreEqual(339, rendered.Ppu.Dot);
        rendered.AdvanceDots(1);
        Assert.AreEqual(0, rendered.Ppu.Scanline);
        Assert.AreEqual(0, rendered.Ppu.Dot);
        Assert.IsFalse(rendered.Ppu.OddFrame);
    }

    [TestMethod]
    public void WarmupGatesOnlyTheFourProtectedRegisterWrites()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341);
        fixture.WriteRegister(0, 0x81);
        fixture.WriteRegister(1, 0x18);
        fixture.WriteRegister(5, 0x97);
        fixture.WriteRegister(6, 0x20);
        fixture.WriteRegister(3, 0x10);
        fixture.WriteRegister(4, 0xA5);

        Assert.IsFalse(fixture.Ppu.RegisterWarmupComplete);
        Assert.AreEqual((byte)0, fixture.Ppu.Control);
        Assert.AreEqual((byte)0, fixture.Ppu.Mask);
        Assert.AreEqual((ushort)0, fixture.Ppu.TemporaryVramAddress);
        Assert.IsFalse(fixture.Ppu.SecondScrollWrite);
        Assert.AreEqual((byte)0xA5, fixture.Ppu.ReadPhysicalOam(0x10));

        fixture.AdvanceDots(1);
        fixture.WriteRegister(0, 0x81);
        fixture.WriteRegister(1, 0x18);
        fixture.WriteRegister(5, 0x97);
        Assert.IsTrue(fixture.Ppu.RegisterWarmupComplete);
        Assert.AreEqual((byte)0x81, fixture.Ppu.Control);
        Assert.AreEqual((byte)0x18, fixture.Ppu.Mask);
        Assert.AreEqual((ushort)0x0412, fixture.Ppu.TemporaryVramAddress);
        Assert.AreEqual((byte)7, fixture.Ppu.FineX);
        Assert.IsTrue(fixture.Ppu.SecondScrollWrite);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    public void StatusReadCanSuppressVblankBeforeTheSetBoundary(int startupOffset)
    {
        var before = new PpuFixture(startupOffset);
        before.AdvanceDots(241 * 341);
        Assert.AreEqual((byte)0, (byte)(before.ReadRegister(2) & 0x80));
        before.AdvanceDots(1);
        Assert.IsFalse(before.Ppu.Vblank);
        Assert.IsTrue(before.Board.NmiN.Value);

        var after = new PpuFixture(startupOffset);
        after.AdvanceDots(241 * 341 + 1);
        Assert.AreEqual((byte)0x80, (byte)(after.ReadRegister(2) & 0x80));
        Assert.IsFalse(after.Ppu.Vblank);
    }

    [TestMethod]
    public void StatusSampleOnTheVblankBoundaryPrecedesTheFlagSet()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(241 * 341);
        for (int transition = 0; transition < 7; transition++)
            fixture.StepPpuEdge();
        fixture.Board.Oscillator.AdvanceMasterTransition();
        fixture.Ppu.ClockPpuOnMasterEdge();

        Assert.AreEqual((byte)0, (byte)(fixture.ReadRegister(2) & 0x80));
        fixture.Ppu.AdvanceDot();
        fixture.Ppu.DriveNmiPin();

        Assert.AreEqual(1, fixture.Ppu.Dot);
        Assert.IsFalse(fixture.Ppu.Vblank);
        Assert.IsTrue(fixture.Board.NmiN.Value);
    }

    [TestMethod]
    public void ControlWriteChangesTheSharedNmiLineBetweenRasterDots()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(89342 + 241 * 341 + 1);
        fixture.StepPpuEdge();
        Assert.IsTrue(fixture.Ppu.Vblank);
        Assert.IsTrue(fixture.Board.NmiN.Value);
        ulong beforeWrite = fixture.Board.Oscillator.MasterTransition;

        fixture.WriteRegister(0, 0x81);
        Assert.IsFalse(fixture.Board.NmiN.Value);
        Assert.AreEqual(beforeWrite, fixture.Board.Oscillator.MasterTransition);
        Assert.AreEqual((ushort)0x0400, fixture.Ppu.TemporaryVramAddress);

        fixture.WriteRegister(0, 0);
        Assert.IsTrue(fixture.Board.NmiN.Value);
    }

    [TestMethod]
    public void VramAddressCopiesAfterThreeDotsAndReadsRefillThroughThePpuBus()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        fixture.WriteRegister(6, 0x20);
        fixture.WriteRegister(6, 0);
        fixture.AdvanceDots(2);
        Assert.AreEqual((ushort)0, fixture.Ppu.CurrentVramAddress);
        fixture.AdvanceDots(1);
        Assert.AreEqual((ushort)0x2000, fixture.Ppu.CurrentVramAddress);

        fixture.WriteRegister(7, 0xA5);
        fixture.AdvanceDots(1);
        Assert.IsTrue(fixture.Board.PpuAle.Value);
        Assert.AreEqual((ushort)0x2000, fixture.Board.PpuMemoryAddress.Value);
        fixture.AdvanceDots(1);
        Assert.IsFalse(fixture.Board.PpuWriteN.Value);
        fixture.AdvanceDots(1);
        Assert.AreEqual((byte)0xA5, fixture.Board.Ciram.ReadPhysicalByte(0));

        fixture.SetVramAddress(0x2000);
        Assert.AreEqual((byte)0, fixture.ReadRegister(7));
        fixture.AdvanceDots(3);
        Assert.AreEqual((byte)0xA5, fixture.Ppu.VramReadBuffer);
        Assert.AreEqual((byte)0, fixture.ReadRegister(7));
        Assert.AreEqual((ushort)0x2001, fixture.Ppu.CurrentVramAddress);
        fixture.AdvanceDots(3);
        Assert.AreEqual((byte)0xA5, fixture.ReadRegister(7));
    }

    [TestMethod]
    public void PaletteReadUsesMirroredColorAndPreservesLatchHighBits()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        fixture.SetVramAddress(0x3F10);
        fixture.WriteRegister(7, 0x7F);
        Assert.AreEqual((byte)0x3F, fixture.Ppu.ReadPhysicalPalette(0));
        fixture.AdvanceDots(1);
        fixture.SetVramAddress(0x3F00);
        fixture.WriteRegister(3, 0x80);
        Assert.AreEqual((byte)0xBF, fixture.ReadRegister(7));
        fixture.AdvanceDots(1);
        Assert.AreEqual((ushort)0x2F00, fixture.Board.PpuMemoryAddress.Value);
    }

    [TestMethod]
    public void WarmResetPreservesVramAddressPrimaryOamAndPalette()
    {
        var fixture = new PpuFixture();
        fixture.AdvanceDots(261 * 341 + 1);
        fixture.SetVramAddress(0x3F00);
        fixture.WriteRegister(7, 0x2A);
        fixture.AdvanceDots(1);
        fixture.WriteRegister(3, 0x11);
        fixture.WriteRegister(4, 0xA5);
        fixture.SetVramAddress(0x2123);
        fixture.WriteRegister(0, 0x80);

        fixture.Board.Reset.RequestWarmReset();
        fixture.Board.AdvanceSharedResetAtCpuBoundary();
        fixture.Ppu.SampleResetLine();

        Assert.AreEqual((ushort)0x2123, fixture.Ppu.CurrentVramAddress);
        Assert.AreEqual((byte)0x2A, fixture.Ppu.ReadPhysicalPalette(0));
        Assert.AreEqual((byte)0xA5, fixture.Ppu.ReadPhysicalOam(0x11));
        Assert.AreEqual((byte)0, fixture.Ppu.Control);
        Assert.IsFalse(fixture.Ppu.RegisterWarmupComplete);
    }

    [TestMethod]
    public void WriteOnlyPortReturnsRetainedBitsUntilTheDigitalDecayBoundary()
    {
        var fixture = new PpuFixture();
        fixture.WriteRegister(3, 0xA5);
        Assert.AreEqual((byte)0xA5, fixture.ReadRegister(0, sampleTransition: 2_858_943));
        Assert.AreEqual((byte)0, fixture.ReadRegister(0, sampleTransition: 2_858_944));
    }

    private sealed class PpuFixture
    {
        private readonly DataBusDriver cpuDataDriver;
        public Motherboard Board { get; }
        public Rp2C02G Ppu => Board.Ppu;

        public PpuFixture(int startupOffset = 0, byte[]? chrRom = null)
        {
            var cartridge = NromCartridge.Create(
                NromVariant.Nrom128, NametableMirroring.Horizontal, new byte[16384], chrRom ?? new byte[8192]);
            Board = new Motherboard(cartridge, ppuStartupOffset: startupOffset);
            cpuDataDriver = Board.CpuData.ConnectDriver();
            Board.AdvanceSharedResetAtCpuBoundary();
            Ppu.SampleResetLine();
            for (int transition = 0; transition < startupOffset; transition++)
                StepPpuEdge();
        }

        public void AdvanceDots(int count)
        {
            for (int edge = 0; edge < count * 8; edge++)
                StepPpuEdge();
        }

        public void StepPpuEdge()
        {
            Board.Oscillator.AdvanceMasterTransition();
            Ppu.ClockPpuOnMasterEdge();
            Ppu.AdvanceDot();
            Ppu.DriveMemoryPins();
            Board.SettlePpuMemoryPins();
            Ppu.DriveNmiPin();
        }

        public void SetVramAddress(ushort address)
        {
            WriteRegister(6, (byte)(address >> 8));
            WriteRegister(6, unchecked((byte)address));
            AdvanceDots(3);
        }

        public void WriteRegister(byte register, byte data)
        {
            SelectRegister(register, read: false);
            cpuDataDriver.Drive(data);
            Board.CpuData.Resolve();
            DeselectRegister();
            cpuDataDriver.Release();
            Board.CpuData.Resolve();
        }

        public byte ReadRegister(byte register, ulong? sampleTransition = null)
        {
            SelectRegister(register, read: true, sampleTransition);
            Board.CpuData.Resolve();
            byte data = Board.CpuData.Value;
            DeselectRegister(sampleTransition);
            Board.CpuData.Resolve();
            return data;
        }

        private void SelectRegister(byte register, bool read, ulong? sampleTransition = null)
        {
            Board.CpuAddress.Value = (ushort)(0x2000 | register);
            Board.CpuRead.Value = read;
            Board.PpuCpuChipSelectN.Value = false;
            Ppu.SampleCpuPortPins(sampleTransition ?? Board.Oscillator.MasterTransition);
        }

        private void DeselectRegister(ulong? sampleTransition = null)
        {
            Board.PpuCpuChipSelectN.Value = true;
            Ppu.SampleCpuPortPins(sampleTransition ?? Board.Oscillator.MasterTransition);
            Ppu.DriveNmiPin();
        }
    }
}
