using System.Runtime.Versioning;
using NAudio.Wave;
using SDNES.Presentation;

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
    private readonly NesAudioOutputFilter outputFilter = new();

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
            pcm[sample] = outputFilter.RemoveDcAndSetGain(samples[sample]);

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
        outputFilter.Clear();
    }

    public void Dispose() => device.Dispose();
}
