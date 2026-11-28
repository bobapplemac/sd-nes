using System.Text;
using SDNES.Cartridges;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class LogicAnalyzerCaptureTests
{
    [TestMethod]
    public void TriggeredAnalyzerKeepsIndependentWholeBusAndBitLanesAndExportsEachRecordOnce()
    {
        using NesMachine machine = PowerOn();
        const string m2 = "Rp2A03G.M2";
        const string data = "Board.CpuData";
        using var analyzer = new LogicAnalyzerCapture(machine, [new(m2), new(data), new(data, 7)],
            recordCapacity: 32, segmentsPerLane: 16, new TraceTrigger(m2, TraceTriggerKind.Rising, 1));
        machine.StepEdges(30);
        LogicAnalyzerReadout beforeTrigger = analyzer.ReadAvailable();
        Assert.HasCount(3, beforeTrigger.Lanes);
        Assert.AreEqual(0UL, beforeTrigger.Lanes[0].Segments.Single().LastEdge);

        machine.StepEdges(12);
        LogicAnalyzerReadout triggered = analyzer.ReadAvailable();
        WaveformSegment[] clockSegments = triggered.Lanes[0].Segments.ToArray();
        Assert.HasCount(2, clockSegments);
        Assert.AreEqual(new WaveformSegment(33, 42, new SignalReading(1, 1, 1, 0)), clockSegments[1]);
        Assert.AreEqual(data, triggered.Lanes[1].Signal.Id);
        Assert.AreEqual(7, triggered.Lanes[2].Bit);
        SignalReading bus = triggered.Lanes[1].Segments[^1].Reading;
        Assert.AreEqual(new SignalReading(bus.Value >> 7, bus.DrivenMask >> 7, bus.KnownMask >> 7, bus.ConflictMask >> 7),
            triggered.Lanes[2].Segments[^1].Reading);
        using var csv = new MemoryStream();
        analyzer.WriteCsv(csv);
        string[] rows = ReadCsvRows(csv);
        Assert.AreEqual(1, rows.Count(row => row.Contains(",33,Board.CpuData,") && row.EndsWith(",Trigger,0")));
        Assert.AreEqual(1, rows.Count(row => row.Contains(",0,Board.CpuData,") && row.EndsWith(",Initial,0")));
        Assert.AreEqual(machine.GetState().SessionId, triggered.SessionId);
    }

    [TestMethod]
    public void AnalyzerSeparatesReaderOverrunsFromHistoryTrimAndKeepsItsLastClosedReadout()
    {
        using NesMachine machine = PowerOn();
        using var analyzer = new LogicAnalyzerCapture(machine, [new("Board.MasterClock")],
            recordCapacity: 3, segmentsPerLane: 4);
        machine.StepEdges(2);
        LogicAnalyzerReadout first = analyzer.ReadAvailable();
        Assert.IsFalse(first.WaveformHistoryTrimmed);
        Assert.AreEqual(0UL, first.Lanes[0].Segments[0].FirstEdge);
        machine.StepEdges(2);
        LogicAnalyzerReadout trimmed = analyzer.ReadAvailable();
        Assert.AreEqual(0UL, trimmed.DroppedCaptureRecords);
        Assert.AreEqual(2UL, trimmed.RetiredExportRecords);
        Assert.IsTrue(trimmed.WaveformHistoryTrimmed);
        Assert.AreEqual(1UL, trimmed.Lanes[0].Segments[0].FirstEdge);

        machine.StepEdges(5);
        LogicAnalyzerReadout overrun = analyzer.ReadAvailable();
        Assert.AreEqual(2UL, overrun.DroppedCaptureRecords);
        Assert.AreEqual(5UL, overrun.RetiredExportRecords);
        CollectionAssert.AreEqual(new ulong[] { 4, 7, 8, 9 },
            overrun.Lanes[0].Segments.Select(segment => segment.FirstEdge).ToArray());
        Assert.HasCount(3, first.Lanes[0].Segments);

        analyzer.Dispose();
        machine.StepEdges(6);
        LogicAnalyzerReadout closed = analyzer.ReadAvailable();
        Assert.IsTrue(closed.Closed);
        CollectionAssert.AreEqual(overrun.Lanes[0].Segments.ToArray(), closed.Lanes[0].Segments.ToArray());
        using var csv = new MemoryStream();
        analyzer.WriteCsv(csv);
        string[] rows = ReadCsvRows(csv);
        Assert.HasCount(4, rows);
        CollectionAssert.AreEqual(new[] { "7", "8", "9" }, rows.Skip(1).Select(row => row.Split(',')[9]).ToArray());
        Assert.IsTrue(rows.Skip(1).All(row => row.EndsWith(",Change,7")));
    }

    private static string[] ReadCsvRows(MemoryStream csv) =>
        Encoding.UTF8.GetString(csv.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private static NesMachine PowerOn()
    {
        var machine = new NesMachine();
        machine.InsertCartridge(NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Horizontal,
            new byte[16_384], new byte[8_192]));
        machine.PowerOn();
        return machine;
    }
}
