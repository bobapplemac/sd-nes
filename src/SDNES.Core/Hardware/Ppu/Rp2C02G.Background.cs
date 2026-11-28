namespace SDNES.Hardware.Ppu;

internal sealed partial class Rp2C02G
{
    private const ushort HorizontalScrollMask = 0x041F;
    private const ushort VerticalScrollMask = 0x7BE0;

    private byte fetchedTileIndex;
    private byte fetchedAttributePalette;
    private int fetchedAttributeQuadrantShift;
    private byte fetchedPatternLow;
    private byte fetchedPatternHigh;
    private ushort backgroundPatternLow;
    private ushort backgroundPatternHigh;
    private ushort backgroundAttributeLow;
    private ushort backgroundAttributeHigh;

    public DigitalPixel? PixelAtThisEdge { get; private set; }
    public ushort BackgroundPatternLow => backgroundPatternLow;
    public ushort BackgroundPatternHigh => backgroundPatternHigh;
    public ushort BackgroundAttributeLow => backgroundAttributeLow;
    public ushort BackgroundAttributeHigh => backgroundAttributeHigh;
    public byte FetchedTileIndex => fetchedTileIndex;
    public byte FetchedAttributePalette => fetchedAttributePalette;
    public int FetchedAttributeQuadrantShift => fetchedAttributeQuadrantShift;
    public byte FetchedPatternLow => fetchedPatternLow;
    public byte FetchedPatternHigh => fetchedPatternHigh;

    private bool BackgroundTileFetchDot => Dot is >= 1 and <= 256 or >= 321 and <= 336;
    private bool ScanlinePixelDot => Scanline < 240 && Dot is >= 1 and <= 256;
    private bool CoarseXClockDot => BackgroundTileFetchDot && (Dot & 7) == 0;

    private void ClockRenderingScroll(bool cpuVramIncrement, bool terminalYClock)
    {
        // The CPU port and the renderer use the same scroll counter strobes.
        if (cpuVramIncrement || CoarseXClockDot)
            IncrementCoarseX();
        if (cpuVramIncrement || terminalYClock)
            IncrementFineAndCoarseY();

        if (Dot == 257)
        {
            const ushort horizontalNametableBit = 0x0400;
            ushort horizontalScroll = (ushort)(t & HorizontalScrollMask);
            if (horizontalCopyCpuD0 is byte cpuDataBit)
                horizontalScroll = (ushort)((horizontalScroll & ~horizontalNametableBit) | (cpuDataBit << 10));
            v = (ushort)((v & ~HorizontalScrollMask) | horizontalScroll);
        }
        if (Scanline == PreRenderLine && Dot is >= 280 and <= 304)
            v = (ushort)((v & ~VerticalScrollMask) | (t & VerticalScrollMask));
    }

    private bool pipelineRanOnPreviousDot;

    private void ClockBackgroundShifters(bool renderingWasEnabled)
    {
        bool pipelineRanBeforeThisDot = pipelineRanOnPreviousDot;
        pipelineRanOnPreviousDot = renderingWasEnabled && (Scanline < 240 || Scanline == PreRenderLine);
        if (!pipelineRanOnPreviousDot)
            return;

        if (Dot is >= 2 and <= 257 or >= 322 and <= 337)
        {
            backgroundPatternLow = unchecked((ushort)(backgroundPatternLow << 1));
            // Normal tile reloads replace the serial bits before they are seen.
            // A rendering toggle can skip a reload and expose the high plane's serial 1.
            // See AccuracyCoin's BG Serial In case.
            backgroundPatternHigh = unchecked((ushort)((backgroundPatternHigh << 1) | 1));
            backgroundAttributeLow = unchecked((ushort)(backgroundAttributeLow << 1));
            backgroundAttributeHigh = unchecked((ushort)(backgroundAttributeHigh << 1));
        }

        if (pipelineRanBeforeThisDot &&
            ((Dot is >= 9 and <= 257 && (Dot & 7) == 1) || Dot is 329 or 337))
        {
            byte attributeLow = (fetchedAttributePalette & 1) != 0 ? byte.MaxValue : (byte)0;
            byte attributeHigh = (fetchedAttributePalette & 2) != 0 ? byte.MaxValue : (byte)0;
            backgroundPatternLow = (ushort)((backgroundPatternLow & 0xFF00) | fetchedPatternLow);
            backgroundPatternHigh = (ushort)((backgroundPatternHigh & 0xFF00) | fetchedPatternHigh);
            backgroundAttributeLow = (ushort)((backgroundAttributeLow & 0xFF00) | attributeLow);
            backgroundAttributeHigh = (ushort)((backgroundAttributeHigh & 0xFF00) | attributeHigh);
        }
    }

