using System.Text;
using SDNES.Cartridges;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class TraceCsvTests
{
    [TestMethod]
    public void ExportUsesTheSameDrainedRecordsAsTheWaveformAndPreservesOverruns()
    {
        using var machine = new NesMachine(ppuStartupOffset: 4);
        machine.InsertCartridge(NromCartridge.Create(
            NromVariant.Nrom128, NametableMirroring.Vertical, new byte[16_384], new byte[8_192]));
        machine.PowerOn();
        const string masterClock = "Board.MasterClock";
        using TraceCapture capture = machine.CreateTraceCapture([masterClock], 2);
        ulong settledEdge = machine.StepEdges(5).Edge;
        ObservationBatch<TraceRecord> batch = capture.ReadAvailable();
        var lane = new DigitalWaveformLane(capture.Signals.Single());
        DigitalWaveform waveform = lane.AcceptTraceBatch(batch, settledEdge);
        Assert.AreEqual(4UL, waveform.DroppedCount);

        machine.StepEdges(1);
        using var destination = new MemoryStream();
        TraceCsv.Write(destination, capture, batch);

        Assert.IsTrue(destination.CanWrite);
        byte[] bytes = destination.ToArray();
        Assert.IsFalse(bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble));
        string[] lines = Encoding.UTF8.GetString(bytes).Split('\n');
        Assert.HasCount(4, lines);
        StringAssert.EndsWith(lines[0], "value,driven_mask,known_mask,conflict_mask,kind,dropped_total");
        StringAssert.StartsWith(lines[1], $"{capture.SessionId:D},");
        StringAssert.Contains(lines[1], ",4,Nrom128,Vertical,settled-master-transition,4,Board.MasterClock,1,0x1,0x1,0x1,0x0,Change,4");
        StringAssert.EndsWith(lines[2], ",5,Board.MasterClock,1,0x0,0x1,0x1,0x0,Change,4");
        Assert.AreEqual(string.Empty, lines[3]);
        Assert.AreEqual(6UL, capture.ReadAvailable().Records.Single().Edge);
    }
}
