using System.Runtime.Versioning;
using NAudio.Wave;

namespace SDNES.Desktop;

[SupportedOSPlatform("windows")]
internal sealed class WindowsAudioOutput : IDisposable
{
    private const int SampleRate = 48_000;
    private readonly BufferedWaveProvider queue = new(WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 1))
    {
        BufferDuration = TimeSpan.FromMilliseconds(500)
    };
    private readonly WaveOutEvent device = new() { DesiredLatency = 100 };
    private float previousInput;
    private float previousOutput;

    public WindowsAudioOutput()
    {
        try
        {
            device.Init(queue);
        }
        catch
        {
            device.Dispose();
            throw;
        }
    }

    public bool EnqueueSamples(IReadOnlyList<float> samples)
    {
        if (samples.Count == 0)
            return false;

        var pcm = new float[samples.Count];
        var bytes = new byte[pcm.Length * sizeof(float)];
        bool queueOverran = bytes.Length > queue.BufferLength - queue.BufferedBytes;
        if (queueOverran)
            Clear();

        for (int sample = 0; sample < pcm.Length; sample++)
        {
            float input = samples[sample];
            // The presentation mixer is unipolar. Remove DC only at the host output.
            previousOutput = input - previousInput + 0.995f * previousOutput;
            previousInput = input;
            pcm[sample] = Math.Clamp(previousOutput * 0.35f, -1, 1);
        }

        Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        queue.AddSamples(bytes, 0, bytes.Length);
        if (device.PlaybackState != PlaybackState.Playing)
            device.Play();
        return queueOverran;
    }

    public void Clear()
    {
        device.Stop();
        queue.ClearBuffer();
        previousInput = 0;
        previousOutput = 0;
    }

    public void Dispose() => device.Dispose();
}
