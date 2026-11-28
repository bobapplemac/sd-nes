using SDNES.Observation;

namespace SDNES.Presentation;

/// <summary>Projects successive drains of one trace onto a signal or a single bus bit.</summary>
public sealed class DigitalWaveformLane
{
    private readonly SignalDescription signal;
    private readonly int? bit;
    private readonly bool waitsForTrigger;
    private SignalReading heldReading;
    private ulong? nextUnreportedEdge;
    private ulong? lastRecordedEdge;
    private ulong droppedRecords;

    public DigitalWaveformLane(SignalDescription signal, int? bit = null, bool waitsForTrigger = false)
    {
        ArgumentNullException.ThrowIfNull(signal);
        DigitalWaveform.ValidateBit(signal, bit);
        this.signal = signal;
        this.bit = bit;
        this.waitsForTrigger = waitsForTrigger;
    }

    // For an open capture, use the machine's settled edge read before the drain.
    public DigitalWaveform AcceptTraceBatch(ObservationBatch<TraceRecord> batch, ulong observedThroughEdge)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.DroppedCount != droppedRecords)
        {
            nextUnreportedEdge = null;
            droppedRecords = batch.DroppedCount;
        }

        // Trace records for an edge are published together. A drain can already
        // contain a complete edge newer than the machine snapshot.
        if (batch.Records.Count != 0)
            lastRecordedEdge = batch.Records[^1].Edge;
        ulong? coveredThrough = batch.Closed ? lastRecordedEdge : Math.Max(observedThroughEdge, lastRecordedEdge ?? 0);

        var segments = new List<WaveformSegment>();
        foreach (TraceRecord record in batch.Records)
        {
            if (!StringComparer.Ordinal.Equals(record.SignalId, signal.Id))
                continue;

            if (nextUnreportedEdge is ulong firstEdge)
            {
                if (record.Edge < firstEdge)
                    throw new ArgumentException("Trace batches must be in settled edge order.", nameof(batch));
                if (record.Edge > firstEdge)
                    DigitalWaveform.AddSegment(segments, new WaveformSegment(firstEdge, record.Edge - 1, heldReading));
            }

            SignalReading reading = DigitalWaveform.ProjectBit(record.Reading, bit);
            if (waitsForTrigger && record.Kind == TraceRecordKind.Initial)
            {
                // The attachment reading has no coverage through the trigger gap.
                DigitalWaveform.AddSegment(segments, new WaveformSegment(record.Edge, record.Edge, reading));
            }
            else
            {
                heldReading = reading;
                nextUnreportedEdge = record.Edge;
            }
        }
        // A closed reader gives no coverage beyond its final recorded edge.
        if (coveredThrough is ulong lastEdge && nextUnreportedEdge is ulong tail && tail <= lastEdge)
        {
            DigitalWaveform.AddSegment(segments, new WaveformSegment(tail, lastEdge, heldReading));
            nextUnreportedEdge = lastEdge == ulong.MaxValue ? null : lastEdge + 1;
        }

        return new DigitalWaveform(signal, bit, segments.AsReadOnly(), droppedRecords);
    }
}
