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
        ValidateBit(signal, bit);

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
            AddSegment(segments, new WaveformSegment(sample.Edge, lastEdge, ProjectBit(sample.Reading, bit)));
        }
    }

    internal static void ValidateBit(SignalDescription signal, int? bit)
    {
        if (bit is int selectedBit && (selectedBit < 0 || selectedBit >= signal.Width || selectedBit >= 32))
            throw new ArgumentOutOfRangeException(nameof(bit));
    }

    internal static SignalReading ProjectBit(SignalReading reading, int? bit) => bit is int index
        ? new SignalReading((reading.Value >> index) & 1, (reading.DrivenMask >> index) & 1,
            (reading.KnownMask >> index) & 1, (reading.ConflictMask >> index) & 1)
        : reading;

    internal static void AddSegment(List<WaveformSegment> segments, WaveformSegment next)
    {
        // Transitions on other bits need no boundary on the selected lane.
        if (segments.Count > 0 && next.FirstEdge > 0 && segments[^1].LastEdge == next.FirstEdge - 1
            && segments[^1].Reading == next.Reading)
        {
            segments[^1] = segments[^1] with { LastEdge = next.LastEdge };
        }
        else
        {
            segments.Add(next);
        }
    }
}
