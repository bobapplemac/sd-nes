namespace SDNES.Hardware.Ppu;

internal sealed partial class Rp2C02G
{
    private readonly byte[] secondaryOam = new byte[32];
    private readonly bool[] secondarySpriteZero = new bool[8];
    private readonly SpriteOutputUnit[] spriteOutputUnits =
        [new(), new(), new(), new(), new(), new(), new(), new()];

    private byte oamReadLatch;
    private int secondaryOamRowRetainedDuringBlank;
    private int secondaryOamFetchAddress;
    private bool secondaryOamAddressIncrementInhibited;
    private byte evaluationStartAddress;
    private int secondaryWriteAddress;
    private int spriteCopyBytesRemaining;
    private bool primaryOamScanWrapped;
    private int overflowCopyBytesRemaining;
    private bool overflowCandidateFound;
    private int spriteFetchSlot;
    private byte spriteFetchY;
    private byte spriteFetchTile;
    private bool spriteZeroHitPending;

    private int SpriteHeight => (Control & 0x20) == 0 ? 8 : 16;

    public byte OamDataLatch => oamReadLatch;
    public int SecondaryOamEvaluationWriteIndex => secondaryWriteAddress;
    public byte SpriteEvaluationStartAddress => evaluationStartAddress;
    public int SpriteCopyBytesRemaining => spriteCopyBytesRemaining;
    public bool PrimaryOamScanWrapped => primaryOamScanWrapped;
    public int SpriteOverflowCopyBytesRemaining => overflowCopyBytesRemaining;
    public bool SpriteOverflowCandidateFound => overflowCandidateFound;
    public int SpriteFetchSlot => spriteFetchSlot;
    public byte SpriteFetchY => spriteFetchY;
    public byte SpriteFetchTile => spriteFetchTile;
    public byte ReadPhysicalSecondaryOam(int address) => secondaryOam[address];

    public SpriteOutputRegisters ReadSpriteOutputRegisters(int slot)
    {
        SpriteOutputUnit sprite = spriteOutputUnits[slot];
        return new SpriteOutputRegisters(sprite.Active, sprite.SpriteZero, sprite.XCounter,
            sprite.Attributes, sprite.PatternLow, sprite.PatternHigh);
    }

    public readonly record struct SpriteOutputRegisters(
        bool Active, bool SpriteZero, byte XCounter, byte Attributes, byte PatternLow, byte PatternHigh);

    private byte SampleOamData() => RenderingAddressingActive ? oamReadLatch : primaryOam[OamAddress];

    private void ClockOamRowHandoff(bool renderingWasEnabled)
    {
        if (renderingWasEnabled && !RenderingEnabled)
        {
            if (Scanline < 240)
                secondaryOamRowRetainedDuringBlank = Dot switch
                {
                    >= 1 and <= 64 => (Dot - 1) / 2,
                    >= 66 and <= 256 => secondaryWriteAddress & 0x1F,
                    >= 257 and <= 340 => secondaryOamFetchAddress,
                    _ => 0
                };
            else if (Scanline == PreRenderLine && Dot is >= 257 and <= 340)
                secondaryOamRowRetainedDuringBlank = secondaryOamFetchAddress;
        }

        if (RenderingAddressingActive && Scanline == PreRenderLine && Dot == 0)
        {
            // The auto-start of rendering switches address sources during an OAM access.
            int sourceRow = OamAddress >> 3;
            int destinationRow = secondaryOamRowRetainedDuringBlank;
            Array.Copy(primaryOam, sourceRow * 8, primaryOam, destinationRow * 8, 8);
            secondaryOam[destinationRow] = secondaryOam[sourceRow];
        }
    }

    private void AdvancePrimaryOamAddressOnEvaluationDisable(bool renderingWasEnabled)
    {
        // Use the settled +1 outcome of a render disable in the evaluation window.
        if (renderingWasEnabled && !RenderingEnabled && Scanline < 240 && Dot is >= 65 and <= 256)
            OamAddress = unchecked((byte)(OamAddress + 1));
    }

