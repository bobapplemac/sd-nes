using System.Diagnostics;

namespace SDNES.Core.Tests;

internal static class PacedExecutionTest
{
    public static async Task WaitForSettledEdgeAsync(NesMachine machine, ulong targetEdge)
    {
        TimeSpan timeout = TimeSpan.FromSeconds(5);
        Stopwatch elapsed = Stopwatch.StartNew();
        MachineState state = machine.GetState();
        while (state.Edge < targetEdge && state.PowerState == MachinePowerState.Running && elapsed.Elapsed < timeout)
        {
            // A view's refresh delay gives the runner time between admitted reads.
            await Task.Delay(10);
            state = machine.GetState();
        }
        Assert.IsTrue(state.Edge >= targetEdge,
            $"Expected settled edge {targetEdge}. Last edge {state.Edge}, {state.PowerState}. Fault {state.Fault}.");
    }
}
