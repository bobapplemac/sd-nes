using SDNES.Observation;

namespace SDNES.Presentation;

public sealed record AudioPlaybackBatch(
    IReadOnlyList<float> Samples, ulong DroppedCount, bool Discontinuity, bool Closed);

public sealed class NtscAudioPlayback : IDisposable
{
    private readonly NesMachine machine;
    private readonly ObservationReader<AudioEvent> reader;
    private NtscAudioResampler? resampler;
    private ulong droppedRecords;

    public NtscAudioPlayback(NesMachine machine, int capacity)
    {
        ArgumentNullException.ThrowIfNull(machine);
        this.machine = machine;
        reader = machine.OpenAudioReader(capacity);
    }

    public AudioPlaybackBatch ReadAvailable()
    {
        // Sample the settled edge before draining, so every change through that
        // edge is already in the audio queue or counted as dropped.
        MachineState? watermark;
        try
        {
            watermark = machine.GetState();
        }
        catch (ObjectDisposedException)
        {
            // Machine disposal closes its observation readers.
            watermark = null;
        }
        ObservationBatch<AudioEvent> batch = reader.ReadAvailable();
        bool discontinuity = batch.DroppedCount != droppedRecords;
        droppedRecords = batch.DroppedCount;
        if (batch.Closed || watermark is null)
            return new AudioPlaybackBatch(Array.Empty<float>(), droppedRecords, discontinuity, true);

        if (discontinuity)
            resampler = null;

        AudioEvent[] changes = batch.Records.ToArray();
        int firstChange = 0;
        if (resampler is null)
        {
            if (changes.Length == 0)
                return new AudioPlaybackBatch(Array.Empty<float>(), droppedRecords, discontinuity, false);

            // The first retained event contains all five DAC levels. Its edge
            // starts a new sample grid after lost changes.
            resampler = new NtscAudioResampler(changes[0]);
            firstChange = 1;
        }

        ulong endEdge = changes.Length == 0 ? watermark.Edge : Math.Max(watermark.Edge, changes[^1].Edge);
        IReadOnlyList<float> samples = resampler.ResampleThrough(endEdge, changes.AsSpan(firstChange));
        return new AudioPlaybackBatch(samples, droppedRecords, discontinuity, false);
    }

    public void Dispose() => reader.Dispose();
}