    private void ClockSpriteEvaluationAndFetch(bool renderingWasEnabled)
    {
        // The even evaluation dot can finish the preceding odd dot's OAM read.
        bool finishEvaluationWrite = renderingWasEnabled && Scanline < 240
            && Dot is >= 66 and <= 256 && (Dot & 1) == 0;
        if (!RenderingAddressingActive && !finishEvaluationWrite)
        {
            oamReadLatch = primaryOam[OamAddress];
            return;
        }

        if (Scanline < 240 && Dot is >= 1 and <= 64)
        {
            oamReadLatch = byte.MaxValue;
            if ((Dot & 1) == 0)
                secondaryOam[(Dot >> 1) - 1] = byte.MaxValue;
        }
        else if (Scanline < 240 && Dot is >= 65 and <= 256)
        {
            if (Dot == 65)
                BeginSpriteEvaluation();

            if ((Dot & 1) != 0)
                oamReadLatch = primaryOam[OamAddress];
            else
            {
                ClockSpriteEvaluationWrite();
                if (secondaryWriteAddress == secondaryOam.Length)
                    secondaryOamAddressIncrementInhibited = true;
            }
        }
        else if (Dot is >= 257 and <= 320)
        {
            ClockSpriteFetch(renderingWasEnabled);
        }
        else if (Dot >= 321)
            oamReadLatch = secondaryOam[secondaryOamFetchAddress];
    }

    private void ClockSecondaryOamFetchAddress(bool renderingWasEnabled)
    {
        // The address clock sees the render gate from the preceding dot.
        if (renderingWasEnabled && (Scanline < 240 || Scanline == PreRenderLine)
            && Dot is >= 258 and <= 321 && ((Dot - 257) & 7) <= 3)
            AdvanceSecondaryOamFetchAddress();
    }

    private void ResetSecondaryOamAddressOnStrobe(bool renderingWasEnabled)
    {
        if (!renderingWasEnabled || (Scanline >= 240 && Scanline != PreRenderLine) || Dot is not (64 or 256 or 340))
            return;
        secondaryOamFetchAddress = 0;
        secondaryOamAddressIncrementInhibited = false;
        secondaryOamRowRetainedDuringBlank = 0;
    }

    private void AdvanceSecondaryOamFetchAddress()
    {
        if (secondaryOamAddressIncrementInhibited)
            return;
        secondaryOamFetchAddress = (secondaryOamFetchAddress + 1) & 0x1F;
        secondaryOamAddressIncrementInhibited = secondaryOamFetchAddress == 0;
    }

    private void BeginSpriteEvaluation()
    {
        evaluationStartAddress = OamAddress;
        secondaryWriteAddress = 0;
        spriteCopyBytesRemaining = 0;
        primaryOamScanWrapped = false;
        overflowCopyBytesRemaining = 0;
        overflowCandidateFound = false;
        Array.Clear(secondarySpriteZero);
    }

    private void ClockSpriteEvaluationWrite()
    {
        if (primaryOamScanWrapped)
        {
            AdvancePrimarySprite();
            // After primary OAM wraps, the even evaluation dot reads secondary OAM.
            oamReadLatch = secondaryOam[secondaryWriteAddress & 0x1F];
            return;
        }

        if (secondaryWriteAddress == secondaryOam.Length)
        {
            ClockSpriteOverflowSearch();
            // The disabled secondary write leaves its selected byte on the OAM latch.
            oamReadLatch = secondaryOam[0];
            return;
        }

        secondaryOam[secondaryWriteAddress] = oamReadLatch;
        if (spriteCopyBytesRemaining > 0)
        {
            spriteCopyBytesRemaining--;
            secondaryWriteAddress++;
            AdvancePrimaryOamByte();
            // The range comparator sees X on the final copied byte.
            if (spriteCopyBytesRemaining == 0 && !SpriteIsInRange(oamReadLatch))
                OamAddress &= 0xFC;
        }
        else if (SpriteIsInRange(oamReadLatch))
        {
            secondarySpriteZero[secondaryWriteAddress / 4] = OamAddress == evaluationStartAddress;
            spriteCopyBytesRemaining = 3;
            secondaryWriteAddress++;
            AdvancePrimaryOamByte();
        }
        else
        {
            AdvancePrimarySprite();
            // A rejected candidate restarts at the next sprite's Y byte.
            OamAddress &= 0xFC;
        }
    }

