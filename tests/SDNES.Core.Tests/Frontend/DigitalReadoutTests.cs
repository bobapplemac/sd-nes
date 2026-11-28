using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class DigitalReadoutTests
{
    [TestMethod]
    public void CpuBusReadoutDistinguishesRetentionFromContentionAndUnknownBits()
    {
        var cpuData = new SignalDescription("Board.CpuData", 8, SignalKind.BidirectionalDataBus, false,
            SignalDirection.Bidirectional);
        var sample = new SignalReading(0xB5, 0x7F, 0xEF, 0x30);
        DigitalReadout readout = DigitalReadout.FromSignal(cpuData, sample);

        Assert.AreEqual("?5", readout.HexadecimalValue);
        Assert.HasCount(8, readout.Indicators);
        Assert.AreEqual(new SignalIndicator(7, true, false, false), readout.Indicators[0]);
        Assert.AreEqual(new SignalIndicator(5, true, true, true), readout.Indicators[2]);
        Assert.AreEqual(new SignalIndicator(4, null, true, true), readout.Indicators[3]);
        Assert.AreEqual(new SignalIndicator(0, true, true, false), readout.Indicators[^1]);
    }

    [TestMethod]
    public void RegisterReadoutMasksUnusedBitsAndHasNoPinDriveStatus()
    {
        var scrollAddress = new SignalDescription("Rp2C02G.v", 15, SignalKind.RegisterOrCounter, false);
        var sample = new SignalReading(0xD180, 0, 0x7FFF, 0);
        DigitalReadout readout = DigitalReadout.FromSignal(scrollAddress, sample);

        Assert.AreEqual("5180", readout.HexadecimalValue);
        Assert.HasCount(15, readout.Indicators);
        Assert.AreEqual(new SignalIndicator(14, true, null, false), readout.Indicators[0]);
    }

    [TestMethod]
    public void ActiveLowReadoutShowsTheRawPinAndDistinguishesAnAbsentSample()
    {
        var resetN = new SignalDescription("Board.ResetN", 1, SignalKind.Wire, true);
        DigitalReadout asserted = DigitalReadout.FromSignal(resetN, new SignalReading(0, 1, 1, 0));
        DigitalReadout unavailable = DigitalReadout.FromSignal(resetN, null);

        Assert.IsTrue(asserted.Signal.ActiveLow);
        Assert.AreEqual("0", asserted.HexadecimalValue);
        Assert.AreEqual(new SignalIndicator(0, false, true, false), asserted.Indicators.Single());
        Assert.IsNull(unavailable.HexadecimalValue);
        Assert.AreEqual(new SignalIndicator(0, null, null, false), unavailable.Indicators.Single());
    }
}
