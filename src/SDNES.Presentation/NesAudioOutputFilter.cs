namespace SDNES.Presentation;

public sealed class NesAudioOutputFilter
{
    private float previousInput;
    private float previousOutput;

    public float RemoveDcAndSetGain(float input)
    {
        // The DAC mix is unipolar. AC coupling belongs to audio presentation.
        previousOutput = input - previousInput + 0.995f * previousOutput;
        previousInput = input;
        return Math.Clamp(previousOutput * 0.35f, -1, 1);
    }

    public void Clear()
    {
        previousInput = 0;
        previousOutput = 0;
    }
}
