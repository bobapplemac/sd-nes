namespace SDNES.Hardware.Ppu;

internal sealed partial class Rp2C02G
{
    private readonly byte[] secondaryOam = new byte[32];
    private readonly bool[] secondarySpriteZero = new bool[8];
    private readonly SpriteOutputUnit[] spriteOutputUnits =
        [new(), new(), new(), new(), new(), new(), new(), new()];

    private byte oamReadLatch;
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

    private void ClockSpriteEvaluationAndFetch()
    {
        if (!RenderingAddressingActive)
            return;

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
                ClockSpriteEvaluationWrite();
        }
        else if (Dot is >= 257 and <= 320)
        {
            ClockSpriteFetch();
        }
        else if (Dot >= 321)
        {
            oamReadLatch = secondaryOam[0];
        }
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

    private void ClockSpriteFetch()
    {
        OamAddress = 0;
        spriteFetchSlot = (Dot - 257) / 8;
        int fetchPhase = (Dot - 257) & 7;
        int spriteAddress = spriteFetchSlot * 4;
        oamReadLatch = secondaryOam[spriteAddress + Math.Min(fetchPhase, 3)];
        SpriteOutputUnit sprite = spriteOutputUnits[spriteFetchSlot];

        switch (fetchPhase)
        {
            case 0:
                spriteFetchY = oamReadLatch;
                // No evaluation occurred on the pre-render line, so line 0 has no sprites.
                sprite.Active = Scanline < 240 && spriteAddress < secondaryWriteAddress;
                sprite.SpriteZero = sprite.Active && secondarySpriteZero[spriteFetchSlot];
                sprite.PatternLow = 0;
                sprite.PatternHigh = 0;
                break;
            case 1:
                spriteFetchTile = oamReadLatch;
                break;
            case 2:
                sprite.Attributes = oamReadLatch;
                break;
            case 3:
                sprite.XCounter = oamReadLatch;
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
        int spriteLine = Scanline == PreRenderLine ? -1 : Scanline;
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
            if (!sprite.Active || sprite.XCounter != 0)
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

    private void ClockSpriteOutputUnits()
    {
        if (!RenderingEnabled || !ScanlinePixelDot)
            return;

        foreach (SpriteOutputUnit sprite in spriteOutputUnits)
        {
            if (sprite.Active)
                sprite.AdvancePixel();
        }
    }

    private void ResetSpritePipeline()
    {
        Array.Fill(secondaryOam, byte.MaxValue);
        BeginSpriteEvaluation();
        foreach (SpriteOutputUnit sprite in spriteOutputUnits)
            sprite.Active = false;
        spriteZeroHitPending = false;
        oamReadLatch = 0;
    }

    private sealed class SpriteOutputUnit
    {
        public bool Active;
        public bool SpriteZero;
        public byte XCounter;
        public byte Attributes;
        public byte PatternLow;
        public byte PatternHigh;

        private bool HorizontalFlip => (Attributes & 0x40) != 0;

        public int SamplePattern()
        {
            int bitMask = HorizontalFlip ? 0x01 : 0x80;
            return ((PatternLow & bitMask) != 0 ? 1 : 0) | ((PatternHigh & bitMask) != 0 ? 2 : 0);
        }

        public void AdvancePixel()
        {
            if (XCounter != 0)
            {
                XCounter--;
            }
            else if (HorizontalFlip)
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
