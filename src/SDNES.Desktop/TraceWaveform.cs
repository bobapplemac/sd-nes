using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Desktop;

internal sealed class TraceWaveform : Control
{
    private static readonly Pen Known = new(Brushes.LightGreen, 2);
    private static readonly Pen Retained = new(Brushes.Gold, 2);
    private static readonly Pen Unknown = new(Brushes.Plum, 2);
    private static readonly Pen Contended = new(Brushes.Salmon, 2);
    private IReadOnlyList<DigitalWaveform> lanes = [];
    private ulong firstEdge;
    private ulong lastEdge;

    public void ShowLanes(IReadOnlyList<DigitalWaveform> waveforms, ulong firstVisibleEdge, ulong lastVisibleEdge)
    {
        lanes = waveforms;
        firstEdge = firstVisibleEdge;
        lastEdge = lastVisibleEdge;
        InvalidateVisual();
    }

    public string? DescribeSampleAt(Point position)
    {
        if (lanes.Count == 0 || position.X < 8 || position.X >= Bounds.Width - 8 ||
            position.Y < 0 || position.Y >= Bounds.Height)
            return null;

        int laneIndex = (int)(position.Y / (Bounds.Height / lanes.Count));
        double edgeFraction = (position.X - 8) / (Bounds.Width - 16);
        ulong edge = firstEdge + (ulong)(edgeFraction * ((double)(lastEdge - firstEdge) + 1));
        DigitalWaveform lane = lanes[laneIndex];
        string name = lane.Bit is int bit ? $"{lane.Signal.Id}[{bit}]" : lane.Signal.Id;
        foreach (WaveformSegment segment in lane.Segments)
        {
            if (edge >= segment.FirstEdge && edge <= segment.LastEdge)
                return $"{name} · Edge {edge:N0} · {DescribeReading(lane, segment.Reading)}";
        }
        return $"{name} · Edge {edge:N0} · No sample";
    }

    public static string DescribeReading(DigitalWaveform lane, SignalReading reading)
    {
        SignalDescription description = lane.Bit is null ? lane.Signal : lane.Signal with { Width = 1 };
        string? hex = DigitalReadout.FromSignal(description, reading).HexadecimalValue;
        return $"${hex} · known {reading.KnownMask:X} drive {reading.DrivenMask:X} conflict {reading.ConflictMask:X}";
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));
        if (lanes.Count == 0 || Bounds.Width < 16)
            return;

        double timelineWidth = Bounds.Width - 16;
        double pixelsPerEdge = timelineWidth / ((double)(lastEdge - firstEdge) + 1);
        double laneHeight = Bounds.Height / lanes.Count;
        for (int index = 0; index < lanes.Count; index++)
        {
            DigitalWaveform lane = lanes[index];
            uint widthMask = lane.Bit is not null || lane.Signal.Width == 1
                ? 1 : lane.Signal.Width == 32 ? uint.MaxValue : (1U << lane.Signal.Width) - 1;
            bool singleBit = widthMask == 1;
            double center = laneHeight * (index + 0.5);
            ulong? priorLastEdge = null;
            double priorLevel = 0;
            foreach (WaveformSegment segment in lane.Segments)
            {
                if (segment.LastEdge < firstEdge || segment.FirstEdge > lastEdge)
                    continue;
                ulong start = Math.Max(firstEdge, segment.FirstEdge);
                ulong end = Math.Min(lastEdge, segment.LastEdge);
                double x1 = 8 + (start - firstEdge) * pixelsPerEdge;
                double x2 = 8 + ((double)(end - firstEdge) + 1) * pixelsPerEdge;
                SignalReading reading = segment.Reading;
                bool allKnown = reading.KnownMask == widthMask;
                Pen pen = reading.ConflictMask != 0 ? Contended
                    : !allKnown ? Unknown
                    : lane.Signal.Kind != SignalKind.RegisterOrCounter && reading.DrivenMask != widthMask ? Retained
                    : Known;

                // An unobserved interval has no segment. Only connect adjacent samples.
                bool adjacent = priorLastEdge is ulong previous && start != 0 && previous == start - 1;
                if (singleBit)
                {
                    double level = center + (!allKnown ? 0 : reading.Value == 0 ? 12 : -12);
                    context.DrawLine(pen, new Point(x1, level), new Point(x2, level));
                    if (adjacent && level != priorLevel)
                        context.DrawLine(pen, new Point(x1, priorLevel), new Point(x1, level));
                    priorLevel = level;
                }
                else
                {
                    context.DrawLine(pen, new Point(x1, center - 9), new Point(x2, center - 9));
                    context.DrawLine(pen, new Point(x1, center + 9), new Point(x2, center + 9));
                    context.DrawLine(pen, new Point(x1, center - 9), new Point(x1, center + 9));
                }
                priorLastEdge = end;
            }
        }
    }
}