    private MemoryAccess? PrepareRenderingFetch(ushort nametableAddressBeforeScrollClock)
    {
        if (!RenderingAddressingActive)
            return null;

        if (BackgroundTileFetchDot)
        {
            return (Dot & 7) switch
            {
                1 => new MemoryAccess(NametableFetchAddress(), true, 0, MemoryReadTarget.Nametable),
                3 => PrepareAttributeFetch(),
                5 => new MemoryAccess(BackgroundPatternAddress(), true, 0, MemoryReadTarget.PatternLow),
                7 => new MemoryAccess((ushort)(BackgroundPatternAddress() + 8), true, 0, MemoryReadTarget.PatternHigh),
                _ => null
            };
        }

        if (Dot == 257)
            return new MemoryAccess(nametableAddressBeforeScrollClock, true, 0, MemoryReadTarget.Dummy);
        if (Dot is >= 258 and <= 320)
            return PrepareSpriteFetch();
        if (Dot is 337 or 339)
            return new MemoryAccess(NametableFetchAddress(), true, 0, MemoryReadTarget.Dummy);

        return null;
    }

    private ushort NametableFetchAddress() => (ushort)(0x2000 | (v & 0x0FFF));

    private MemoryAccess PrepareAttributeFetch()
    {
        ushort address = (ushort)(0x23C0 | (v & 0x0C00) | ((v >> 4) & 0x0038) | ((v >> 2) & 0x0007));
        fetchedAttributeQuadrantShift = ((v >> 4) & 4) | (v & 2);
        return new MemoryAccess(address, true, 0, MemoryReadTarget.Attribute);
    }

    private ushort BackgroundPatternAddress()
    {
        int tableBase = (Control & 0x10) != 0 ? 0x1000 : 0;
        int fineY = (v >> 12) & 7;
        return (ushort)(tableBase + fetchedTileIndex * 16 + fineY);
    }

    private void LatchPpuMemoryRead(MemoryReadTarget target, byte readData)
    {
        switch (target)
        {
            case MemoryReadTarget.CpuReadBuffer:
                vramReadBuffer = readData;
                break;
            case MemoryReadTarget.Nametable:
                fetchedTileIndex = readData;
                break;
            case MemoryReadTarget.Attribute:
                fetchedAttributePalette = (byte)((readData >> fetchedAttributeQuadrantShift) & 3);
                break;
            case MemoryReadTarget.PatternLow:
                fetchedPatternLow = readData;
                break;
            case MemoryReadTarget.PatternHigh:
                fetchedPatternHigh = readData;
                break;
            case MemoryReadTarget.SpriteLow:
                spriteOutputUnits[spriteFetchSlot].PatternLow = readData;
                break;
            case MemoryReadTarget.SpriteHigh:
                spriteOutputUnits[spriteFetchSlot].PatternHigh = readData;
                break;
        }
    }

    private void SelectVisiblePixel()
    {
        if (!ScanlinePixelDot)
            return;

        byte x = (byte)(Dot - 1);
        byte backgroundPaletteIndex = SelectBackgroundPaletteIndex(x);
        byte selectedPaletteIndex = ComposeSpriteAndBackground(x, backgroundPaletteIndex);
        ushort paletteAddress = !RenderingEnabled && (v & PpuAddressMask) >= 0x3F00
            ? (ushort)(v & PpuAddressMask)
            : (ushort)(0x3F00 | selectedPaletteIndex);
        PixelAtThisEdge = new DigitalPixel(x, (byte)Scanline, ReadPaletteColor(paletteAddress), (byte)(Mask >> 5));
    }

    private byte SelectBackgroundPaletteIndex(byte x)
    {
        bool backgroundVisible = RenderingEnabled && (Mask & 0x08) != 0
            && (x >= 8 || (Mask & 0x02) != 0);
        if (!backgroundVisible)
            return 0;

        int pixelMask = 0x8000 >> fineX;
        int pattern = ((backgroundPatternLow & pixelMask) != 0 ? 1 : 0)
            | ((backgroundPatternHigh & pixelMask) != 0 ? 2 : 0);
        if (pattern == 0)
            return 0;

        int palette = ((backgroundAttributeLow & pixelMask) != 0 ? 4 : 0)
            | ((backgroundAttributeHigh & pixelMask) != 0 ? 8 : 0);
        return (byte)(palette | pattern);
    }

    private void ResetBackgroundPipeline()
    {
        pipelineRanOnPreviousDot = false;
        fetchedTileIndex = 0;
        fetchedAttributePalette = 0;
        fetchedAttributeQuadrantShift = 0;
        fetchedPatternLow = 0;
        fetchedPatternHigh = 0;
        backgroundPatternLow = 0;
        backgroundPatternHigh = 0;
        backgroundAttributeLow = 0;
        backgroundAttributeHigh = 0;
        PixelAtThisEdge = null;
    }
}
