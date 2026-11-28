namespace SDNES;

public enum MachinePowerState
{
    Off,
    Paused,
    Running,
    Faulted
}

public sealed record MachineFault(Guid SessionId, ulong AttemptedEdge, string Access, int? Address, byte KnownMask);

public sealed record MachineState(
    Guid SessionId,
    ulong Edge,
    MachinePowerState PowerState,
    bool ResetAsserted,
    bool MasterClock,
    int CpuCyclePhase,
    int Scanline,
    int Dot,
    MachineFault? Fault);

public sealed record MachineControlSnapshot(
    MachineState State,
    bool CartridgeInserted,
    double? TargetMasterEdgesPerSecond);

public readonly record struct MachinePerformanceSnapshot(Guid SessionId, MachinePowerState PowerState,
    ulong MasterTransitions, ulong CpuCycles, ulong PpuDots, ulong GeneratedFrames,
    TimeSpan ActiveWallTime, double? TargetMasterEdgesPerSecond);

public enum MachineInputKind
{
    ControllerButtons,
    WarmReset
}

public sealed record ScheduledInput(
    ulong TargetEdge,
    ulong AdmissionOrder,
    MachineInputKind Kind,
    int? ControllerPort,
    ControllerButtons Buttons);
