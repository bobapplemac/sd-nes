using SDNES.Cartridges;

namespace SDNES.Observation;

public enum SignalKind
{
    Wire,
    AddressBus,
    BidirectionalDataBus,
    RegisterOrCounter
}

public enum SignalDirection
{
    Input,
    Output,
    Bidirectional
}

public sealed record SignalDescription(
    string Id, int Width, SignalKind Kind, bool ActiveLow, SignalDirection? Direction = null);

public readonly record struct SignalReading(uint Value, uint DrivenMask, uint KnownMask, uint ConflictMask);

public sealed record ReferenceConfiguration(
    string Console, string Motherboard, string Cpu, string Ppu,
    int PpuStartupOffset, NromVariant? Cartridge, NametableMirroring? Mirroring)
{
    public string? MappedCartridge { get; init; }
}

public sealed record MachineSnapshot(
    MachineState State,
    ReferenceConfiguration? Configuration,
    IReadOnlyDictionary<string, SignalReading> Signals)
{
    public IReadOnlyList<string> UnavailableSignalIds { get; init; } = [];
}

// These pins and registers may reflect a partial transition. The fault identifies both boundaries.
public sealed record FaultedHardwareSnapshot(MachineState LastCompletedState, ReferenceConfiguration Configuration,
    IReadOnlyDictionary<string, SignalReading> Signals)
{
    public MachineFault Fault => LastCompletedState.Fault!;
}

public enum MemoryRegion
{
    Wram,
    Ciram,
    PrgRom,
    ChrRom,
    PrimaryOam,
    SecondaryOam,
    Palette
}

public sealed record PhysicalMemoryRead(
    Guid SessionId, ulong Edge, MemoryRegion Region, int Offset, IReadOnlyList<byte> Bytes)
{
    public int RegionCapacity { get; init; }
    public MachineFault? Fault { get; init; }
    public bool IsPartiallySettled => Fault is not null;
}
