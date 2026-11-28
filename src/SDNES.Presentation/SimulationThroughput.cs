namespace SDNES.Presentation;

public readonly record struct SimulationThroughput(double MasterTransitionsPerSecond, double CpuCyclesPerSecond,
    double PpuDotsPerSecond, double GeneratedFramesPerSecond)
{
    public double NativeSpeedRatio => MasterTransitionsPerSecond / NtscTiming.NativeMasterTransitionsPerSecond;

    public static SimulationThroughput? SincePowerOn(MachinePerformanceSnapshot current) =>
        Between(new MachinePerformanceSnapshot(current.SessionId, MachinePowerState.Paused, 0, 0, 0, 0,
            TimeSpan.Zero, null), current);

    public static SimulationThroughput? Between(MachinePerformanceSnapshot earlier, MachinePerformanceSnapshot later)
    {
        if (earlier.SessionId != later.SessionId || earlier.ActiveWallTime >= later.ActiveWallTime
            || earlier.MasterTransitions > later.MasterTransitions || earlier.CpuCycles > later.CpuCycles
            || earlier.PpuDots > later.PpuDots || earlier.GeneratedFrames > later.GeneratedFrames)
            return null;

        double seconds = (later.ActiveWallTime - earlier.ActiveWallTime).TotalSeconds;
        return new SimulationThroughput((later.MasterTransitions - earlier.MasterTransitions) / seconds,
            (later.CpuCycles - earlier.CpuCycles) / seconds, (later.PpuDots - earlier.PpuDots) / seconds,
            (later.GeneratedFrames - earlier.GeneratedFrames) / seconds);
    }
}
