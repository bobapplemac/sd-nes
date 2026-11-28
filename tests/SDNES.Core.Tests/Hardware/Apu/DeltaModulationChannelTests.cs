using SDNES.Hardware.Apu;

namespace SDNES.Core.Tests.Hardware.Apu;

[TestClass]
public sealed class DeltaModulationChannelTests
{
    [TestMethod]
    public void SampleReaderWrapsAndTerminalFetchRaisesIrqBeforePlaybackEnds()
    {
        DeltaModulationChannel dmc = new();
        dmc.LatchSampleStart(0xFF);
        dmc.LatchSampleLength(4);
        dmc.LatchRateControl(0x8F);
        dmc.LatchReaderEnable(true, writeOnGet: true);
        for (int count = 0; count < 64; count++)
            dmc.LatchFetchedByte(0);
        Assert.AreEqual(0x8000, dmc.ReaderAddress);
        Assert.AreEqual(1, dmc.BytesRemaining);
        Assert.IsFalse(dmc.InterruptRequested);
        dmc.LatchFetchedByte(1);
        Assert.AreEqual(0, dmc.BytesRemaining);
        Assert.IsTrue(dmc.InterruptRequested);
        Assert.IsFalse(dmc.BufferEmpty);
        for (int elapsed = 0; elapsed < 428 + 8 * 54; elapsed++)
            dmc.ClockCpuBoundary();
        Assert.AreEqual(2, dmc.DigitalLevel);
        Assert.IsTrue(dmc.BufferEmpty);
        dmc.LatchRateControl(0);
        Assert.IsFalse(dmc.InterruptRequested);
    }

    [TestMethod]
    public void ConcurrentDirectLevelWinsAfterTheTimerShiftsAndWarmResetKeepsBitZero()
    {
        DeltaModulationChannel dmc = new();
        dmc.LatchRateControl(0x0F);
        dmc.LatchReaderEnable(true, writeOnGet: true);
        dmc.LatchFetchedByte(0x03);
        for (int elapsed = 0; elapsed < 428 + 8 * 54 - 1; elapsed++)
            dmc.ClockCpuBoundary();

        Assert.AreEqual(8, dmc.BitsRemaining);
        dmc.LatchDirectLevel(0xA4);
        dmc.ClockCpuBoundary();
        Assert.AreEqual(0x24, dmc.DigitalLevel);
        Assert.AreEqual(7, dmc.BitsRemaining);
        for (int elapsed = 0; elapsed < 54; elapsed++)
            dmc.ClockCpuBoundary();
        Assert.AreEqual(0x26, dmc.DigitalLevel);

        dmc.LatchDirectLevel(0x37);
        dmc.ClockCpuBoundary();
        dmc.WarmReset();
        Assert.AreEqual(1, dmc.DigitalLevel);
        Assert.AreEqual(0, dmc.BytesRemaining);
        Assert.IsTrue(dmc.BufferEmpty);
    }

    [TestMethod]
    [DataRow(1, 0)]
    [DataRow(2, 3)]
    [DataRow(3, 0)]
    public void TerminalFetchAbortsOnlyInTheEarlyRevisionWindow(int remainingClocks, int expected)
    {
        DeltaModulationChannel dmc = new();
        dmc.LatchRateControl(0x0F);
        dmc.LatchReaderEnable(true, writeOnGet: true);
        for (int elapsed = 0; elapsed < 428 + 7 * 54 - remainingClocks; elapsed++)
            dmc.ClockCpuBoundary();

        dmc.LatchFetchedByte(0xFF);
        for (int elapsed = 0; elapsed < remainingClocks; elapsed++)
            dmc.ClockCpuBoundary();
        Assert.AreEqual((DmcHaltRequest)expected, dmc.HaltRequest);
        Assert.AreEqual(0, dmc.BytesRemaining);
    }

    [TestMethod]
    public void StopInReloadWindowSignalsAnAbortedHaltAndRetainsTheShifter()
    {
        DeltaModulationChannel dmc = new();
        dmc.LatchRateControl(0x0F);
        dmc.LatchSampleLength(1);
        dmc.LatchReaderEnable(true, writeOnGet: true);
        dmc.LatchFetchedByte(0xFF);
        for (int elapsed = 0; elapsed < 428 + 7 * 54 - 2; elapsed++)
            dmc.ClockCpuBoundary();
        Assert.AreEqual(16, dmc.BytesRemaining);
        dmc.LatchReaderEnable(false, writeOnGet: false);
        dmc.ClockCpuBoundary();
        Assert.AreEqual(DmcHaltRequest.None, dmc.HaltRequest);
        dmc.ClockCpuBoundary();
        Assert.AreEqual(DmcHaltRequest.AbortedReload, dmc.HaltRequest);
        Assert.AreEqual(0, dmc.BytesRemaining);
        for (int elapsed = 0; elapsed < 54; elapsed++)
            dmc.ClockCpuBoundary();
        Assert.AreEqual(2, dmc.DigitalLevel);
    }
}
