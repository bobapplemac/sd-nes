using System.Collections.ObjectModel;
using SDNES.Cartridges;
using SDNES.Hardware;
using SDNES.Hardware.Apu;
using SDNES.Observation;

namespace SDNES;

public sealed partial class NesMachine
{
    private readonly SignalReading[] settledSignals = new SignalReading[SignalCatalog.Descriptions.Count];
    private readonly List<TraceCapture> traces = [];
    private readonly List<ObservationReader<VideoEvent>> videoReaders = [];
    private readonly List<ObservationReader<AudioEvent>> audioReaders = [];
    private ReferenceConfiguration? referenceConfiguration;
    private ulong frameNumber;
    private ulong elapsedPpuDots;
    private ulong generatedVideoFrames;
    private AudioLevels settledAudioLevels;

    public IReadOnlyList<SignalDescription> GetSignalDescriptions() => AdmitControl(() => SignalCatalog.Descriptions);

    public MachineSnapshot GetSnapshot(params string[] signalIds)
    {
        int[] selected = SelectSignals(signalIds, allIfEmpty: true);
        return AdmitControl(() =>
        {
            Dictionary<string, SignalReading> signals = new(StringComparer.Ordinal);
            if (referenceConfiguration is not null)
            {
                foreach (int index in selected)
                    signals.Add(SignalCatalog.Descriptions[index].Id, settledSignals[index]);
            }
            return new MachineSnapshot(latestState, referenceConfiguration,
                new ReadOnlyDictionary<string, SignalReading>(signals));
        });
    }

    public PhysicalMemoryRead InspectPhysicalMemory(MemoryRegion region, int offset, int length) => AdmitControl(() =>
    {
        Motherboard board = RequireOperationalBoard();
        (int Capacity, Func<int, byte> ReadByte) storage = region switch
        {
            MemoryRegion.Wram => (Mb8416A.Capacity, board.Wram.ReadPhysicalByte),
            MemoryRegion.Ciram => (Mb8416A.Capacity, board.Ciram.ReadPhysicalByte),
            MemoryRegion.PrgRom => (insertedCartridge!.PrgRom.Length, board.Cartridge!.PrgRom.ReadPhysicalByte),
            MemoryRegion.ChrRom => (NromCartridge.ChrRomSize, board.Cartridge!.ChrRom.ReadPhysicalByte),
            MemoryRegion.PrimaryOam => (256, board.Ppu.ReadPhysicalOam),
            MemoryRegion.SecondaryOam => (32, board.Ppu.ReadPhysicalSecondaryOam),
            MemoryRegion.Palette => (32, board.Ppu.ReadPhysicalPalette),
            _ => throw new ArgumentOutOfRangeException(nameof(region))
        };

        if (offset < 0 || offset > storage.Capacity)
            throw new ArgumentOutOfRangeException(nameof(offset));
        if (length < 0 || length > storage.Capacity - offset)
            throw new ArgumentOutOfRangeException(nameof(length));

        var bytes = new byte[length];
        for (int index = 0; index < bytes.Length; index++)
            bytes[index] = storage.ReadByte(offset + index);
        return new PhysicalMemoryRead(latestState.SessionId, latestState.Edge, region, offset, Array.AsReadOnly(bytes))
        {
            RegionCapacity = storage.Capacity
        };
    });

    public TraceCapture CreateTraceCapture(string[] signalIds, int capacity, TraceTrigger? trigger = null)
    {
        int[] selected = SelectSignals(signalIds, allIfEmpty: false);
        return AdmitControl(() =>
        {
            RequireOperationalBoard();
            var trace = new TraceCapture(latestState.SessionId, latestState.Edge, referenceConfiguration!,
                selected, capacity, trigger, settledSignals);
            traces.Add(trace);
            return trace;
        });
    }

    public ObservationReader<VideoEvent> OpenVideoReader(int capacity) => AdmitControl(() =>
    {
        RequireOperationalBoard();
        var reader = new ObservationReader<VideoEvent>(capacity);
        videoReaders.Add(reader);
        return reader;
    });

    public ObservationReader<AudioEvent> OpenAudioReader(int capacity) => AdmitControl(() =>
    {
        RequireOperationalBoard();
        var reader = new ObservationReader<AudioEvent>(capacity);
        reader.Publish(ReadAudioEvent());
        audioReaders.Add(reader);
        return reader;
    });

