using SDNES.Cartridges;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class DigitalWaveformTests
{
    private static readonly SignalDescription CpuData = new("Board.CpuData", 8, SignalKind.BidirectionalDataBus, false);
    private static readonly SignalDescription M2 = new("Rp2A03G.M2", 1, SignalKind.Wire, false);

    [TestMethod]
    public void TriggeredWaveformLeavesAnUnobservedIntervalBetweenAttachmentAndTrigger()
    {
        var low = new SignalReading(0, 1, 1, 0);
        var high = new SignalReading(1, 1, 1, 0);
        var batch = new ObservationBatch<TraceRecord>(
        [
            new(0, M2.Id, TraceRecordKind.Initial, low),
            new(33, M2.Id, TraceRecordKind.Trigger, high),
            new(48, M2.Id, TraceRecordKind.Change, low),
            new(51, CpuData.Id, TraceRecordKind.Change, new SignalReading(0xFF, 0xFF, 0xFF, 0))
        ], 0, false);

        DigitalWaveform waveform = DigitalWaveform.FromTrace(batch, M2);

        WaveformSegment[] expected = [new(0, 0, low), new(33, 47, high), new(48, 51, low)];
        CollectionAssert.AreEqual(expected, waveform.Segments.ToArray());
        Assert.AreEqual(M2, waveform.Signal);
        Assert.IsNull(waveform.Bit);
    }

    [TestMethod]
    public void BitWaveformPreservesRetainedAndConflictingSamplesAndMergesUnrelatedChanges()
    {
        var batch = new ObservationBatch<TraceRecord>(
        [
            new(2, CpuData.Id, TraceRecordKind.Initial, new SignalReading(0x20, 0, 0xFF, 0)),
            new(6, CpuData.Id, TraceRecordKind.Change, new SignalReading(0xA0, 0x80, 0xFF, 0)),
            new(9, CpuData.Id, TraceRecordKind.Change, new SignalReading(0x80, 0xA0, 0xDF, 0x20)),
            new(10, CpuData.Id, TraceRecordKind.Change, new SignalReading(0x80, 0xA0, 0xFF, 0x20)),
            new(11, CpuData.Id, TraceRecordKind.Change, new SignalReading(0x80, 0xA0, 0xFF, 0))
        ], 0, false);

        DigitalWaveform waveform = DigitalWaveform.FromTrace(batch, CpuData, bit: 5);

        WaveformSegment[] expected =
        [
            new(2, 8, new SignalReading(1, 0, 1, 0)),
            new(9, 9, new SignalReading(0, 1, 0, 1)),
            new(10, 10, new SignalReading(0, 1, 1, 1)),
            new(11, 11, new SignalReading(0, 1, 1, 0))
        ];
        CollectionAssert.AreEqual(expected, waveform.Segments.ToArray());
        Assert.AreEqual(5, waveform.Bit);
    }

    [TestMethod]
    public void OverrunBeginsCoverageAtTheFirstSurvivingSampleForEachSignal()
    {
        var batch = new ObservationBatch<TraceRecord>(
        [
            new(192, M2.Id, TraceRecordKind.Change, new SignalReading(0, 1, 1, 0)),
            new(201, CpuData.Id, TraceRecordKind.Change, new SignalReading(0x42, 0xFF, 0xFF, 0)),
            new(216, M2.Id, TraceRecordKind.Change, new SignalReading(1, 1, 1, 0))
        ], 31, true);

        DigitalWaveform waveform = DigitalWaveform.FromTrace(batch, CpuData);

        Assert.AreEqual(31UL, waveform.DroppedCount);
        Assert.HasCount(1, waveform.Segments);
        Assert.AreEqual(new WaveformSegment(201, 216, new SignalReading(0x42, 0xFF, 0xFF, 0)), waveform.Segments[0]);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => DigitalWaveform.FromTrace(batch, CpuData, bit: 8));
    }

    [TestMethod]
    public void SuccessiveMachineDrainsLeaveTheTriggerGapAndExtendAConstantReading()
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(NromCartridge.Create(
            NromVariant.Nrom128, NametableMirroring.Horizontal, new byte[16_384], new byte[8_192]));
        machine.PowerOn();
        using TraceCapture trace = machine.CreateTraceCapture([M2.Id], 16,
            new TraceTrigger(M2.Id, TraceTriggerKind.Rising, 1));
        var lane = new DigitalWaveformLane(trace.Signals.Single(), waitsForTrigger: true);
        var low = new SignalReading(0, 1, 1, 0);
        var high = new SignalReading(1, 1, 1, 0);

        ExpectSegments(30, new WaveformSegment(0, 0, default));
        ExpectSegments(2);
        ExpectSegments(2, new WaveformSegment(33, 34, high));
        ExpectSegments(4, new WaveformSegment(35, 38, high));
        ExpectSegments(12, new WaveformSegment(39, 47, high), new WaveformSegment(48, 50, low));

        void ExpectSegments(int edges, params WaveformSegment[] expected)
        {
            ulong settledEdge = machine.StepEdges(edges).Edge;
            DigitalWaveform waveform = lane.AcceptTraceBatch(trace.ReadAvailable(), settledEdge);
            Assert.AreEqual(0UL, waveform.DroppedCount);
            CollectionAssert.AreEqual(expected, waveform.Segments.ToArray());
        }
    }

    [TestMethod]
    public void ACompleteTraceEdgeCanBeNewerThanTheMachineSnapshot()
    {
        var lane = new DigitalWaveformLane(M2);
        var low = new SignalReading(0, 1, 1, 0);
        var high = new SignalReading(1, 1, 1, 0);

        DigitalWaveform firstDrain = lane.AcceptTraceBatch(new ObservationBatch<TraceRecord>(
            [new(10, M2.Id, TraceRecordKind.Initial, low), new(21, CpuData.Id, TraceRecordKind.Change, default),
                new(21, M2.Id, TraceRecordKind.Change, high)], 0, false), 20);
        CollectionAssert.AreEqual(new[] { new WaveformSegment(10, 20, low), new WaveformSegment(21, 21, high) },
            firstDrain.Segments.ToArray());

        DigitalWaveform settledDrain = lane.AcceptTraceBatch(new ObservationBatch<TraceRecord>([], 0, false), 23);
        CollectionAssert.AreEqual(new[] { new WaveformSegment(22, 23, high) }, settledDrain.Segments.ToArray());
    }

    [TestMethod]
    public void StreamedBusBitRestartsOnlyAtASurvivingReadingAfterAnOverrun()
    {
        var lane = new DigitalWaveformLane(CpuData, bit: 5);
        var retained = new SignalReading(0x20, 0, 0xFF, 0);
        var unresolved = new SignalReading(0, 0x20, 0xDF, 0x20);
        DigitalWaveform initial = lane.AcceptTraceBatch(new ObservationBatch<TraceRecord>(
            [new(10, CpuData.Id, TraceRecordKind.Initial, retained)], 0, false), 21);
        CollectionAssert.AreEqual(new[] { new WaveformSegment(10, 21, new SignalReading(1, 0, 1, 0)) },
            initial.Segments.ToArray());

        DigitalWaveform missing = lane.AcceptTraceBatch(new ObservationBatch<TraceRecord>(
            [new(55, M2.Id, TraceRecordKind.Change, default)], 3, false), 60);
        Assert.AreEqual(3UL, missing.DroppedCount);
        Assert.HasCount(0, missing.Segments);

        DigitalWaveform recovered = lane.AcceptTraceBatch(new ObservationBatch<TraceRecord>(
            [new(65, CpuData.Id, TraceRecordKind.Change, unresolved), new(68, M2.Id, TraceRecordKind.Change, default)], 3, true), 90);
        CollectionAssert.AreEqual(new[] { new WaveformSegment(65, 68, new SignalReading(0, 1, 0, 1)) },
            recovered.Segments.ToArray());
        Assert.HasCount(0, lane.AcceptTraceBatch(new ObservationBatch<TraceRecord>([], 3, true), 92).Segments);
    }

    [TestMethod]
    public void IndependentReadersShowTheirOwnRecordedM2EdgesAndOverruns()
    {
        using var machine = new NesMachine();
        machine.InsertCartridge(NromCartridge.Create(
            NromVariant.Nrom128, NametableMirroring.Horizontal, new byte[16_384], new byte[8_192]));
        machine.PowerOn();
        var trigger = new TraceTrigger(M2.Id, TraceTriggerKind.Rising, 1);
        using var roomyCapture = machine.CreateTraceCapture([M2.Id], 16, trigger);
        using var smallCapture = machine.CreateTraceCapture([M2.Id], 2, trigger);
        Assert.AreEqual(60UL, machine.StepEdges(60).Edge);

        DigitalWaveform roomyWaveform = DigitalWaveform.FromTrace(roomyCapture.ReadAvailable(), roomyCapture.Signals[0]);
        DigitalWaveform smallWaveform = DigitalWaveform.FromTrace(smallCapture.ReadAvailable(), smallCapture.Signals[0]);

        Assert.AreEqual(0UL, roomyWaveform.DroppedCount);
        Assert.HasCount(4, roomyWaveform.Segments);
        Assert.AreEqual(new WaveformSegment(0, 0, new SignalReading(0, 0, 0, 0)), roomyWaveform.Segments[0]);
        Assert.AreEqual(new WaveformSegment(33, 47, new SignalReading(1, 1, 1, 0)), roomyWaveform.Segments[1]);
        Assert.AreEqual(2UL, smallWaveform.DroppedCount);
        CollectionAssert.AreEqual(roomyWaveform.Segments.Skip(2).ToArray(), smallWaveform.Segments.ToArray());
    }
}
