namespace SDNES.Hardware;

internal sealed class MasterOscillator
{
    // The CPU boundary is on a rising master edge. Starting high places the first
    // ordinary rising transition at edge 2 and the cold reset release at edge 24.
    public Signal Clock { get; } = new() { Value = true };
    public ulong MasterTransition { get; private set; }

    public void AdvanceMasterTransition()
    {
        Clock.Value = !Clock.Value;
        MasterTransition++;
    }
}
