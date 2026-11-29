using SDNES.Hardware;

namespace SDNES.Observation;

// A view of one admitted edge. The machine owns the scratch arrays and holds its execution lock.
internal readonly ref struct SettledSignalReadings
{
    private readonly Motherboard board;
    private readonly ulong edge;
    private readonly Span<SignalReading> acquired;
    private readonly Span<ulong?> acquiredAtEdge;

    public SettledSignalReadings(Motherboard board, ulong edge, Span<SignalReading> acquired, Span<ulong?> acquiredAtEdge)
    {
        this.board = board;
        this.edge = edge;
        this.acquired = acquired;
        this.acquiredAtEdge = acquiredAtEdge;
    }

    public SignalReading Read(int index)
    {
        if (acquiredAtEdge[index] != edge)
        {
            acquired[index] = SignalCatalog.ReadSettledSignal(board, index);
            acquiredAtEdge[index] = edge;
        }
        return acquired[index];
    }
}
