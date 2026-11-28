namespace SDNES.Hardware.Ppu;

internal sealed partial class Rp2C02G
{
    private enum MemoryPhase
    {
        Idle,
        Address,
        Data
    }

    private readonly record struct MemoryAccess(ushort Address, bool Read, byte WriteData);

    private MemoryPhase memoryPhase;
    private MemoryAccess currentMemoryAccess;
    private MemoryAccess? pendingMemoryAccess;

    private bool RenderingAddressingActive => RenderingEnabled && (Scanline < 240 || Scanline == PreRenderLine);

    private void QueueCpuMemoryRead(ushort address)
    {
        pendingMemoryAccess = new MemoryAccess(address, Read: true, WriteData: 0);
    }

    private void QueueCpuMemoryWrite(ushort address, byte writeData)
    {
        pendingMemoryAccess = new MemoryAccess(address, Read: false, WriteData: writeData);
    }

    private void SamplePreviousMemoryDataPhase()
    {
        if (memoryPhase != MemoryPhase.Data || !currentMemoryAccess.Read)
            return;

        if (addressDataBus.KnownMask != byte.MaxValue)
            throw new InvalidOperationException(
                $"PPU read at ${currentMemoryAccess.Address:X4} has undefined data (known mask ${addressDataBus.KnownMask:X2}).");

        vramReadBuffer = addressDataBus.Value;
    }

    private void AdvanceMemoryPort()
    {
        if (memoryPhase == MemoryPhase.Address)
        {
            memoryPhase = MemoryPhase.Data;
        }
        else if (pendingMemoryAccess is MemoryAccess nextAccess)
        {
            currentMemoryAccess = nextAccess;
            pendingMemoryAccess = null;
            memoryPhase = MemoryPhase.Address;
        }
        else
        {
            memoryPhase = MemoryPhase.Idle;
        }
    }

    public void DriveMemoryPins()
    {
        ale.Value = memoryPhase == MemoryPhase.Address;
        memoryReadN.Value = memoryPhase != MemoryPhase.Data || !currentMemoryAccess.Read;
        memoryWriteN.Value = memoryPhase != MemoryPhase.Data || currentMemoryAccess.Read;

        if (memoryPhase != MemoryPhase.Idle)
            upperMemoryAddress.Value = (ushort)(currentMemoryAccess.Address & 0x3F00);

        if (ale.Value)
            addressDataDriver.Drive(unchecked((byte)currentMemoryAccess.Address));
        else if (!memoryWriteN.Value)
            addressDataDriver.Drive(currentMemoryAccess.WriteData);
        else
            addressDataDriver.Release();
    }

    private void AdvanceAddressRegisters()
    {
        if (addressCopyDelayDots > 0 && --addressCopyDelayDots == 0)
        {
            v = addressCopyValue;
            t = v;
        }
        if (vramReadHoldoffDots > 0)
            vramReadHoldoffDots--;

        if (!incrementVramAddressPending)
            return;

        incrementVramAddressPending = false;
        if (RenderingAddressingActive)
        {
            IncrementCoarseX();
            IncrementFineAndCoarseY();
        }
        else
        {
            int increment = (Control & 0x04) == 0 ? 1 : 32;
            v = (ushort)((v + increment) & 0x7FFF);
        }
    }

    private void IncrementCoarseX()
    {
        if ((v & 0x001F) == 31)
            v = (ushort)((v & ~0x001F) ^ 0x0400);
        else
            v++;
    }

    private void IncrementFineAndCoarseY()
    {
        if ((v & 0x7000) != 0x7000)
        {
            v += 0x1000;
            return;
        }

        int coarseY = (v >> 5) & 31;
        v &= 0x0FFF;
        if (coarseY == 29)
        {
            coarseY = 0;
            v ^= 0x0800;
        }
        else
        {
            coarseY = (coarseY + 1) & 31;
        }
        v = (ushort)((v & ~0x03E0) | (coarseY << 5));
    }
}