    private void ClockSpriteOverflowSearch()
    {
        if (overflowCopyBytesRemaining > 0)
        {
            overflowCopyBytesRemaining--;
            AdvancePrimaryOamByte();
            if (overflowCopyBytesRemaining == 0)
                OamAddress &= 0xFC;
        }
        else if (overflowCandidateFound)
        {
            AdvancePrimarySprite();
        }
        else if (SpriteIsInRange(oamReadLatch))
        {
            SpriteOverflow = true;
            overflowCandidateFound = true;
            overflowCopyBytesRemaining = 3;
            AdvancePrimaryOamByte();
        }
        else
        {
            // Once secondary OAM is full, both n and m advance without a carry.
            // A later comparison can therefore treat a tile or attribute byte as Y.
            int nextByteWithinSprite = (OamAddress + 1) & 3;
            AdvancePrimarySprite();
            OamAddress = (byte)((OamAddress & 0xFC) | nextByteWithinSprite);
        }
    }

    private bool SpriteIsInRange(byte spriteY)
    {
        int row = Scanline - spriteY;
        return row >= 0 && row < SpriteHeight;
    }

    private void AdvancePrimarySprite()
    {
        primaryOamScanWrapped |= OamAddress >= 0xFC;
        OamAddress = unchecked((byte)(OamAddress + 4));
    }

    private void AdvancePrimaryOamByte()
    {
        primaryOamScanWrapped |= OamAddress == byte.MaxValue;
        OamAddress = unchecked((byte)(OamAddress + 1));
    }

    private void ClockSpriteFetch(bool renderingWasEnabled)
    {
        OamAddress = 0;
        spriteFetchSlot = (Dot - 257) / 8;
        int fetchPhase = (Dot - 257) & 7;
        int spriteAddress = spriteFetchSlot * 4;
        byte selectedSecondaryByte = secondaryOam[secondaryOamFetchAddress];
        // On resume the loader still sees the primary byte latched during blanking.
        byte spriteLoadByte = renderingWasEnabled ? selectedSecondaryByte : oamReadLatch;
        oamReadLatch = selectedSecondaryByte;
        SpriteOutputUnit sprite = spriteOutputUnits[spriteFetchSlot];

        switch (fetchPhase)
        {
            case 0:
                // The row comparator sees the selected secondary byte independently of the output loads.
                spriteFetchY = selectedSecondaryByte;
                // Pre-render does not overwrite secondary OAM. Its fetch comparator sees line 5.
                sprite.Active = spriteAddress < secondaryWriteAddress &&
                    (Scanline != PreRenderLine || (Scanline & 0xFF) - spriteFetchY is >= 0
                        && (Scanline & 0xFF) - spriteFetchY < SpriteHeight);
                sprite.SpriteZero = sprite.Active && secondarySpriteZero[spriteFetchSlot];
                break;
            case 1:
                spriteFetchTile = spriteLoadByte;
                break;
            case 2:
                sprite.Attributes = spriteLoadByte;
                break;
            case 3:
                sprite.XCounter = spriteLoadByte;
                break;
        }
    }

    private MemoryAccess? PrepareSpriteFetch()
    {
        int fetchPhase = (Dot - 257) & 7;
        return fetchPhase switch
        {
            0 or 2 => new MemoryAccess(NametableFetchAddress(), true, 0, MemoryReadTarget.Dummy),
            4 => new MemoryAccess(SpritePatternAddress(), true, 0, MemoryReadTarget.SpriteLow),
            6 => new MemoryAccess((ushort)(SpritePatternAddress() + 8), true, 0, MemoryReadTarget.SpriteHigh),
            _ => null
        };
    }

