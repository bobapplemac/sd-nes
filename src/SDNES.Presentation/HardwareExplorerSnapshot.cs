using SDNES.Observation;

namespace SDNES.Presentation;

public sealed record HardwareExplorerSignal(SignalDescription Description, SignalReading? Reading);

public sealed record HardwareExplorerSection(
    string Label,
    string? ModelingNote,
    IReadOnlyList<HardwareExplorerSignal> Signals,
    IReadOnlyList<MemoryRegion> MemoryRegions);

public sealed record HardwareExplorerSnapshot(
    MachineState State,
    ReferenceConfiguration? Configuration,
    IReadOnlyList<HardwareExplorerSection> Sections)
{
    public MachineFault? LiveFault { get; init; }

    public static HardwareExplorerSnapshot Capture(NesMachine machine, bool inspectFaultedHardware = false)
    {
        ArgumentNullException.ThrowIfNull(machine);
        FaultedHardwareSnapshot? live = inspectFaultedHardware ? machine.InspectFaultedHardware() : null;
        MachineSnapshot? settled = live is null ? machine.GetSnapshot() : null;
        MachineState state = live?.LastCompletedState ?? settled!.State;
        IReadOnlyDictionary<string, SignalReading> readings = live?.Signals ?? settled!.Signals;
        ILookup<BoardSection, SignalDescription> descriptions = machine.GetSignalDescriptions()
            .ToLookup(description => SectionForSignal(description.Id));

        HardwareExplorerSection[] sections =
        [
            Describe(BoardSection.SharedConnections, "Motherboard connections"),
            Describe(BoardSection.ClockAndReset, "Master clock and reset",
                "Ideal oscillator and deterministic shared reset under the successful-authentication assumption."),
            Describe(BoardSection.Wram, "U1 · WRAM", null, MemoryRegion.Wram),
            Describe(BoardSection.AddressLatch, "U2 · PPU address latch"),
            Describe(BoardSection.CpuDecoder, "U3 · CPU address decoder",
                "Stateless logical equivalent of the used SN74LS139 select outputs."),
            Describe(BoardSection.Ciram, "U4 · CIRAM", null, MemoryRegion.Ciram),
            Describe(BoardSection.Ppu, "U5 · RP2C02G-0 PPU", null,
                MemoryRegion.PrimaryOam, MemoryRegion.SecondaryOam, MemoryRegion.Palette),
            Describe(BoardSection.Cpu, "U6 · RP2A03G CPU and DMA"),
            Describe(BoardSection.Apu, "U6 · RP2A03G APU"),
            Describe(BoardSection.ControllerBuffers, "U7/U8 · Controller buffers",
                "Logical inverting drivers on the modeled controller data lines."),
            Describe(BoardSection.Controller1, "Controller 1 · 4021 shift register"),
            Describe(BoardSection.Controller2, "Controller 2 · 4021 shift register"),
            Describe(BoardSection.Cartridge, "NROM cartridge", null, MemoryRegion.PrgRom, MemoryRegion.ChrRom)
        ];

        return new HardwareExplorerSnapshot(state, live?.Configuration ?? settled?.Configuration,
            Array.AsReadOnly(sections)) { LiveFault = live?.Fault };

        HardwareExplorerSection Describe(BoardSection section, string label, string? modelingNote = null,
            params MemoryRegion[] memoryRegions)
        {
            HardwareExplorerSignal[] signals = descriptions[section].Select(description => new HardwareExplorerSignal(
                description, readings.TryGetValue(description.Id, out SignalReading reading) ? reading : null))
                .ToArray();
            return new HardwareExplorerSection(label, modelingNote, Array.AsReadOnly(signals),
                Array.AsReadOnly(memoryRegions));
        }
    }

    private static BoardSection SectionForSignal(string signalId) => signalId switch
    {
        "Board.MasterClock" or "Board.ResetN" => BoardSection.ClockAndReset,
        "Board.LatchedPpuLowAddress" => BoardSection.AddressLatch,
        "Board.CpuBusValid" or "Board.WramChipEnableN" or "Board.PpuCpuChipSelectN" or "Board.CartridgeRomSelectN"
            => BoardSection.CpuDecoder,
        "Board.CiramAddress" or "Board.CiramChipEnableN" or "Board.CiramA10" => BoardSection.Ciram,
        "Board.ControllerSerial1N" or "Board.ControllerSerial2N" => BoardSection.ControllerBuffers,
        _ when signalId.StartsWith("Rp2C02G.", StringComparison.Ordinal) => BoardSection.Ppu,
        _ when signalId.StartsWith("Rp2A03G.", StringComparison.Ordinal) => BoardSection.Cpu,
        _ when signalId.StartsWith("Apu.", StringComparison.Ordinal) => BoardSection.Apu,
        _ when signalId.StartsWith("Controller1.", StringComparison.Ordinal) => BoardSection.Controller1,
        _ when signalId.StartsWith("Controller2.", StringComparison.Ordinal) => BoardSection.Controller2,
        _ when signalId.StartsWith("Nrom.", StringComparison.Ordinal) => BoardSection.Cartridge,
        _ => BoardSection.SharedConnections
    };

    private enum BoardSection
    {
        SharedConnections,
        ClockAndReset,
        Wram,
        AddressLatch,
        CpuDecoder,
        Ciram,
        Ppu,
        Cpu,
        Apu,
        ControllerBuffers,
        Controller1,
        Controller2,
        Cartridge
    }
}
