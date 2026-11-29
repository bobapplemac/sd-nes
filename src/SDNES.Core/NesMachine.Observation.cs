using System.Collections.ObjectModel;
using SDNES.Cartridges;
using SDNES.Hardware;
using SDNES.Hardware.Apu;
using SDNES.Hardware.Cpu;
using SDNES.Observation;

namespace SDNES;

public sealed partial class NesMachine
{
    private readonly SignalReading[] faultSignalCheckpoint = new SignalReading[SignalCatalog.Descriptions.Count];
    private readonly SignalReading[] acquiredSignals = new SignalReading[SignalCatalog.Descriptions.Count];
    private readonly ulong?[] signalAcquiredAtEdge = new ulong?[SignalCatalog.Descriptions.Count];
    private ulong? checkpointEdge;
    private ulong? checkpointApuCpuCycle;
    private bool spriteCheckpointNeedsRefresh;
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
                SettledSignalReadings readings = CurrentSignalReadings(motherboard!);
                foreach (int index in selected)
                    signals.Add(SignalCatalog.Descriptions[index].Id, readings.Read(index));
            }
            return new MachineSnapshot(MaterializeMachineState(), referenceConfiguration,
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
        return new PhysicalMemoryRead(sessionId, settledClock.Edge, region, offset, Array.AsReadOnly(bytes))
        {
            RegionCapacity = storage.Capacity
        };
    });

    public TraceCapture CreateTraceCapture(string[] signalIds, int capacity, TraceTrigger? trigger = null) =>
        AttachTrace(signalIds, capacity, trigger, previous: null);

    public TraceCapture ReplaceTraceCapture(TraceCapture previous, string[] signalIds, int capacity, TraceTrigger? trigger = null)
    {
        ArgumentNullException.ThrowIfNull(previous);
        return AttachTrace(signalIds, capacity, trigger, previous);
    }

    private TraceCapture AttachTrace(string[] signalIds, int capacity, TraceTrigger? trigger, TraceCapture? previous)
    {
        int[] selected = SelectSignals(signalIds, allIfEmpty: false);
        return AdmitControl(() =>
        {
            Motherboard board = RequireOperationalBoard();
            if (previous is not null && !previous.BelongsTo(this))
                throw new ArgumentException("The previous trace belongs to another machine.", nameof(previous));
            var trace = new TraceCapture(this, sessionId, settledClock.Edge, referenceConfiguration!,
                selected, capacity, trigger, CurrentSignalReadings(board));
            if (previous is not null && traces.Remove(previous))
                previous.CloseAtEdge(settledClock.Edge);
            traces.Add(trace);
            return trace;
        });
    }

    internal void DetachTrace(TraceCapture trace) => InAdmissionOrder(() =>
    {
        // Disposal and session closure may have already removed this capture.
        if (traces.Remove(trace))
            trace.CloseAtEdge(settledClock.Edge);
        return true;
    });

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
            reader.CloseAtEdge(settledClock.Edge);
    });

    private void BeginObservationSession(NromCartridge cartridge)
    {
        referenceConfiguration = new ReferenceConfiguration("NTSC NES-001", "NES-CPU-07",
            "RP2A03G", "RP2C02G-0", ppuStartupOffset, cartridge.Variant, cartridge.Mirroring);
        frameNumber = 0;
        elapsedPpuDots = 0;
        generatedVideoFrames = 0;
        settledAudioLevels = motherboard!.Cpu.Apu.ChannelLevels;
        checkpointEdge = null;
        checkpointApuCpuCycle = null;
        spriteCheckpointNeedsRefresh = true;
        Array.Clear(signalAcquiredAtEdge);
        CheckpointSignalsBeforeFaultRisk(motherboard);
    }

    private void CloseObservationSession()
    {
        CloseObservationReaders();
        referenceConfiguration = null;
    }

    private void CloseObservationReaders()
    {
        foreach (TraceCapture trace in traces)
            trace.CloseAtEdge(settledClock.Edge);
        foreach (ObservationReader<VideoEvent> reader in videoReaders)
            reader.Dispose();
        foreach (ObservationReader<AudioEvent> reader in audioReaders)
            reader.CloseAtEdge(settledClock.Edge);
        traces.Clear();
        videoReaders.Clear();
        audioReaders.Clear();
    }

    private void PublishSettledEdge(Motherboard board)
    {
        CheckpointSignalsBeforeFaultRisk(board);
        if (traces.Count != 0)
        {
            SettledSignalReadings readings = CurrentSignalReadings(board);
            foreach (TraceCapture trace in traces)
                trace.ObserveEdge(settledClock.Edge, readings);
        }

        videoReaders.RemoveAll(reader => reader.Closed);
        if (board.Reset.ResetN.Value && board.Ppu.DotBoundary)
        {
            elapsedPpuDots++;
            if (board.Ppu.Scanline == 0 && board.Ppu.Dot == 0)
            {
                frameNumber++;
                PublishVideo(new VideoEvent(sessionId, settledClock.Edge, frameNumber, VideoEventKind.FrameStart,
                    0, 0, 0, 0, 0, 0));
            }
        }
        if (board.Ppu.PixelAtThisEdge is { } pixel)
        {
            if (pixel is { X: 255, Y: 239 })
                generatedVideoFrames++;
            PublishVideo(new VideoEvent(sessionId, settledClock.Edge, frameNumber, VideoEventKind.Pixel,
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

    private SettledSignalReadings CurrentSignalReadings(Motherboard board) =>
        new(board, settledClock.Edge, CurrentSignalCheckpoint(), acquiredSignals, signalAcquiredAtEdge);

    private ReadOnlySpan<SignalReading> CurrentSignalCheckpoint()
    {
        if (checkpointEdge == settledClock.Edge)
            return faultSignalCheckpoint;
        if (powerState == MachinePowerState.Faulted)
            throw new InvalidOperationException("The failed transition had no preceding signal checkpoint.");
        return default;
    }

    private void CheckpointSignalsBeforeFaultRisk(Motherboard board)
    {
        // Sprite fetches and shifts run on dots. CPU boundaries can assert PPU reset and clear activation.
        if (board.Ppu.DotBoundary || board.Cpu.CpuCycleBoundary)
            spriteCheckpointNeedsRefresh = true;

        // CPU-cycle closure covers CPU reads, CPU-port/WRAM writes, and reset pin changes.
        bool nextCpuBoundary = board.Cpu.CpuCyclePhase == Rp2A03G.MasterTransitionsPerCpuCycle - 1;
        // Reset releases on the CPU divider, which is also aligned to the eight-edge PPU divider.
        // A dot can sample PPUDATA or change the PPU address and SRAM control strobes.
        bool nextPpuDot = board.Reset.ResetN.Value && (settledClock.Edge + 1) % 8 == (ulong)ppuStartupOffset;
        // U2 keeps sampling while ALE is held without a concurrent read, even between dots.
        bool addressLatchStillSampling = board.PpuAle.Value && board.PpuReadN.Value;
        if (!nextCpuBoundary && !nextPpuDot && !addressLatchStillSampling)
            return;

        // RP2A03G register access, channel clocks, DMC completion and reset change APU state only at CPU closure.
        ulong cpuCycle = settledClock.Edge / Rp2A03G.MasterTransitionsPerCpuCycle;
        SignalCatalog.SampleSettledSignals(board, faultSignalCheckpoint,
            sampleApuSignals: checkpointApuCpuCycle != cpuCycle, sampleSpriteSignals: spriteCheckpointNeedsRefresh);
        checkpointApuCpuCycle = cpuCycle;
        spriteCheckpointNeedsRefresh = false;
        checkpointEdge = settledClock.Edge;
    }

    private AudioEvent ReadAudioEvent() => new(sessionId, settledClock.Edge,
        settledAudioLevels.Pulse1, settledAudioLevels.Pulse2, settledAudioLevels.Triangle,
        settledAudioLevels.Noise, settledAudioLevels.Dmc);

    private void PublishVideo(VideoEvent video)
    {
        foreach (ObservationReader<VideoEvent> reader in videoReaders)
            reader.Publish(video);
    }

    private Motherboard RequireOperationalBoard()
    {
        if (powerState is not (MachinePowerState.Paused or MachinePowerState.Running))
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
