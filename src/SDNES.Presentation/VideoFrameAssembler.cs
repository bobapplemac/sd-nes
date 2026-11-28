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
