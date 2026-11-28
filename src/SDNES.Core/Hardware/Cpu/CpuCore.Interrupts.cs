namespace SDNES.Hardware.Cpu;

internal sealed partial class CpuCore
{
    private enum InterruptSource
    {
        None,
        Irq,
        Nmi
    }

    private const ushort NmiVector = 0xFFFA;
    private const ushort ResetVector = 0xFFFC;
    private const ushort IrqVector = 0xFFFE;

    private bool previousNmiN = true;
    private bool nmiEdgePending;
    private bool irqLevelSampled;
    private InterruptSource acceptedInterrupt;
    private InterruptSource interruptEntrySource;
    private bool interruptEntryFromBrk;
    private ushort interruptVectorAddress;
    private byte resetStackReadsRemaining;

    public bool NmiEdgePending => nmiEdgePending;
    public bool IrqLevelSampled => irqLevelSampled;
    public bool NmiAccepted => acceptedInterrupt == InterruptSource.Nmi;
    public bool IrqAccepted => acceptedInterrupt == InterruptSource.Irq;
    public ushort? SelectedInterruptVector => busCycle is BusCycle.PushInterruptStatus
        or BusCycle.ReadInterruptVectorLow or BusCycle.ReadInterruptVectorHigh ? interruptVectorAddress : null;

    public void SampleInterruptLines(bool nmiN, bool irqN)
    {
        SampleNmiPin(nmiN);
        SampleIrqPin(irqN);
    }

    public void SampleNmiPin(bool nmiN)
    {
        nmiEdgePending |= previousNmiN && !nmiN;
        previousNmiN = nmiN;
    }

    public void SampleIrqPin(bool irqN)
    {
        irqLevelSampled = !irqN;
    }

    public void PrepareResetSequence()
    {
        nmiEdgePending = false;
        previousNmiN = true;
        irqLevelSampled = false;
        acceptedInterrupt = InterruptSource.None;
        interruptEntrySource = InterruptSource.None;
        resetStackReadsRemaining = 3;
        PrepareReadCycle(ProgramCounter, BusCycle.ReadResetFirstDiscard);
    }

    private void PollInterruptAtInstructionBoundary()
    {
        // The pins sampled at this cycle's close are available before the cycle
        // just prepared. CLI, SEI and PLP have not changed I at their poll.
        bool pollHere = busCycle switch
        {
            BusCycle.ReadImplied => operation is not (Operation.Brk or Operation.Pha or Operation.Php
                or Operation.Pla or Operation.Plp or Operation.Rti or Operation.Rts),
            BusCycle.FetchAddressLowOrOperand => addressingMode is AddressingMode.Immediate or AddressingMode.Relative,
            BusCycle.FetchAbsoluteHigh => operation == Operation.Jmp && addressingMode == AddressingMode.Absolute,
            BusCycle.ReadIndirectHigh => addressingMode == AddressingMode.Indirect,
            BusCycle.ReadTentativeIndexedAddress => !WritesRegisterToMemory && !ModifiesMemory
                && BusAddress == effectiveAddress,
            BusCycle.ReadOperand => !ModifiesMemory,
            BusCycle.WriteResult or BusCycle.ReadBranchAcrossPage or BusCycle.FetchJsrTargetHigh
                or BusCycle.PushRegister or BusCycle.ReadRtsReturnAddress => true,
            BusCycle.PullRegisterOrStatus => operation != Operation.Rti,
            BusCycle.PullReturnHigh => operation == Operation.Rti,
            _ => false
        };

        if (!pollHere)
            return;

        if (nmiEdgePending)
            acceptedInterrupt = InterruptSource.Nmi;
        else if (acceptedInterrupt == InterruptSource.None && irqLevelSampled
            && !IsStatusFlagSet(ProcessorStatusFlag.InterruptDisable))
            acceptedInterrupt = InterruptSource.Irq;
    }

    private void BeginAcceptedInterrupt()
    {
        interruptEntrySource = acceptedInterrupt;
        acceptedInterrupt = InterruptSource.None;
        interruptEntryFromBrk = false;
        InstructionRegister = 0;
        // An accepted IRQ/NMI discards the opcode and reads the same PC again.
        PrepareReadCycle(ProgramCounter, BusCycle.ReadInterruptDiscard);
    }

    private void PrepareInterruptReturnHigh()
    {
        if (interruptEntryFromBrk)
            interruptEntrySource = InterruptSource.None;

        PrepareWriteCycle(StackAddress, (byte)(ProgramCounter >> 8), BusCycle.PushInterruptReturnHigh);
    }

    private void SelectInterruptVector()
    {
        if (nmiEdgePending || interruptEntrySource == InterruptSource.Nmi)
        {
            interruptVectorAddress = NmiVector;
            nmiEdgePending = false;
        }
        else
        {
            interruptVectorAddress = IrqVector;
        }

        interruptEntrySource = InterruptSource.None;
    }

    private void CompleteResetRead(byte readData)
    {
        switch (busCycle)
        {
            case BusCycle.ReadResetFirstDiscard:
                PrepareReadCycle(ProgramCounter, BusCycle.ReadResetSecondDiscard);
                break;
            case BusCycle.ReadResetSecondDiscard:
                PrepareReadCycle(StackAddress, BusCycle.ReadResetStack);
                break;
            case BusCycle.ReadResetStack:
                DecrementStackPointer();
                if (--resetStackReadsRemaining != 0)
                {
                    PrepareReadCycle(StackAddress, BusCycle.ReadResetStack);
                }
                else
                {
                    SetStatusFlag(ProcessorStatusFlag.InterruptDisable, true);
                    PrepareReadCycle(ResetVector, BusCycle.ReadResetVectorLow);
                }
                break;
            case BusCycle.ReadResetVectorLow:
                addressLow = readData;
                PrepareReadCycle(ResetVector + 1, BusCycle.ReadResetVectorHigh);
                break;
            case BusCycle.ReadResetVectorHigh:
                PrepareOpcodeFetchAt(JoinAddressBytes(addressLow, readData));
                break;
        }
    }

    private void CompleteJamRead()
    {
        // Keep the bus visible after the instruction sequencer locks up.
        switch (busCycle)
        {
            case BusCycle.ReadJamFollowingAddress:
                PrepareReadCycle(0xFFFF, BusCycle.ReadJamFirstVectorHigh);
                break;
            case BusCycle.ReadJamFirstVectorHigh:
                PrepareReadCycle(0xFFFE, BusCycle.ReadJamFirstVectorLow);
                break;
            case BusCycle.ReadJamFirstVectorLow:
                PrepareReadCycle(0xFFFE, BusCycle.ReadJamSecondVectorLow);
                break;
            case BusCycle.ReadJamSecondVectorLow:
                PrepareReadCycle(0xFFFF, BusCycle.ReadJamHeldAddress);
                break;
        }
    }
}
