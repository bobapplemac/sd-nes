using SDNES.Observation;

namespace SDNES.Presentation;

public sealed record LogicAnalyzerLane(string SignalId, int? Bit = null);

public sealed record LogicAnalyzerReadout(
    Guid SessionId, IReadOnlyList<DigitalWaveform> Lanes, ulong DroppedCaptureRecords,
    ulong RetiredExportRecords, bool WaveformHistoryTrimmed, bool Closed);

/// <summary>Owns one analyzer view's trace and bounded display and export history.</summary>
public sealed class LogicAnalyzerCapture : IDisposable
{
    private readonly NesMachine machine;
    private readonly TraceCapture capture;
    private readonly LaneHistory[] lanes;
    private readonly Queue<TraceRecord> exportRecords = new();
    private readonly int recordCapacity;
    private readonly int segmentsPerLane;
    private ulong droppedCaptureRecords;
    private ulong retiredExportRecords;
    private bool waveformHistoryTrimmed;
    private bool closed;

    public LogicAnalyzerCapture(NesMachine machine, IReadOnlyList<LogicAnalyzerLane> selection,
        int recordCapacity, int segmentsPerLane, TraceTrigger? trigger = null)
        : this(machine, selection, recordCapacity, segmentsPerLane, trigger, previous: null)
    {
    }

    public LogicAnalyzerCapture(NesMachine machine, IReadOnlyList<LogicAnalyzerLane> selection,
        int recordCapacity, int segmentsPerLane, TraceTrigger? trigger, LogicAnalyzerCapture? previous)
    {
        ArgumentNullException.ThrowIfNull(machine);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recordCapacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(segmentsPerLane);
        if (selection.Count == 0)
            throw new ArgumentException("Select at least one waveform lane.", nameof(selection));

        this.machine = machine;
        this.recordCapacity = recordCapacity;
        this.segmentsPerLane = segmentsPerLane;
        var signals = machine.GetSignalDescriptions().ToDictionary(signal => signal.Id, StringComparer.Ordinal);
        lanes = new LaneHistory[selection.Count];
        var selectedSignals = new List<string>();
        for (int index = 0; index < selection.Count; index++)
        {
            LogicAnalyzerLane lane = selection[index];
            ArgumentNullException.ThrowIfNull(lane);
            if (!signals.TryGetValue(lane.SignalId, out SignalDescription? signal))
                throw new ArgumentException($"Unknown signal '{lane.SignalId}'.", nameof(selection));
            lanes[index] = new LaneHistory(new DigitalWaveformLane(signal, lane.Bit, waitsForTrigger: trigger is not null));
            selectedSignals.Add(signal.Id);
        }
        string[] signalIds = selectedSignals.Distinct(StringComparer.Ordinal).ToArray();
        capture = previous is null
            ? machine.CreateTraceCapture(signalIds, recordCapacity, trigger)
            : machine.ReplaceTraceCapture(previous.capture, signalIds, recordCapacity, trigger);
    }

    public LogicAnalyzerReadout ReadAvailable()
    {
        ulong settledEdge;
        try
        {
            settledEdge = machine.GetState().Edge;
        }
        catch (ObjectDisposedException)
        {
            // The capture is closed and uses its last recorded edge instead.
            settledEdge = 0;
        }

        ObservationBatch<TraceRecord> batch = capture.ReadAvailable();
        droppedCaptureRecords = batch.DroppedCount;
        closed = batch.Closed;
        foreach (TraceRecord record in batch.Records)
        {
            if (exportRecords.Count == recordCapacity)
            {
                exportRecords.Dequeue();
                retiredExportRecords++;
            }
            exportRecords.Enqueue(record);
        }

        var waveforms = new DigitalWaveform[lanes.Length];
        for (int index = 0; index < lanes.Length; index++)
        {
            LaneHistory lane = lanes[index];
            DigitalWaveform newest = lane.Projector.AcceptTraceBatch(batch, settledEdge);
            foreach (WaveformSegment segment in newest.Segments)
                DigitalWaveform.AddSegment(lane.Segments, segment);
            int excess = lane.Segments.Count - segmentsPerLane;
            if (excess > 0)
            {
                lane.Segments.RemoveRange(0, excess);
                waveformHistoryTrimmed = true;
            }
            waveforms[index] = newest with { Segments = Array.AsReadOnly(lane.Segments.ToArray()) };
        }

        return new LogicAnalyzerReadout(capture.SessionId, Array.AsReadOnly(waveforms),
            droppedCaptureRecords, retiredExportRecords, waveformHistoryTrimmed, closed);
    }

    /// <summary>Exports the retained records from completed reads without draining the capture again.</summary>
    public void WriteCsv(Stream destination) => TraceCsv.Write(destination, capture,
        new ObservationBatch<TraceRecord>(exportRecords.ToArray(), droppedCaptureRecords + retiredExportRecords, closed));

    public void Dispose() => capture.Dispose();

    private sealed class LaneHistory(DigitalWaveformLane projector)
    {
        public DigitalWaveformLane Projector { get; } = projector;
        public List<WaveformSegment> Segments { get; } = [];
    }
}
