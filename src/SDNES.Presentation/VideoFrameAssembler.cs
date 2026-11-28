using SDNES.Observation;

namespace SDNES.Presentation;

public sealed record DisplayFrame(
    Guid SessionId, ulong Frame, ulong FirstEdge, ulong LastEdge, IReadOnlyList<uint> OpaqueArgbPixels);

public sealed class VideoFrameAssembler
{
    public const int Width = 256;
    public const int Height = 240;

    private readonly uint[] pixels = new uint[Width * Height];
    private VideoEvent? frameStart;
    private int nextPixel;
    private ulong droppedRecords;

    public IReadOnlyList<DisplayFrame> AcceptVideoBatch(ObservationBatch<VideoEvent> batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.DroppedCount != droppedRecords)
        {
            // The oldest records may have been lost between drains. Start only
            // from a frame marker that survived the overrun.
            DiscardIncompleteFrame();
            droppedRecords = batch.DroppedCount;
        }

        var completed = new List<DisplayFrame>();
        foreach (VideoEvent video in batch.Records)
        {
            if (AcceptVideoEvent(video) is DisplayFrame frame)
                completed.Add(frame);
        }

        return completed.AsReadOnly();
    }

    public DisplayFrame? AcceptVideoEvent(VideoEvent video)
    {
        if (video.Kind == VideoEventKind.FrameStart)
        {
            frameStart = video;
            nextPixel = 0;
            return null;
        }

        if (frameStart is not VideoEvent first)
            return null;
        if (video.SessionId != first.SessionId || video.Frame != first.Frame
            || video.X != nextPixel % Width || video.Y != nextPixel / Width)
        {
            // A dropped record cannot leave stale pixels in a displayed frame.
            frameStart = null;
            return null;
        }

        pixels[nextPixel++] = NtscDisplayPalette.ToOpaqueArgb(video.PaletteCode, video.Emphasis);
        if (nextPixel != pixels.Length)
            return null;

        frameStart = null;
        return new DisplayFrame(video.SessionId, video.Frame, first.Edge, video.Edge,
            Array.AsReadOnly((uint[])pixels.Clone()));
    }

    public void DiscardIncompleteFrame() => frameStart = null;
}
