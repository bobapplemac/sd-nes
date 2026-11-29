using SDNES.Hardware;

namespace SDNES.Observation;

internal static class SignalCatalog
{
    private readonly record struct SignalSource(SignalDescription Description, Func<Motherboard, SignalReading> Read);

    private static readonly SignalSource[] SpriteSources = SpriteOutputSignals().ToArray();

    private static readonly SignalSource[] BoardCpuAndPpuSources =
    [
        Wire("Board.MasterClock", board => board.Oscillator.Clock),
        Wire("Board.ResetN", board => board.Reset.ResetN, activeLow: true),
        Address("Board.CpuAddress", 16, board => board.CpuAddress),
        Bus("Board.CpuData", board => board.CpuData),
        Wire("Board.CpuBusValid", board => board.CpuBusValid),
        Wire("Board.WramChipEnableN", board => board.WramChipEnableN, activeLow: true),
        Wire("Board.PpuCpuChipSelectN", board => board.PpuCpuChipSelectN, activeLow: true),
        Wire("Board.CartridgeRomSelectN", board => board.CartridgeRomSelectN, activeLow: true),
        Wire("Nrom.ChrChipEnableN", board => board.Cartridge?.ChrChipEnableN, activeLow: true),
        Wire("Board.CiramChipEnableN", board => board.CiramChipEnableN, activeLow: true),
        Wire("Board.CiramA10", board => board.CiramA10),
        Address("Board.CiramAddress", 11, board => board.CiramAddress),
        Address("Board.LatchedPpuLowAddress", 8, board => board.LatchedPpuLowAddress),
        new(new SignalDescription("Rp2A03G.M2", 1, SignalKind.Wire, false, SignalDirection.Output),
            board => new SignalReading(board.M2.Value ? 1U : 0U,
                board.M2Driven.Value ? 1U : 0U, board.M2Driven.Value ? 1U : 0U, 0)),
        Wire("Rp2A03G.Read", board => board.CpuRead, direction: SignalDirection.Output),
        Wire("Rp2A03G.NmiN", board => board.NmiN, activeLow: true, direction: SignalDirection.Input),
        Wire("Rp2A03G.CartridgeIrqN", board => board.CartridgeIrqN, activeLow: true, direction: SignalDirection.Input),
        Wire("Rp2A03G.ControllerRead1N", board => board.ControllerRead1N, activeLow: true, direction: SignalDirection.Output),
        Wire("Rp2A03G.ControllerRead2N", board => board.ControllerRead2N, activeLow: true, direction: SignalDirection.Output),
        Wire("Rp2A03G.Out0", board => board.Out0, direction: SignalDirection.Output),
        Wire("Rp2A03G.Out1", board => board.Out1, direction: SignalDirection.Output),
        Wire("Rp2A03G.Out2", board => board.Out2, direction: SignalDirection.Output),
        Wire("Board.ControllerSerial1N", board => board.ControllerSerial1N, activeLow: true, direction: SignalDirection.Input),
        Wire("Board.ControllerSerial2N", board => board.ControllerSerial2N, activeLow: true, direction: SignalDirection.Input),
        ControllerShiftRegister("Controller1.ShiftRegister", board => board.Controller1),
        ControllerShiftRegister("Controller2.ShiftRegister", board => board.Controller2),
        Counter("Rp2A03G.CpuCyclePhase", 5, board => (uint)board.Cpu.CpuCyclePhase),
        Counter("Rp2A03G.DmaGetCycle", 1, board => board.Cpu.DmaGetCycle ? 1U : 0U),
        Counter("Rp2A03G.CoreReadHeld", 1, board => board.Cpu.CoreReadHeld ? 1U : 0U),
        Counter("Rp2A03G.OamDmaReading", 1, board => board.Cpu.OamDmaReading ? 1U : 0U),
        Counter("Rp2A03G.OamDmaWriting", 1, board => board.Cpu.OamDmaWriting ? 1U : 0U),
        Counter("Rp2A03G.DmcDmaReading", 1, board => board.Cpu.DmcDmaReading ? 1U : 0U),
        Counter("Rp2A03G.OamDmaSourcePage", 8, board => board.Cpu.OamDmaSourcePage),
        Counter("Rp2A03G.OamDmaHaltPending", 1, board => board.Cpu.OamDmaHaltPending ? 1U : 0U),
        new(new SignalDescription("Rp2A03G.OamDmaSourceOffset", 8, SignalKind.RegisterOrCounter, false),
            board => board.Cpu.OamDmaSourceOffset is byte offset ? new SignalReading(offset, 0, 0xFF, 0) : default),
        new(new SignalDescription("Rp2A03G.OamDmaBufferedByte", 8, SignalKind.RegisterOrCounter, false),
            board => board.Cpu.OamDmaBufferedByte is byte data ? new SignalReading(data, 0, 0xFF, 0) : default),
        Counter("Rp2A03G.DmcHaltDelayedByWrite", 1, board => board.Cpu.DmcHaltDelayedByWrite ? 1U : 0U),
        Counter("Rp2A03G.DmcDummyReadPending", 1, board => board.Cpu.DmcDummyReadPending ? 1U : 0U),
        Counter("Rp2A03G.DmcSampleGetPending", 1, board => board.Cpu.DmcSampleGetPending ? 1U : 0U),
        Counter("Rp2A03G.CoreBusAddress", 16, board => board.Cpu.Core.BusAddress),
        Counter("Rp2A03G.CoreOpcodeFetchPending", 1, board => board.Cpu.Core.OpcodeFetchPending ? 1U : 0U),
        new(new SignalDescription("Rp2A03G.CoreComputedEffectiveAddress", 16, SignalKind.RegisterOrCounter, false),
            board => board.Cpu.Core.ComputedEffectiveAddress is ushort address
                ? new SignalReading(address, 0, 0xFFFF, 0) : default),
        new(new SignalDescription("Rp2A03G.CorePreparedWriteData", 8, SignalKind.RegisterOrCounter, false),
            board => !board.Cpu.Core.BusRead ? new SignalReading(board.Cpu.Core.BusWriteData, 0, 0xFF, 0) : default),
        new(new SignalDescription("Rp2A03G.CoreReadModifyWriteOriginalOperand", 8, SignalKind.RegisterOrCounter, false),
            board => board.Cpu.Core.ReadModifyWriteOriginalOperand is byte operand
                ? new SignalReading(operand, 0, 0xFF, 0) : default),
        Counter("Rp2A03G.InternalReadAddress", 16, board => board.Cpu.InternalReadAddress),
        Counter("Rp2A03G.InternalRetainedData", 8, board => board.Cpu.InternalRetainedData),
        Counter("Rp2A03G.A", 8, board => board.Cpu.Core.A),
        Counter("Rp2A03G.X", 8, board => board.Cpu.Core.X),
        Counter("Rp2A03G.Y", 8, board => board.Cpu.Core.Y),
        Counter("Rp2A03G.PC", 16, board => board.Cpu.Core.ProgramCounter),
        Counter("Rp2A03G.SP", 8, board => board.Cpu.Core.StackPointer),
        Counter("Rp2A03G.P", 8, board => board.Cpu.Core.ProcessorStatus),
        Counter("Rp2A03G.InstructionRegister", 8, board => board.Cpu.Core.InstructionRegister),
        Counter("Rp2A03G.NmiEdgePending", 1, board => board.Cpu.Core.NmiEdgePending ? 1U : 0U),
        Counter("Rp2A03G.IrqLevelSampled", 1, board => board.Cpu.Core.IrqLevelSampled ? 1U : 0U),
        Counter("Rp2A03G.NmiAccepted", 1, board => board.Cpu.Core.NmiAccepted ? 1U : 0U),
        Counter("Rp2A03G.IrqAccepted", 1, board => board.Cpu.Core.IrqAccepted ? 1U : 0U),
        new(new SignalDescription("Rp2A03G.SelectedInterruptVector", 16, SignalKind.RegisterOrCounter, false),
            board => board.Cpu.Core.SelectedInterruptVector is ushort vector
                ? new SignalReading(vector, 0, 0xFFFF, 0) : default),
        Bus("Rp2C02G.AddressData", board => board.PpuAddressData),
        Address("Rp2C02G.A8ToA13", 6, board => board.PpuUpperAddress, firstBit: 8, direction: SignalDirection.Output),
        Address("Rp2C02G.MemoryAddress", 14, board => board.PpuMemoryAddress),
        Wire("Rp2C02G.ALE", board => board.PpuAle, direction: SignalDirection.Output),
        Wire("Rp2C02G.ReadN", board => board.PpuReadN, activeLow: true, direction: SignalDirection.Output),
        Wire("Rp2C02G.WriteN", board => board.PpuWriteN, activeLow: true, direction: SignalDirection.Output),
        Counter("Rp2C02G.PPUCTRL", 8, board => board.Ppu.Control),
        Counter("Rp2C02G.PPUMASK", 8, board => board.Ppu.Mask),
        Counter("Rp2C02G.OAMADDR", 8, board => board.Ppu.OamAddress),
        Counter("Rp2C02G.OamDataLatch", 8, board => board.Ppu.OamDataLatch),
        Counter("Rp2C02G.SecondaryOamEvaluationWriteIndex", 6, board => (uint)board.Ppu.SecondaryOamEvaluationWriteIndex),
        Counter("Rp2C02G.SpriteEvaluationStartAddress", 8, board => board.Ppu.SpriteEvaluationStartAddress),
        Counter("Rp2C02G.SpriteCopyBytesRemaining", 2, board => (uint)board.Ppu.SpriteCopyBytesRemaining),
        Counter("Rp2C02G.PrimaryOamScanWrapped", 1, board => board.Ppu.PrimaryOamScanWrapped ? 1U : 0U),
        Counter("Rp2C02G.SpriteOverflowCopyBytesRemaining", 2, board => (uint)board.Ppu.SpriteOverflowCopyBytesRemaining),
        Counter("Rp2C02G.SpriteOverflowCandidateFound", 1, board => board.Ppu.SpriteOverflowCandidateFound ? 1U : 0U),
        Counter("Rp2C02G.SpriteFetchSlot", 3, board => (uint)board.Ppu.SpriteFetchSlot),
        Counter("Rp2C02G.SpriteFetchY", 8, board => board.Ppu.SpriteFetchY),
        Counter("Rp2C02G.SpriteFetchTile", 8, board => board.Ppu.SpriteFetchTile),
        .. SpriteSources,
        Counter("Rp2C02G.v", 15, board => board.Ppu.CurrentVramAddress),
        Counter("Rp2C02G.t", 15, board => board.Ppu.TemporaryVramAddress),
        Counter("Rp2C02G.FineX", 3, board => board.Ppu.FineX),
        Counter("Rp2C02G.SecondScrollWrite", 1, board => board.Ppu.SecondScrollWrite ? 1U : 0U),
        Counter("Rp2C02G.VramReadBuffer", 8, board => board.Ppu.VramReadBuffer),
        Counter("Rp2C02G.CpuIoLatchValue", 8, board => board.Ppu.CpuIoLatchValue),
        Counter("Rp2C02G.BackgroundPatternLow", 16, board => board.Ppu.BackgroundPatternLow),
        Counter("Rp2C02G.BackgroundPatternHigh", 16, board => board.Ppu.BackgroundPatternHigh),
        Counter("Rp2C02G.BackgroundAttributeLow", 16, board => board.Ppu.BackgroundAttributeLow),
        Counter("Rp2C02G.BackgroundAttributeHigh", 16, board => board.Ppu.BackgroundAttributeHigh),
        Counter("Rp2C02G.FetchedTileIndex", 8, board => board.Ppu.FetchedTileIndex),
        Counter("Rp2C02G.FetchedAttributePalette", 2, board => board.Ppu.FetchedAttributePalette),
        Counter("Rp2C02G.FetchedAttributeQuadrantShift", 3, board => (uint)board.Ppu.FetchedAttributeQuadrantShift),
        Counter("Rp2C02G.FetchedPatternLow", 8, board => board.Ppu.FetchedPatternLow),
        Counter("Rp2C02G.FetchedPatternHigh", 8, board => board.Ppu.FetchedPatternHigh),
        Counter("Rp2C02G.Vblank", 1, board => board.Ppu.Vblank ? 1U : 0U),
        Counter("Rp2C02G.SpriteZeroHit", 1, board => board.Ppu.SpriteZeroHit ? 1U : 0U),
        Counter("Rp2C02G.SpriteOverflow", 1, board => board.Ppu.SpriteOverflow ? 1U : 0U),
        Counter("Rp2C02G.Scanline", 9, board => (uint)board.Ppu.Scanline),
        Counter("Rp2C02G.Dot", 9, board => (uint)board.Ppu.Dot),
        Counter("Rp2C02G.DotPhase", 3, board => (uint)board.Ppu.DotPhase),
        Counter("Rp2C02G.OddFrame", 1, board => board.Ppu.OddFrame ? 1U : 0U),
        Counter("Rp2C02G.RenderingEnabled", 1, board => board.Ppu.RenderingEnabled ? 1U : 0U),
        Counter("Rp2C02G.RegisterWarmupComplete", 1, board => board.Ppu.RegisterWarmupComplete ? 1U : 0U)
    ];

