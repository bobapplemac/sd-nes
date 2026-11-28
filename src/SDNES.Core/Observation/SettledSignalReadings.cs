using SDNES.Hardware;

namespace SDNES.Observation;

// A view of one admitted edge. The machine owns the scratch arrays and holds its execution lock.
internal readonly ref struct SettledSignalReadings
{
    private readonly Motherboard board;
    private readonly ulong edge;
    private readonly ReadOnlySpan<SignalReading> checkpoint;
    private readonly Span<SignalReading> acquired;
    private readonly Span<ulong?> acquiredAtEdge;

    public SettledSignalReadings(Motherboard board, ulong edge, ReadOnlySpan<SignalReading> checkpoint,
        Span<SignalReading> acquired, Span<ulong?> acquiredAtEdge)
    {
        this.board = board;
        this.edge = edge;
        this.checkpoint = checkpoint;
        this.acquired = acquired;
        this.acquiredAtEdge = acquiredAtEdge;
    }

    public SignalReading Read(int index)
    {
        if (!checkpoint.IsEmpty)
            return checkpoint[index];

        if (acquiredAtEdge[index] != edge)
        {
            acquired[index] = SignalCatalog.ReadSettledSignal(board, index);
            acquiredAtEdge[index] = edge;
        }
        return acquired[index];
    }
}
