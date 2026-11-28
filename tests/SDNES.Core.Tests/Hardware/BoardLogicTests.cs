using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware;

namespace SDNES.Tests.Hardware;

[TestClass]
public sealed class BoardLogicTests
{
    [TestMethod]
    public void DecoderMatchesTheBoardTruthTable()
    {
        var address = new AddressBus16();
        var m2 = new Signal();
        var m2Driven = new Signal();
        var cpuBusValid = new Signal();
        var wramChipEnableN = new Signal();
        var ppuChipSelectN = new Signal();
        var cartridgeRomSelectN = new Signal();
        var decoder = new CpuAddressDecoder(
            address, m2, m2Driven, cpuBusValid, wramChipEnableN, ppuChipSelectN, cartridgeRomSelectN);

        bool[] levels = [false, true];
        foreach (bool clockHigh in levels)
        foreach (bool clockDriven in levels)
        foreach (bool busValid in levels)
        {
            m2.Value = clockHigh;
            m2Driven.Value = clockDriven;
            cpuBusValid.Value = busValid;

            for (int segment = 0; segment < 8; segment++)
            {
                bool selected = clockHigh && clockDriven && busValid;
                address.Value = (ushort)((segment << 13) | 0x1FFF);
                decoder.DecodeCpuAddress();

                Assert.AreEqual(!(selected && segment == 0), wramChipEnableN.Value);
                Assert.AreEqual(!(selected && segment == 1), ppuChipSelectN.Value);
                Assert.AreEqual(!(selected && segment >= 4), cartridgeRomSelectN.Value);
            }
        }
    }

    [TestMethod]
    public void U2IsTransparentWhileAleIsHighAndRetainsItsAddressForTheDataPhase()
    {
        var ad = new DataBus8();
        DataBusDriver ppu = ad.ConnectDriver();
        var ale = new Signal { Value = true };
        var lowAddress = new AddressBus16();
        var latch = new Sn74Ls373AddressLatch(ad, ale, lowAddress);

        ppu.Drive(0x3C);
        ad.Resolve();
        latch.LatchLowAddress();
        Assert.AreEqual((ushort)0x3C, lowAddress.Value);

        ppu.Drive(0x96);
        ad.Resolve();
        latch.LatchLowAddress();
        Assert.AreEqual((ushort)0x96, lowAddress.Value);

        ale.Value = false;
        ppu.Drive(0xC7);
        ad.Resolve();
        latch.LatchLowAddress();
        Assert.AreEqual((ushort)0x96, lowAddress.Value);
    }

    [TestMethod]
    public void MaskRomDrivesItsPhysicalBytesAndReleasesWhenDisabled()
    {
        var address = new AddressBus16 { Value = 0xC010 };
        var bus = new DataBus8();
        var ceN = new Signal();
        var oeN = new Signal();
        byte[] contents = new byte[16384];
        contents[0x10] = 0xA5;
        var rom = new MaskRom(contents, address, bus, ceN, oeN);
        contents[0x10] = 0x00;

        rom.EvaluatePins();
        bus.Resolve();
        Assert.AreEqual((byte)0xA5, rom.ReadPhysicalByte(0x10));
        Assert.AreEqual((byte)0xA5, bus.Value);
        Assert.AreEqual(byte.MaxValue, bus.DrivenMask);

        oeN.Value = true;
        rom.EvaluatePins();
        bus.Resolve();
        Assert.AreEqual((byte)0, bus.DrivenMask);

        oeN.Value = false;
        ceN.Value = true;
        rom.EvaluatePins();
        bus.Resolve();
        Assert.AreEqual((byte)0, bus.DrivenMask);
    }
}
