using SDNES.Observation;

namespace SDNES.Presentation;

public readonly record struct WaveformSegment(ulong FirstEdge, ulong LastEdge, SignalReading Reading);

public sealed record DigitalWaveform(
    SignalDescription Signal,
    int? Bit,
    IReadOnlyList<WaveformSegment> Segments,
    ulong DroppedCount)
{
    /// <summary>Projects a drained trace batch onto one signal or one bit of a packed bus.</summary>
    public static DigitalWaveform FromTrace(
        ObservationBatch<TraceRecord> batch, SignalDescription signal, int? bit = null)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(signal);
        if (bit is int selectedBit && (selectedBit < 0 || selectedBit >= signal.Width || selectedBit >= 32))
            throw new ArgumentOutOfRangeException(nameof(bit));

        var segments = new List<WaveformSegment>();
        TraceRecord? previousSample = null;
        bool containsTrigger = batch.Records.Any(record => record.Kind == TraceRecordKind.Trigger);
        foreach (TraceRecord record in batch.Records)
        {
            if (!StringComparer.Ordinal.Equals(record.SignalId, signal.Id))
                continue;

            if (previousSample is TraceRecord previous)
            {
                if (record.Edge <= previous.Edge)
                    throw new ArgumentException("A signal's trace samples must be in increasing edge order.", nameof(batch));

                AppendSegment(previous, record.Edge - 1);
            }
            previousSample = record;
        }

        if (previousSample is TraceRecord finalSample)
            AppendSegment(finalSample, batch.Records[^1].Edge);

        return new DigitalWaveform(signal, bit, segments.AsReadOnly(), batch.DroppedCount);

        void AppendSegment(TraceRecord sample, ulong lastObservedEdge)
        {
            // The attachment sample establishes one point. The capture observed no
            // transitions between that point and a later trigger.
            ulong lastEdge = containsTrigger && sample.Kind == TraceRecordKind.Initial
                ? sample.Edge
                : lastObservedEdge;
            SignalReading reading = sample.Reading;
            if (bit is int bitIndex)
            {
                reading = new SignalReading(
                    (reading.Value >> bitIndex) & 1,
                    (reading.DrivenMask >> bitIndex) & 1,
                    (reading.KnownMask >> bitIndex) & 1,
                    (reading.ConflictMask >> bitIndex) & 1);
            }

            // Transitions on other bits need no boundary on the selected lane.
            if (segments.Count > 0 && sample.Edge > 0 && segments[^1].LastEdge == sample.Edge - 1
                && segments[^1].Reading == reading)
            {
                segments[^1] = segments[^1] with { LastEdge = lastEdge };
            }
            else
            {
                segments.Add(new WaveformSegment(sample.Edge, lastEdge, reading));
            }
        }
    }
}
