namespace SDNES.Hardware;

// One 4021 shift register with active-low button inputs.
internal sealed class StandardController(Signal parallelLoad, Signal clock, Signal serialDataN)
{
    private byte shiftRegister = byte.MaxValue;
    private bool previousParallelLoad = parallelLoad.Value;
    private bool previousClockLevel = clock.Value;

    public ControllerButtons PressedButtons { get; set; }
    public byte ShiftRegister => shiftRegister;


    public void SampleLoadAndClock()
    {
        if (parallelLoad.Value || previousParallelLoad)
        {
            shiftRegister = (byte)((byte)PressedButtons ^ byte.MaxValue);
        }
        else if (!previousClockLevel && clock.Value)
        {
            // Fill the vacated position with raw low. The board inverts it to a CPU-visible 1.
            shiftRegister >>= 1;
        }

        previousParallelLoad = parallelLoad.Value;
        previousClockLevel = clock.Value;
        serialDataN.Value = (shiftRegister & 1) != 0;
    }
}