    private static readonly SignalSource[] ApuSources =
    [
        Counter("Apu.FrameSequenceAge", 16, board => (uint)board.Cpu.Apu.FrameSequenceAge),
        Counter("Apu.FrameFiveStepMode", 1, board => board.Cpu.Apu.FiveStepMode ? 1U : 0U),
        Counter("Apu.FrameProgrammedFiveStepMode", 1, board => board.Cpu.Apu.ProgrammedFiveStepMode ? 1U : 0U),
        Counter("Apu.FrameRestartCyclesRemaining", 3, board => (uint)board.Cpu.Apu.FrameRestartCyclesRemaining),
        Counter("Apu.FrameIrqInhibited", 1, board => board.Cpu.Apu.FrameIrqInhibited ? 1U : 0U),
        Counter("Apu.FrameIrqStatus", 1, board => board.Cpu.Apu.Status.FrameInterruptStatus ? 1U : 0U),
        Counter("Apu.FrameIrqRequested", 1, board => board.Cpu.Apu.Status.FrameInterruptRequested ? 1U : 0U),
        Counter("Apu.DmcIrqRequested", 1, board => board.Cpu.Apu.Dmc.InterruptRequested ? 1U : 0U),
        Counter("Apu.DmcReloadPeriodCpuCycles", 9, board => board.Cpu.Apu.Dmc.ReloadPeriodCpuCycles),
        Counter("Apu.DmcTimerCyclesRemaining", 9, board => (uint)board.Cpu.Apu.Dmc.TimerCyclesRemaining),
        Counter("Apu.DmcBitsRemaining", 4, board => (uint)board.Cpu.Apu.Dmc.BitsRemaining),
        Counter("Apu.Dmc.RateIndex", 4, board => board.Cpu.Apu.Dmc.RateIndex),
        Counter("Apu.Dmc.LoopSample", 1, board => board.Cpu.Apu.Dmc.LoopSample ? 1U : 0U),
        Counter("Apu.Dmc.InterruptEnabled", 1, board => board.Cpu.Apu.Dmc.InterruptEnabled ? 1U : 0U),
        Counter("Apu.Dmc.SampleStartAddress", 16, board => board.Cpu.Apu.Dmc.SampleStartAddress),
        Counter("Apu.Dmc.SampleLength", 12, board => board.Cpu.Apu.Dmc.SampleLength),
        Counter("Apu.Dmc.ReaderAddress", 16, board => board.Cpu.Apu.Dmc.ReaderAddress),
        Counter("Apu.Dmc.BytesRemaining", 12, board => board.Cpu.Apu.Dmc.BytesRemaining),
        new(new SignalDescription("Apu.Dmc.SampleBuffer", 8, SignalKind.RegisterOrCounter, false),
            board => board.Cpu.Apu.Dmc.SampleBuffer is byte data ? new SignalReading(data, 0, 0xFF, 0) : default),
        Counter("Apu.Dmc.OutputShiftRegister", 8, board => board.Cpu.Apu.Dmc.OutputShiftRegister),
        Counter("Apu.Dmc.OutputSilent", 1, board => board.Cpu.Apu.Dmc.OutputSilent ? 1U : 0U),
        Counter("Apu.Pulse1Level", 4, board => board.Cpu.Apu.Pulse1.DigitalLevel),
        Counter("Apu.Pulse1.TimerPeriod", 11, board => board.Cpu.Apu.Pulse1.TimerPeriod),
        Counter("Apu.Pulse1.TimerDivider", 11, board => board.Cpu.Apu.Pulse1.TimerDivider),
        Counter("Apu.Pulse1.DutySelection", 2, board => board.Cpu.Apu.Pulse1.DutySelection),
        Counter("Apu.Pulse1.DutyIndex", 3, board => board.Cpu.Apu.Pulse1.DutyIndex),
        Counter("Apu.Pulse1.LengthCounter", 8, board => board.Cpu.Apu.Pulse1.Length.Value),
        Counter("Apu.Pulse1.LengthEnabled", 1, board => board.Cpu.Apu.Pulse1.Length.Enabled ? 1U : 0U),
        Counter("Apu.Pulse1.LengthHalted", 1, board => board.Cpu.Apu.Pulse1.Length.Halted ? 1U : 0U),
        Counter("Apu.Pulse1.DutyHigh", 1, board => board.Cpu.Apu.Pulse1.DutyHigh ? 1U : 0U),
        Counter("Apu.Pulse1.SweepEnabled", 1, board => board.Cpu.Apu.Pulse1.SweepEnabled ? 1U : 0U),
        Counter("Apu.Pulse1.SweepDividerReload", 3, board => board.Cpu.Apu.Pulse1.SweepDividerReload),
        Counter("Apu.Pulse1.SweepNegate", 1, board => board.Cpu.Apu.Pulse1.SweepNegate ? 1U : 0U),
        Counter("Apu.Pulse1.SweepShift", 3, board => board.Cpu.Apu.Pulse1.SweepShift),
        Counter("Apu.Pulse1.SweepTarget", 12, board => (uint)board.Cpu.Apu.Pulse1.SweepTarget),
        Counter("Apu.Pulse1.SweepMutes", 1, board => board.Cpu.Apu.Pulse1.SweepMutes ? 1U : 0U),
        Counter("Apu.Pulse1.SweepDivider", 3, board => board.Cpu.Apu.Pulse1.SweepDivider),
        Counter("Apu.Pulse1.SweepReloadPending", 1, board => board.Cpu.Apu.Pulse1.SweepReloadPending ? 1U : 0U),
        Counter("Apu.Pulse1.EnvelopeLevel", 4, board => board.Cpu.Apu.Pulse1.Envelope.Level),
        Counter("Apu.Pulse1.EnvelopePeriodOrConstantVolume", 4, board => board.Cpu.Apu.Pulse1.Envelope.PeriodOrConstantVolume),
        Counter("Apu.Pulse1.EnvelopeConstantVolumeSelected", 1, board => board.Cpu.Apu.Pulse1.Envelope.ConstantVolumeSelected ? 1U : 0U),
        Counter("Apu.Pulse1.EnvelopeDivider", 4, board => board.Cpu.Apu.Pulse1.Envelope.Divider),
        Counter("Apu.Pulse1.EnvelopeDecayLevel", 4, board => board.Cpu.Apu.Pulse1.Envelope.DecayLevel),
        Counter("Apu.Pulse1.EnvelopeRestartPending", 1, board => board.Cpu.Apu.Pulse1.Envelope.RestartPending ? 1U : 0U),
        Counter("Apu.Pulse2Level", 4, board => board.Cpu.Apu.Pulse2.DigitalLevel),
        Counter("Apu.Pulse2.TimerPeriod", 11, board => board.Cpu.Apu.Pulse2.TimerPeriod),
        Counter("Apu.Pulse2.TimerDivider", 11, board => board.Cpu.Apu.Pulse2.TimerDivider),
        Counter("Apu.Pulse2.DutySelection", 2, board => board.Cpu.Apu.Pulse2.DutySelection),
        Counter("Apu.Pulse2.DutyIndex", 3, board => board.Cpu.Apu.Pulse2.DutyIndex),
        Counter("Apu.Pulse2.LengthCounter", 8, board => board.Cpu.Apu.Pulse2.Length.Value),
        Counter("Apu.Pulse2.LengthEnabled", 1, board => board.Cpu.Apu.Pulse2.Length.Enabled ? 1U : 0U),
        Counter("Apu.Pulse2.LengthHalted", 1, board => board.Cpu.Apu.Pulse2.Length.Halted ? 1U : 0U),
        Counter("Apu.Pulse2.DutyHigh", 1, board => board.Cpu.Apu.Pulse2.DutyHigh ? 1U : 0U),
        Counter("Apu.Pulse2.SweepEnabled", 1, board => board.Cpu.Apu.Pulse2.SweepEnabled ? 1U : 0U),
        Counter("Apu.Pulse2.SweepDividerReload", 3, board => board.Cpu.Apu.Pulse2.SweepDividerReload),
        Counter("Apu.Pulse2.SweepNegate", 1, board => board.Cpu.Apu.Pulse2.SweepNegate ? 1U : 0U),
        Counter("Apu.Pulse2.SweepShift", 3, board => board.Cpu.Apu.Pulse2.SweepShift),
        Counter("Apu.Pulse2.SweepTarget", 12, board => (uint)board.Cpu.Apu.Pulse2.SweepTarget),
        Counter("Apu.Pulse2.SweepMutes", 1, board => board.Cpu.Apu.Pulse2.SweepMutes ? 1U : 0U),
        Counter("Apu.Pulse2.SweepDivider", 3, board => board.Cpu.Apu.Pulse2.SweepDivider),
        Counter("Apu.Pulse2.SweepReloadPending", 1, board => board.Cpu.Apu.Pulse2.SweepReloadPending ? 1U : 0U),
        Counter("Apu.Pulse2.EnvelopeLevel", 4, board => board.Cpu.Apu.Pulse2.Envelope.Level),
        Counter("Apu.Pulse2.EnvelopePeriodOrConstantVolume", 4, board => board.Cpu.Apu.Pulse2.Envelope.PeriodOrConstantVolume),
        Counter("Apu.Pulse2.EnvelopeConstantVolumeSelected", 1, board => board.Cpu.Apu.Pulse2.Envelope.ConstantVolumeSelected ? 1U : 0U),
        Counter("Apu.Pulse2.EnvelopeDivider", 4, board => board.Cpu.Apu.Pulse2.Envelope.Divider),
        Counter("Apu.Pulse2.EnvelopeDecayLevel", 4, board => board.Cpu.Apu.Pulse2.Envelope.DecayLevel),
        Counter("Apu.Pulse2.EnvelopeRestartPending", 1, board => board.Cpu.Apu.Pulse2.Envelope.RestartPending ? 1U : 0U),
        Counter("Apu.TriangleLevel", 4, board => board.Cpu.Apu.Triangle.DigitalLevel),
        Counter("Apu.Triangle.TimerPeriod", 11, board => board.Cpu.Apu.Triangle.TimerPeriod),
        Counter("Apu.Triangle.TimerDivider", 11, board => board.Cpu.Apu.Triangle.TimerDivider),
        Counter("Apu.Triangle.LinearReloadValue", 7, board => board.Cpu.Apu.Triangle.LinearReloadValue),
        Counter("Apu.Triangle.LinearReloadPending", 1, board => board.Cpu.Apu.Triangle.LinearReloadPending ? 1U : 0U),
        Counter("Apu.Triangle.LinearCounter", 7, board => board.Cpu.Apu.Triangle.LinearCounter),
        Counter("Apu.Triangle.LengthCounter", 8, board => board.Cpu.Apu.Triangle.Length.Value),
        Counter("Apu.Triangle.LengthEnabled", 1, board => board.Cpu.Apu.Triangle.Length.Enabled ? 1U : 0U),
        Counter("Apu.Triangle.LengthHalted", 1, board => board.Cpu.Apu.Triangle.Length.Halted ? 1U : 0U),
        Counter("Apu.Triangle.SequenceIndex", 5, board => board.Cpu.Apu.Triangle.SequenceIndex),
        Counter("Apu.NoiseLevel", 4, board => board.Cpu.Apu.Noise.DigitalLevel),
        Counter("Apu.Noise.PeriodIndex", 4, board => board.Cpu.Apu.Noise.PeriodIndex),
        Counter("Apu.Noise.TimerDivider", 11, board => (uint)board.Cpu.Apu.Noise.TimerDivider),
        Counter("Apu.Noise.ShortMode", 1, board => board.Cpu.Apu.Noise.ShortMode ? 1U : 0U),
        Counter("Apu.Noise.ShiftRegister", 15, board => board.Cpu.Apu.Noise.ShiftRegister),
        Counter("Apu.Noise.EnvelopeLevel", 4, board => board.Cpu.Apu.Noise.Envelope.Level),
        Counter("Apu.Noise.EnvelopePeriodOrConstantVolume", 4, board => board.Cpu.Apu.Noise.Envelope.PeriodOrConstantVolume),
        Counter("Apu.Noise.EnvelopeConstantVolumeSelected", 1, board => board.Cpu.Apu.Noise.Envelope.ConstantVolumeSelected ? 1U : 0U),
        Counter("Apu.Noise.EnvelopeDivider", 4, board => board.Cpu.Apu.Noise.Envelope.Divider),
        Counter("Apu.Noise.EnvelopeDecayLevel", 4, board => board.Cpu.Apu.Noise.Envelope.DecayLevel),
        Counter("Apu.Noise.EnvelopeRestartPending", 1, board => board.Cpu.Apu.Noise.Envelope.RestartPending ? 1U : 0U),
        Counter("Apu.Noise.LengthCounter", 8, board => board.Cpu.Apu.Noise.Length.Value),
        Counter("Apu.Noise.LengthEnabled", 1, board => board.Cpu.Apu.Noise.Length.Enabled ? 1U : 0U),
        Counter("Apu.Noise.LengthHalted", 1, board => board.Cpu.Apu.Noise.Length.Halted ? 1U : 0U),
        Counter("Apu.DmcLevel", 7, board => board.Cpu.Apu.Dmc.DigitalLevel)
    ];

