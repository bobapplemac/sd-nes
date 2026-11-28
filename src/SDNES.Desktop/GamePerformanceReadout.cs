using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Media;
using SDNES.Presentation;

namespace SDNES.Desktop;

internal sealed class GamePerformanceReadout : TextBlock
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);
    private MachinePerformanceSnapshot? previous;
    private SimulationThroughput? lastThroughput;
    private long lastRefresh;

    public GamePerformanceReadout() => TextWrapping = TextWrapping.Wrap;

    public void Refresh(NesMachine machine, MachineControlSnapshot control)
    {
        if (previous is { } prior && prior.SessionId == control.State.SessionId
            && prior.PowerState == control.State.PowerState && prior.TargetMasterEdgesPerSecond == control.TargetMasterEdgesPerSecond
            && Stopwatch.GetElapsedTime(lastRefresh) < RefreshInterval)
            return;

        MachinePerformanceSnapshot current = machine.GetPerformanceSnapshot();
        lastRefresh = Stopwatch.GetTimestamp();
        if (previous is not { } start || start.SessionId != current.SessionId
            || current.PowerState == MachinePowerState.Running && start.PowerState != MachinePowerState.Running)
            lastThroughput = null;
        else if (current.PowerState == MachinePowerState.Running && start.PowerState == MachinePowerState.Running
            && (lastThroughput is null || current.ActiveWallTime - start.ActiveWallTime >= RefreshInterval / 2))
            lastThroughput = SimulationThroughput.Between(start, current) ?? lastThroughput;
        previous = current;

        string configured = current.TargetMasterEdgesPerSecond is double target ? $"{FormatRate(target)} transitions/s" : "Unlimited";
        string totals = $"{current.PowerState} · Configured {configured} · "
            + $"{NtscTiming.SimulatedDuration(current.MasterTransitions).TotalSeconds:0.000###} simulated s · "
            + $"{current.ActiveWallTime.TotalSeconds:0.000###} active wall s";
        SimulationThroughput? throughput = current.PowerState switch
        {
            MachinePowerState.Running => lastThroughput,
            MachinePowerState.Paused or MachinePowerState.Faulted => SimulationThroughput.SincePowerOn(current),
            _ => null
        };
        if (throughput is not { } measured)
        {
            Text = $"{totals}\n" + (current.PowerState == MachinePowerState.Running ? "Measuring throughput…" : "No active throughput");
            return;
        }

        string speed = measured.NativeSpeedRatio switch
        {
            0 => "no advance",
            < 1 => $"{1 / measured.NativeSpeedRatio:N2}× slower",
            > 1 => $"{measured.NativeSpeedRatio:N2}× faster",
            _ => "real time"
        };
        string label = current.PowerState == MachinePowerState.Running ? "Achieved" : "Session active average";
        Text = $"{totals}\n{label} · {FormatRate(measured.MasterTransitionsPerSecond)} transitions/s · "
            + $"{FormatRate(measured.CpuCyclesPerSecond)} CPU cycles/s · {FormatRate(measured.PpuDotsPerSecond)} PPU dots/s · "
            + $"{FormatRate(measured.GeneratedFramesPerSecond)} generated frames/s · {measured.NativeSpeedRatio * 100:G4}% NTSC · {speed}";
    }

    private static string FormatRate(double rate) => rate is >= 0.001 and < 1e12 ? $"{rate:#,0.###}" : $"{rate:G4}";
}
