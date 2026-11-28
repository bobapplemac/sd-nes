using SDNES.Core.Tests.Hardware;
using SDNES.Observation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class WorkbenchObservationTests
{
    [TestMethod]
    public async Task AttachingReplacingAndRearmingWhileRunningPreservesTheHardwareReplay()
    {
        using NesMachine observed = FrontendFixtureMachine.StartDmcLevelWrites();
        using NesMachine control = FrontendFixtureMachine.StartDmcLevelWrites();
        using var observedAudio = observed.OpenAudioReader(128);
        using var controlAudio = control.OpenAudioReader(128);
        const string MasterClock = "Board.MasterClock";
        const string ResetN = "Board.ResetN";
        observed.SetPacing(20_000);
        observed.Start();
        await PacedExecutionTest.WaitForSettledEdgeAsync(observed, 1_000);

        using TraceCapture first = observed.CreateTraceCapture([MasterClock, "Board.CpuData"], 16_384);
        using TraceCapture overlapping = observed.CreateTraceCapture([MasterClock], 16_384);
        await PacedExecutionTest.WaitForSettledEdgeAsync(observed, observed.GetState().Edge + 100);
        using TraceCapture armed = observed.ReplaceTraceCapture(first, [MasterClock], 16_384,
            new TraceTrigger(ResetN, TraceTriggerKind.Falling, 1));
        ObservationBatch<TraceRecord> firstBatch = first.ReadAvailable();
        Assert.IsTrue(firstBatch.Closed);
        ulong boundary = firstBatch.FinalEdge!.Value;
        Assert.IsTrue(firstBatch.Records.All(record => record.Edge <= boundary));

        // The hidden trigger starts tracking at replacement. Its initial value is not an exported lane.
        ulong resetTarget = observed.GetState().Edge + 2_000;
        observed.QueueReset(resetTarget);
        control.QueueReset(resetTarget);
        await PacedExecutionTest.WaitForSettledEdgeAsync(observed, resetTarget + 100);
        armed.Dispose();
        ObservationBatch<TraceRecord> triggered = armed.ReadAvailable();
        Assert.IsTrue(triggered.Closed);
        Assert.AreEqual(0UL, triggered.DroppedCount);
        TraceRecord initial = triggered.Records.First();
        Assert.AreEqual(boundary, initial.Edge);
        Assert.AreEqual(TraceRecordKind.Initial, initial.Kind);
        Assert.IsTrue(triggered.Records.Single(record => record.Kind == TraceRecordKind.Trigger).Edge >= resetTarget);

        ulong detachedEdge = triggered.FinalEdge!.Value;
        await PacedExecutionTest.WaitForSettledEdgeAsync(observed, detachedEdge + 80);
        Assert.HasCount(0, armed.ReadAvailable().Records);
        using TraceCapture rearmed = observed.CreateTraceCapture([MasterClock], 16);
        TraceRecord newInitial = rearmed.ReadAvailable().Records.First();
        Assert.IsTrue(newInitial.Edge > detachedEdge);
        rearmed.Dispose();
        observed.Pause();
        MachineSnapshot actual = observed.GetSnapshot();
        control.StepEdges(checked((int)actual.State.Edge));
        MachineSnapshot expected = control.GetSnapshot();
        Assert.AreEqual(expected.State with { SessionId = actual.State.SessionId }, actual.State);
        CollectionAssert.AreEqual(expected.Signals.ToArray(), actual.Signals.ToArray());
        CollectionAssert.AreEqual(controlAudio.ReadAvailable().Records.Select(level => level with { SessionId = actual.State.SessionId }).ToArray(),
            observedAudio.ReadAvailable().Records.ToArray());

        var sameClock = overlapping.ReadAvailable().Records.ToDictionary(record => record.Edge, record => record.Reading);
        foreach (TraceRecord sample in triggered.Records)
            Assert.AreEqual(sameClock[sample.Edge], sample.Reading);
    }

    [TestMethod]
    public async Task DetachingReadersDuringPacedRenderingLeavesOtherViewsAndHardwareUnchanged()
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
        await PacedExecutionTest.WaitForSettledEdgeAsync(observed, startEdge + ScanlineEdges);
        Assert.AreEqual(MachinePowerState.Running, observed.GetState().PowerState);
        closingTrace.Dispose();
        closingVideo.Dispose();
        ObservationBatch<TraceRecord> finalTrace = closingTrace.ReadAvailable();
        ObservationBatch<VideoEvent> finalVideo = closingVideo.ReadAvailable();
        Assert.IsTrue(finalTrace.Closed && finalVideo.Closed);
        Assert.IsNotEmpty(finalTrace.Records);
        Assert.IsNotEmpty(finalVideo.Records);

        ulong detachedEdge = observed.GetState().Edge;
        await PacedExecutionTest.WaitForSettledEdgeAsync(observed, detachedEdge + ScanlineEdges);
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