    private static readonly SignalSource[] Sources = [.. BoardCpuAndPpuSources, .. ApuSources];
    private static readonly int FirstSpriteSource = Array.IndexOf(BoardCpuAndPpuSources, SpriteSources[0]);

    private static readonly Dictionary<string, int> Indices = Sources
        .Select((source, index) => (source.Description.Id, index))
        .ToDictionary(entry => entry.Id, entry => entry.index, StringComparer.Ordinal);

    public static IReadOnlyList<SignalDescription> Descriptions { get; } =
        Array.AsReadOnly(Sources.Select(source => source.Description).ToArray());

    public static int IndexOf(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!Indices.TryGetValue(id, out int index))
            throw new ArgumentException($"Unknown signal '{id}'.", nameof(id));
        return index;
    }

    public static void SampleSettledSignals(Motherboard board, Span<SignalReading> target,
        bool sampleApuSignals = true, bool sampleSpriteSignals = true)
    {
        int signalCount = sampleApuSignals ? Sources.Length : BoardCpuAndPpuSources.Length;
        if (sampleSpriteSignals)
        {
            SampleRange(board, target, 0, signalCount);
            return;
        }

        SampleRange(board, target, 0, FirstSpriteSource);
        SampleRange(board, target, FirstSpriteSource + SpriteSources.Length, signalCount);
    }

    private static void SampleRange(Motherboard board, Span<SignalReading> target, int firstSignalIndex, int endSignalIndexExclusive)
    {
        int count = endSignalIndexExclusive - firstSignalIndex;
        ReadOnlySpan<SignalSource> sources = Sources.AsSpan(firstSignalIndex, count);
        Span<SignalReading> readings = target.Slice(firstSignalIndex, count);
        for (int index = 0; index < count; index++)
            readings[index] = sources[index].Read(board);
    }

    public static SignalReading ReadSettledSignal(Motherboard board, int index) => Sources[index].Read(board);

    private static SignalSource Wire(string id, Func<Motherboard, Signal?> source,
        bool activeLow = false, SignalDirection? direction = null) =>
        new(new SignalDescription(id, 1, SignalKind.Wire, activeLow, direction),
            board => source(board) is Signal wire ? new SignalReading(wire.Value ? 1U : 0U, 1, 1, 0) : default);

    private static SignalSource Address(string id, int width, Func<Motherboard, AddressBus16> source,
        int firstBit = 0, SignalDirection? direction = null)
    {
        uint widthMask = (1U << width) - 1;
        return new(new SignalDescription(id, width, SignalKind.AddressBus, false, direction),
            board => new SignalReading(((uint)source(board).Value >> firstBit) & widthMask, widthMask, widthMask, 0));
    }

    private static SignalSource Bus(string id, Func<Motherboard, DataBus8> readBus) =>
        new(new SignalDescription(id, 8, SignalKind.BidirectionalDataBus, false, SignalDirection.Bidirectional), board =>
        {
            DataBus8 bus = readBus(board);
            return new SignalReading(bus.Value, bus.DrivenMask, bus.KnownMask, bus.ConflictMask);
        });

    private static SignalSource Counter(string id, int width, Func<Motherboard, uint> readValue)
    {
        uint widthMask = (1U << width) - 1;
        return new(new SignalDescription(id, width, SignalKind.RegisterOrCounter, false),
            board => new SignalReading(readValue(board), 0, widthMask, 0));
    }

    private static SignalSource ControllerShiftRegister(string id, Func<Motherboard, StandardController?> controller) =>
        new(new SignalDescription(id, 8, SignalKind.RegisterOrCounter, false), board =>
            controller(board) is StandardController pad ? new SignalReading(pad.ShiftRegister, 0, 0xFF, 0) : default);

    private static IEnumerable<SignalSource> SpriteOutputSignals()
    {
        for (int slot = 0; slot < 8; slot++)
        {
            int outputSlot = slot;
            string id = $"Rp2C02G.SpriteOutput{outputSlot}";
            yield return Counter($"{id}.Active", 1, board => board.Ppu.ReadSpriteOutputRegisters(outputSlot).Active ? 1U : 0U);
            yield return Counter($"{id}.SpriteZero", 1, board => board.Ppu.ReadSpriteOutputRegisters(outputSlot).SpriteZero ? 1U : 0U);
            yield return Counter($"{id}.XCounter", 8, board => board.Ppu.ReadSpriteOutputRegisters(outputSlot).XCounter);
            yield return Counter($"{id}.Attributes", 8, board => board.Ppu.ReadSpriteOutputRegisters(outputSlot).Attributes);
            yield return Counter($"{id}.PatternLow", 8, board => board.Ppu.ReadSpriteOutputRegisters(outputSlot).PatternLow);
            yield return Counter($"{id}.PatternHigh", 8, board => board.Ppu.ReadSpriteOutputRegisters(outputSlot).PatternHigh);
        }
    }
}
