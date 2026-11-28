using System.Buffers.Binary;

namespace SDNES.Presentation;

internal sealed class PcmWaveFile : IDisposable
{
    internal const int HeaderBytes = 44;
    private const int BytesPerSample = 2;
    // LIST contains a 28-byte INFO payload. ICMT stores 15 bytes including the terminator, then one pad byte.
    private static ReadOnlySpan<byte> IncompleteMarker => "LIST\u001C\0\0\0INFOICMT\u000F\0\0\0Incomplete WAV\0\0"u8;
    private readonly Stream stream;
    private readonly NesAudioOutputFilter outputFilter = new();

    public PcmWaveFile(Stream stream, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek || !stream.CanWrite)
            throw new NotSupportedException("WAV recording requires a seekable, writable destination.");

        this.stream = stream;
        stream.SetLength(0);
        stream.Position = 0;
        Span<byte> header = stackalloc byte[HeaderBytes];
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt32LittleEndian(header[4..], HeaderBytes - 8);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteUInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteUInt16LittleEndian(header[20..], 1); // Integer PCM
        BinaryPrimitives.WriteUInt16LittleEndian(header[22..], 1); // Mono
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], sampleRate * BytesPerSample);
        BinaryPrimitives.WriteUInt16LittleEndian(header[32..], BytesPerSample);
        BinaryPrimitives.WriteUInt16LittleEndian(header[34..], 16);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteUInt32LittleEndian(header[40..], 0);
        stream.Write(header);
        FileBytes = HeaderBytes;
    }

    public long SamplesWritten { get; private set; }
    public long FileBytes { get; private set; }

    public void WriteSamples(IReadOnlyList<float> samples)
    {
        long endOfData = FileBytes + (long)samples.Count * BytesPerSample;
        if (endOfData - 8 + IncompleteMarker.Length > uint.MaxValue)
            throw new IOException("The recording reached the standard RIFF WAV size limit.");

        Span<byte> pcm = stackalloc byte[4096];
        int nextSample = 0;
        while (nextSample < samples.Count)
        {
            int sampleCount = Math.Min(samples.Count - nextSample, pcm.Length / BytesPerSample);
            for (int index = 0; index < sampleCount; index++)
            {
                float sample = outputFilter.RemoveDcAndSetGain(samples[nextSample + index]);
                short signedPcm = (short)MathF.Round(sample * short.MaxValue);
                BinaryPrimitives.WriteInt16LittleEndian(pcm[(index * BytesPerSample)..], signedPcm);
            }
            stream.Write(pcm[..(sampleCount * BytesPerSample)]);
            nextSample += sampleCount;
            SamplesWritten += sampleCount;
            FileBytes += sampleCount * BytesPerSample;
        }
    }

    public void FinalizeHeader(bool incomplete)
    {
        long audioBytes = SamplesWritten * BytesPerSample;
        long endOfData = HeaderBytes + audioBytes;
        // A failed write may have left an uncounted partial block after the usable prefix.
        stream.SetLength(endOfData);
        WriteHeaderLengths(endOfData, audioBytes);
        if (incomplete)
        {
            // A WAVE INFO comment survives copying or renaming the file.
            stream.Position = endOfData;
            stream.Write(IncompleteMarker);
            WriteHeaderLengths(stream.Position, audioBytes);
        }
        stream.Flush();
    }

    private void WriteHeaderLengths(long fileBytes, long audioBytes)
    {
        Span<byte> size = stackalloc byte[4];
        stream.Position = 4;
        BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)(fileBytes - 8));
        stream.Write(size);
        stream.Position = 40;
        BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)audioBytes);
        stream.Write(size);
        FileBytes = fileBytes;
    }

    public void Dispose() => stream.Dispose();
}
