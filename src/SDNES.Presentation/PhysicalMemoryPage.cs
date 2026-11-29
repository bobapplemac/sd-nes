using SDNES.Observation;

namespace SDNES.Presentation;

public sealed record PhysicalMemoryRow(int ChipOffset, IReadOnlyList<byte> Bytes);

public sealed record PhysicalMemoryPage(
    Guid SessionId,
    ulong Edge,
    MemoryRegion Region,
    int ChipOffset,
    int Length,
    IReadOnlyList<PhysicalMemoryRow> Rows)
{
    public const int BytesPerRow = 16;
    public int RegionCapacity { get; init; }
    public bool IsPartiallySettled { get; init; }

    public static PhysicalMemoryPage Capture(NesMachine machine, MemoryRegion region, int chipOffset, int length,
        bool inspectFaultedHardware = false)
    {
        ArgumentNullException.ThrowIfNull(machine);
        PhysicalMemoryRead read = inspectFaultedHardware ? machine.InspectFaultedPhysicalMemory(region, chipOffset, length)
            : machine.InspectPhysicalMemory(region, chipOffset, length);
        var rows = new List<PhysicalMemoryRow>();

        // One inspection supplies the entire page, even while the machine runs.
        // Align row boundaries to chip offsets and keep only the requested bytes.
        int bytesShown = 0;
        while (bytesShown < read.Bytes.Count)
        {
            int rowOffset = read.Offset + bytesShown;
            int bytesUntilNextRow = BytesPerRow - rowOffset % BytesPerRow;
            int rowLength = Math.Min(bytesUntilNextRow, read.Bytes.Count - bytesShown);
            var rowBytes = new byte[rowLength];
            for (int index = 0; index < rowLength; index++)
                rowBytes[index] = read.Bytes[bytesShown + index];

            rows.Add(new PhysicalMemoryRow(rowOffset, Array.AsReadOnly(rowBytes)));
            bytesShown += rowLength;
        }

        return new PhysicalMemoryPage(read.SessionId, read.Edge, read.Region, read.Offset,
            read.Bytes.Count, rows.AsReadOnly())
        {
            RegionCapacity = read.RegionCapacity,
            IsPartiallySettled = read.IsPartiallySettled
        };
    }
}