    private ushort SpritePatternAddress()
    {
        SpriteOutputUnit sprite = spriteOutputUnits[spriteFetchSlot];
        int tile = sprite.Active ? spriteFetchTile : 0xFF;
        int spriteLine = Scanline == PreRenderLine && !sprite.Active ? -1 : Scanline & 0xFF;
        int row = (spriteLine - spriteFetchY) & (SpriteHeight - 1);
        if ((sprite.Attributes & 0x80) != 0)
            row = SpriteHeight - 1 - row;

        if (SpriteHeight == 16)
        {
            // The tile's low bit selects the bank. Its even/odd tile pair holds the two halves.
            return (ushort)(((tile & 1) << 12) | ((tile & 0xFE) << 4) | ((row & 8) << 1) | (row & 7));
        }

        int tableBase = (Control & 0x08) != 0 ? 0x1000 : 0;
        return (ushort)(tableBase | (tile << 4) | row);
    }

    private byte ComposeSpriteAndBackground(byte x, byte backgroundPaletteIndex)
    {
        bool spriteVisible = RenderingEnabled && (Mask & 0x10) != 0
            && (x >= 8 || (Mask & 0x04) != 0);
        if (!spriteVisible)
            return backgroundPaletteIndex;

        foreach (SpriteOutputUnit sprite in spriteOutputUnits)
        {
            if (!sprite.Active || sprite.CountingX)
                continue;

            int pattern = sprite.SamplePattern();
            if (pattern == 0)
                continue;

            if (sprite.SpriteZero && backgroundPaletteIndex != 0 && x != 255)
                spriteZeroHitPending = true;

            // A higher-priority sprite still hides lower-priority sprites when it is behind BG.
            if (backgroundPaletteIndex != 0 && (sprite.Attributes & 0x20) != 0)
                return backgroundPaletteIndex;

            return (byte)(0x10 | ((sprite.Attributes & 3) << 2) | pattern);
        }

        return backgroundPaletteIndex;
    }

    private bool spriteCountdownRequested;

    private void ClockSpriteOutputUnits()
    {
        if (Dot == 339 && RenderingAddressingActive)
            spriteCountdownRequested = true;
        if (Dot == 340 && spriteCountdownRequested)
            StartSpriteXCountdowns();

        if (!ScanlinePixelDot)
            return;

        foreach (SpriteOutputUnit sprite in spriteOutputUnits)
            sprite.AdvancePixel(RenderingEnabled);
        if (Scanline == 0 && Dot == 1 && spriteCountdownRequested)
            StartSpriteXCountdowns();
    }

    private void StartSpriteXCountdowns()
    {
        foreach (SpriteOutputUnit sprite in spriteOutputUnits)
            sprite.CountingX = sprite.XCounter != 0;
        spriteCountdownRequested = false;
    }

    private void ResetSpritePipeline()
    {
        Array.Fill(secondaryOam, byte.MaxValue);
        BeginSpriteEvaluation();
        foreach (SpriteOutputUnit sprite in spriteOutputUnits)
        {
            sprite.Active = false;
            sprite.CountingX = false;
        }
        spriteZeroHitPending = false;
        spriteCountdownRequested = false;
        oamReadLatch = 0;
        secondaryOamRowRetainedDuringBlank = 0;
        secondaryOamFetchAddress = 0;
        secondaryOamAddressIncrementInhibited = false;
    }

    private sealed class SpriteOutputUnit
    {
        public bool Active;
        public bool SpriteZero;
        public byte XCounter;
        public bool CountingX;
        public byte Attributes;
        public byte PatternLow;
        public byte PatternHigh;

        private bool HorizontalFlip => (Attributes & 0x40) != 0;

        public int SamplePattern()
        {
            int bitMask = HorizontalFlip ? 0x01 : 0x80;
            return ((PatternLow & bitMask) != 0 ? 1 : 0) | ((PatternHigh & bitMask) != 0 ? 2 : 0);
        }

        public void AdvancePixel(bool renderingEnabled)
        {
            if (CountingX)
            {
                if (XCounter != 0)
                    XCounter--;
                CountingX = XCounter != 0;
                return;
            }
            if (!renderingEnabled)
                return;

            if (HorizontalFlip)
            {
                PatternLow >>= 1;
                PatternHigh >>= 1;
            }
            else
            {
                PatternLow = unchecked((byte)(PatternLow << 1));
                PatternHigh = unchecked((byte)(PatternHigh << 1));
            }
        }
    }
}