    // A recording needs the settled stop edge even when the DAC levels were held.
    public void CloseAudioReader(ObservationReader<AudioEvent> reader) => AdmitControl(() =>
    {
        ArgumentNullException.ThrowIfNull(reader);
        if (audioReaders.Remove(reader))
            reader.CloseAtEdge(latestState.Edge);
    });

    private void BeginObservationSession(NromCartridge cartridge)
    {
        referenceConfiguration = new ReferenceConfiguration("NTSC NES-001", "NES-CPU-07",
            "RP2A03G", "RP2C02G-0", ppuStartupOffset, cartridge.Variant, cartridge.Mirroring);
        frameNumber = 0;
        elapsedPpuDots = 0;
        generatedVideoFrames = 0;
        settledAudioLevels = motherboard!.Cpu.Apu.ChannelLevels;
        SignalCatalog.SampleSettledSignals(motherboard, settledSignals);
    }

    private void CloseObservationSession()
    {
        CloseObservationReaders();
        referenceConfiguration = null;
    }

    private void CloseObservationReaders()
    {
        foreach (TraceCapture trace in traces)
            trace.Dispose();
        foreach (ObservationReader<VideoEvent> reader in videoReaders)
            reader.Dispose();
        foreach (ObservationReader<AudioEvent> reader in audioReaders)
            reader.CloseAtEdge(latestState.Edge);
        traces.Clear();
        videoReaders.Clear();
        audioReaders.Clear();
    }

    private void PublishSettledEdge(Motherboard board)
    {
        SignalCatalog.SampleSettledSignals(board, settledSignals);
        traces.RemoveAll(trace => trace.Closed);
        foreach (TraceCapture trace in traces)
            trace.ObserveEdge(latestState.Edge, settledSignals);

        videoReaders.RemoveAll(reader => reader.Closed);
        if (board.Reset.ResetN.Value && board.Ppu.DotBoundary)
        {
            elapsedPpuDots++;
            if (board.Ppu.Scanline == 0 && board.Ppu.Dot == 0)
            {
                frameNumber++;
                PublishVideo(new VideoEvent(latestState.SessionId, latestState.Edge, frameNumber, VideoEventKind.FrameStart,
                    0, 0, 0, 0, 0, 0));
            }
        }
        if (board.Ppu.PixelAtThisEdge is { } pixel)
        {
            if (pixel is { X: 255, Y: 239 })
                generatedVideoFrames++;
            PublishVideo(new VideoEvent(latestState.SessionId, latestState.Edge, frameNumber, VideoEventKind.Pixel,
                board.Ppu.Scanline, board.Ppu.Dot, pixel.X, pixel.Y, pixel.Color, pixel.Emphasis));
        }

        audioReaders.RemoveAll(reader => reader.Closed);
        AudioLevels channelLevels = board.Cpu.Apu.ChannelLevels;
        if (settledAudioLevels != channelLevels)
        {
            settledAudioLevels = channelLevels;
            AudioEvent audio = ReadAudioEvent();
            foreach (ObservationReader<AudioEvent> reader in audioReaders)
                reader.Publish(audio);
        }
    }

    private AudioEvent ReadAudioEvent() => new(latestState.SessionId, latestState.Edge,
        settledAudioLevels.Pulse1, settledAudioLevels.Pulse2, settledAudioLevels.Triangle,
        settledAudioLevels.Noise, settledAudioLevels.Dmc);

    private void PublishVideo(VideoEvent video)
    {
        foreach (ObservationReader<VideoEvent> reader in videoReaders)
            reader.Publish(video);
    }

    private Motherboard RequireOperationalBoard()
    {
        if (latestState.PowerState is not (MachinePowerState.Paused or MachinePowerState.Running))
            throw new InvalidOperationException("This observation requires a powered, operational machine.");
        return motherboard!;
    }

    private static int[] SelectSignals(string[] signalIds, bool allIfEmpty)
    {
        ArgumentNullException.ThrowIfNull(signalIds);
        if (signalIds.Length == 0)
        {
            if (!allIfEmpty)
                throw new ArgumentException("Select at least one signal.", nameof(signalIds));
            return Enumerable.Range(0, SignalCatalog.Descriptions.Count).ToArray();
        }

        return signalIds.Select(SignalCatalog.IndexOf).Distinct().ToArray();
    }
}
