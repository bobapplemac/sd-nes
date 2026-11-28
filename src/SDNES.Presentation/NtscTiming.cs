namespace SDNES.Presentation;

public static class NtscTiming
{
    // The master oscillator is 236,250,000/11 Hz and has two transitions per period.
    internal const uint MasterTransitionsNumerator = 472_500_000;
    internal const uint MasterTransitionsDenominator = 11;
    public const double NativeMasterTransitionsPerSecond = (double)MasterTransitionsNumerator / MasterTransitionsDenominator;

    public static TimeSpan SimulatedDuration(ulong masterTransitions) =>
        TimeSpan.FromSeconds(masterTransitions / NativeMasterTransitionsPerSecond);
}
