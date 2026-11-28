namespace SDNES.Observation;

public enum VideoEventKind
{
    FrameStart,
    Pixel
}

public readonly record struct VideoEvent(
    Guid SessionId, ulong Edge, ulong Frame, VideoEventKind Kind,
    int Scanline, int Dot, byte X, byte Y, byte PaletteCode, byte Emphasis);

public readonly record struct AudioEvent(
    Guid SessionId, ulong Edge, byte Pulse1, byte Pulse2, byte Triangle, byte Noise, byte Dmc);
