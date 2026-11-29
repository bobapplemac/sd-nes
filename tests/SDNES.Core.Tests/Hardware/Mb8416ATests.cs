using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware;

namespace SDNES.Tests.Hardware;

[TestClass]
public sealed class Mb8416ATests
{
    [TestMethod]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public void ClosingWriteUsesPreviousAddressAndSettledDataExactlyOnce(bool releaseCe, bool releaseWe)
    {
        var fixture = new SramFixture();
        fixture.OpenWrite(0x0010, 0x3C);
        fixture.CpuDriver.Drive(0x96);
        fixture.Bus.Resolve();
        Assert.AreEqual((byte)0, fixture.Sram.ReadPhysicalByte(0x0010));

        fixture.Address.Value = 0x0011;
        fixture.CpuDriver.Drive(0xC7);
        fixture.ChipEnableN.Value = releaseCe;
        fixture.WriteEnableN.Value = releaseWe;
        fixture.Sram.EvaluatePins();
        Assert.AreEqual((byte)0x96, fixture.Sram.ReadPhysicalByte(0x0010));
        Assert.AreEqual((byte)0, fixture.Sram.ReadPhysicalByte(0x0011));

        // Resolve the newly published CPU drive to expose any accidental second write.
        fixture.Bus.Resolve();
        Assert.AreEqual((byte)0xC7, fixture.Bus.Value);
        fixture.Sram.EvaluatePins();
        Assert.AreEqual((byte)0x96, fixture.Sram.ReadPhysicalByte(0x0010));
        Assert.AreEqual((byte)0, fixture.Sram.ReadPhysicalByte(0x0011));
    }

    [TestMethod]
    public void ReadFollowsSelectedAddressAndReleasesUnderEitherDisable()
    {
        var fixture = new SramFixture();
        fixture.OpenWrite(0x1810, 0xA5);
        fixture.ChipEnableN.Value = true;
        fixture.Sram.EvaluatePins();
        fixture.CpuDriver.Release();

        fixture.WriteEnableN.Value = true;
        fixture.ChipEnableN.Value = false;
        fixture.OutputEnableN.Value = false;
        fixture.Address.Value = 0x0810;
        fixture.Sram.EvaluatePins();
        fixture.Bus.Resolve();
        Assert.AreEqual((byte)0xA5, fixture.Bus.Value);
        Assert.AreEqual(byte.MaxValue, fixture.Bus.DrivenMask);

        fixture.Address.Value = 0x0011;
        fixture.Sram.EvaluatePins();
        fixture.Bus.Resolve();
        Assert.AreEqual((byte)0, fixture.Bus.Value);
        Assert.AreEqual(byte.MaxValue, fixture.Bus.DrivenMask);

        fixture.OutputEnableN.Value = true;
        fixture.Sram.EvaluatePins();
        fixture.Bus.Resolve();
        Assert.AreEqual((byte)0, fixture.Bus.DrivenMask);

        fixture.OutputEnableN.Value = false;
        fixture.ChipEnableN.Value = true;
        fixture.Sram.EvaluatePins();
        fixture.Bus.Resolve();
        Assert.AreEqual((byte)0, fixture.Bus.DrivenMask);
    }

    [TestMethod]
    public void UnknownClosingDataLeavesStorageUnchanged()
    {
        var fixture = new SramFixture();
        fixture.OpenWrite(0x0010, 0x70);
        fixture.CpuDriver.DriveWithKnownMask(0x96, byte.MaxValue, 0xFE);
        fixture.Bus.ConnectDriver().Drive(0, 0x80);
        fixture.Bus.Resolve();
        fixture.CpuDriver.Drive(0xC7);
        fixture.ChipEnableN.Value = true;

        UndefinedSramWriteException fault =
            Assert.ThrowsExactly<UndefinedSramWriteException>(fixture.Sram.EvaluatePins);

        Assert.AreEqual(0x0010, fault.PhysicalAddress);
        Assert.AreEqual((byte)0x7E, fault.KnownMask);
        Assert.AreEqual((byte)0x16, fault.Sample.Value);
        Assert.AreEqual(byte.MaxValue, fault.Sample.DrivenMask);
        Assert.AreEqual((byte)0x80, fault.Sample.ConflictMask);
        Assert.AreEqual((byte)0x81, fault.Sample.UndefinedMask);
        Assert.AreEqual((byte)0, fixture.Sram.ReadPhysicalByte(0x0010));
    }

    [TestMethod]
    public void CancelledWindowDoesNotStoreAtForcedPinRelease()
    {
        var fixture = new SramFixture();
        fixture.OpenWrite(0x0010, 0xA5);
        fixture.Sram.CancelWriteWindow();
        fixture.ChipEnableN.Value = true;
        fixture.Sram.EvaluatePins();

        Assert.AreEqual((byte)0, fixture.Sram.ReadPhysicalByte(0x0010));
    }

    private sealed class SramFixture
    {
        public AddressBus16 Address { get; } = new();
        public DataBus8 Bus { get; } = new();
        public Signal ChipEnableN { get; } = new() { Value = true };
        public Signal OutputEnableN { get; } = new() { Value = true };
        public Signal WriteEnableN { get; } = new() { Value = true };
        public DataBusDriver CpuDriver { get; }
        public Mb8416A Sram { get; }

        public SramFixture()
        {
            CpuDriver = Bus.ConnectDriver();
            Sram = new Mb8416A(Address, Bus, ChipEnableN, OutputEnableN, WriteEnableN);
        }

        public void OpenWrite(ushort address, byte data)
        {
            Address.Value = address;
            ChipEnableN.Value = false;
            WriteEnableN.Value = false;
            CpuDriver.Drive(data);
            Sram.EvaluatePins();
            Bus.Resolve();
        }
    }
}
