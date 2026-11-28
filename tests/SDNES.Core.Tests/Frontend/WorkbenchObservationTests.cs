using SDNES.Core.Tests.Hardware;
using SDNES.Observation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class WorkbenchObservationTests
{
    [TestMethod]
    public void DetachingReadersDuringPacedRenderingLeavesOtherViewsAndHardwareUnchanged()
    {
        using var observed = new NesMachine();
        using var control = new NesMachine();
        foreach (NesMachine machine in new[] { observed, control })
        {
            machine.InsertCartridge(ReferenceBoardTests.CreateProgramCartridge());
            machine.PowerOn();
            Assert.AreEqual(MachinePowerState.Paused, machine.StepEdges(1_440_000).PowerState);
        }

        string[] traceSignals = ["Board.CpuAddress", "Rp2C02G.ALE", "Rp2C02G.AddressData"];
        using TraceCapture survivingTrace = observed.CreateTraceCapture(traceSignals, 16_384);
        using TraceCapture controlTrace = control.CreateTraceCapture(traceSignals, 16_384);
        using ObservationReader<VideoEvent> survivingVideo = observed.OpenVideoReader(8_192);
        using ObservationReader<VideoEvent> controlVideo = control.OpenVideoReader(8_192);
        using TraceCapture closingTrace = observed.CreateTraceCapture(traceSignals, 16_384);
        using ObservationReader<VideoEvent> closingVideo = observed.OpenVideoReader(8_192);

        // A window of one full scanline includes pixels even if attachment falls in hblank.
        const ulong ScanlineEdges = 341 * 8;
        ulong startEdge = observed.GetState().Edge;
        observed.SetPacing(10_000);
        observed.Start();
        Assert.IsTrue(SpinWait.SpinUntil(() => observed.GetState().Edge >= startEdge + ScanlineEdges, TimeSpan.FromSeconds(5)));
        Assert.AreEqual(MachinePowerState.Running, observed.GetState().PowerState);
        closingTrace.Dispose();
        closingVideo.Dispose();
        ObservationBatch<TraceRecord> finalTrace = closingTrace.ReadAvailable();
        ObservationBatch<VideoEvent> finalVideo = closingVideo.ReadAvailable();
        Assert.IsTrue(finalTrace.Closed && finalVideo.Closed);
        Assert.IsNotEmpty(finalTrace.Records);
        Assert.IsNotEmpty(finalVideo.Records);

        ulong detachedEdge = observed.GetState().Edge;
        Assert.IsTrue(SpinWait.SpinUntil(() => observed.GetState().Edge >= detachedEdge + ScanlineEdges, TimeSpan.FromSeconds(5)));
        observed.Pause();
        MachineState observedEnd = observed.GetState();
        MachineState controlEnd = control.StepEdges(checked((int)(observedEnd.Edge - startEdge)));
        Assert.AreEqual(controlEnd with { SessionId = observedEnd.SessionId }, observedEnd);
        Assert.HasCount(0, closingTrace.ReadAvailable().Records);
        Assert.HasCount(0, closingVideo.ReadAvailable().Records);

        ObservationBatch<TraceRecord> survivingPins = survivingTrace.ReadAvailable();
        ObservationBatch<TraceRecord> controlPins = controlTrace.ReadAvailable();
        Assert.IsFalse(survivingPins.Closed);
        Assert.AreEqual(0UL, survivingPins.DroppedCount);
        Assert.AreEqual(0UL, controlPins.DroppedCount);
        Assert.IsTrue(survivingPins.Records.Any(record => record.Edge > detachedEdge));
        CollectionAssert.AreEqual(controlPins.Records.ToArray(), survivingPins.Records.ToArray());

        ObservationBatch<VideoEvent> survivingPixels = survivingVideo.ReadAvailable();
        ObservationBatch<VideoEvent> controlPixels = controlVideo.ReadAvailable();
        Assert.IsFalse(survivingPixels.Closed);
        Assert.AreEqual(0UL, survivingPixels.DroppedCount);
        Assert.AreEqual(0UL, controlPixels.DroppedCount);
        Assert.IsTrue(survivingPixels.Records.Any(record => record.Edge > detachedEdge));
        CollectionAssert.AreEqual(controlPixels.Records.Select(pixel => pixel with { SessionId = observedEnd.SessionId }).ToArray(),
            survivingPixels.Records.ToArray());
    }
}
