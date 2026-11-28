namespace SDNES.Hardware.Cpu;

internal sealed partial class CpuCore
{
    private enum BusCycle
    {
        FetchOpcode,
        ReadImplied,
        FetchAddressLowOrOperand,
        FetchAbsoluteHigh,
        ReadUnindexedZeroPage,
        ReadIndirectLow,
        ReadIndirectHigh,
        ReadTentativeIndexedAddress,
        ReadOperand,
        WriteOriginalOperand,
        WriteResult,
        ReadBranchNextAddress,
        ReadBranchAcrossPage,
        ReadStackBeforeJsrPush,
        PushJsrReturnHigh,
        PushJsrReturnLow,
        FetchJsrTargetHigh,
        PushRegister,
        ReadStackBeforePull,
        PullRegisterOrStatus,
        PullReturnLow,
        PullReturnHigh,
        ReadRtsReturnAddress,
        PushInterruptReturnHigh,
        PushInterruptReturnLow,
        PushInterruptStatus,
        ReadInterruptVectorLow,
        ReadInterruptVectorHigh,
        ReadInterruptDiscard,
        ReadResetFirstDiscard,
        ReadResetSecondDiscard,
        ReadResetStack,
        ReadResetVectorLow,
        ReadResetVectorHigh,
        ReadJamFollowingAddress,
        ReadJamFirstVectorHigh,
        ReadJamFirstVectorLow,
        ReadJamSecondVectorLow,
        ReadJamHeldAddress
    }

    private BusCycle busCycle;
    private AddressingMode addressingMode;
    private Operation operation;
    private byte addressLow;
    private byte zeroPagePointer;
    private ushort effectiveAddress;
    private byte originalMemoryByte;
    private bool tentativeIndexedReadHeld;

    public byte InstructionRegister { get; private set; }
    public ushort BusAddress { get; private set; }
    public bool BusRead { get; private set; } = true;
    public byte BusWriteData { get; private set; }
    public bool OpcodeFetchPending => busCycle == BusCycle.FetchOpcode;

    // The address under construction can differ from the address prepared for the next bus cycle.
    public ushort? ComputedEffectiveAddress => busCycle switch
    {
        BusCycle.ReadTentativeIndexedAddress or BusCycle.ReadOperand or BusCycle.WriteOriginalOperand
            or BusCycle.WriteResult or BusCycle.ReadBranchNextAddress or BusCycle.ReadBranchAcrossPage => effectiveAddress,
        _ => null
    };

    public byte? ReadModifyWriteOriginalOperand => busCycle == BusCycle.WriteOriginalOperand
        || (busCycle == BusCycle.WriteResult && ModifiesMemory) ? originalMemoryByte : null;

    public void HoldReadCycle()
    {
        if (busCycle == BusCycle.ReadTentativeIndexedAddress)
            tentativeIndexedReadHeld = true;
    }

    public void PrepareOpcodeFetchAt(ushort address)
    {
        ProgramCounter = address;
        PrepareOpcodeFetch();
    }

    public void CompleteBusCycle(byte readData)
    {
        switch (busCycle)
        {
            case BusCycle.FetchOpcode:
                if (acceptedInterrupt != InterruptSource.None)
                    BeginAcceptedInterrupt();
                else
                    LatchOpcodeAndPrepareOperand(readData);
                break;
            case BusCycle.ReadImplied:
                CompleteImpliedRead();
                break;
            case BusCycle.FetchAddressLowOrOperand:
                LatchOperandOrAddressLow(readData);
                break;
            case BusCycle.FetchAbsoluteHigh:
                LatchAbsoluteAddressHigh(readData);
                break;
            case BusCycle.ReadUnindexedZeroPage:
                CompleteZeroPageIndexRead();
                break;
            case BusCycle.ReadIndirectLow:
                LatchIndirectAddressLow(readData);
                break;
            case BusCycle.ReadIndirectHigh:
                LatchIndirectAddressHigh(readData);
                break;
            case BusCycle.ReadTentativeIndexedAddress:
                CompleteTentativeIndexedRead(readData);
                break;
            case BusCycle.ReadOperand:
                CompleteMemoryOperandRead(readData);
                break;
            case BusCycle.WriteOriginalOperand:
                PrepareWriteCycle(effectiveAddress, ModifyOperandByte(originalMemoryByte), BusCycle.WriteResult);
                break;
            case BusCycle.WriteResult:
                PrepareOpcodeFetch();
                break;
            case BusCycle.ReadBranchNextAddress:
                CompleteTakenBranchRead();
                break;
            case BusCycle.ReadBranchAcrossPage:
                PrepareOpcodeFetchAt(effectiveAddress);
                break;
            case BusCycle.ReadInterruptDiscard:
                PrepareInterruptReturnHigh();
                break;
            case BusCycle.ReadResetFirstDiscard:
            case BusCycle.ReadResetSecondDiscard:
            case BusCycle.ReadResetStack:
            case BusCycle.ReadResetVectorLow:
            case BusCycle.ReadResetVectorHigh:
                CompleteResetRead(readData);
                break;
            case BusCycle.ReadJamFollowingAddress:
            case BusCycle.ReadJamFirstVectorHigh:
            case BusCycle.ReadJamFirstVectorLow:
            case BusCycle.ReadJamSecondVectorLow:
            case BusCycle.ReadJamHeldAddress:
                CompleteJamRead();
                break;
            default:
                CompleteStackCycle(readData);
                break;
        }

        PollInterruptAtInstructionBoundary();
    }

    private void LatchOpcodeAndPrepareOperand(byte opcode)
    {
        InstructionRegister = opcode;
        AdvanceProgramCounter();
        (operation, addressingMode) = DecodeOpcode(opcode);

        if (operation == Operation.Jam)
        {
            PrepareReadCycle(ProgramCounter, BusCycle.ReadJamFollowingAddress);
            return;
        }

        BusCycle nextCycle = addressingMode is AddressingMode.Implied or AddressingMode.Accumulator
            ? BusCycle.ReadImplied
            : BusCycle.FetchAddressLowOrOperand;
        PrepareReadCycle(ProgramCounter, nextCycle);
    }

    private void LatchOperandOrAddressLow(byte readData)
    {
        AdvanceProgramCounter();
        switch (addressingMode)
        {
            case AddressingMode.Immediate:
                ApplyReadOperand(readData);
                break;
            case AddressingMode.Relative:
                PrepareBranchDisplacement(unchecked((sbyte)readData));
                break;
            case AddressingMode.ZeroPage:
                PrepareMemoryAccess(readData);
                break;
            case AddressingMode.ZeroPageX:
            case AddressingMode.ZeroPageY:
            case AddressingMode.IndexedIndirectX:
                zeroPagePointer = readData;
                // Indexed zero-page paths expose the unindexed dummy read.
                PrepareReadCycle(zeroPagePointer, BusCycle.ReadUnindexedZeroPage);
                break;
            case AddressingMode.IndirectIndexedY:
                zeroPagePointer = readData;
                PrepareReadCycle(zeroPagePointer, BusCycle.ReadIndirectLow);
                break;
            default:
                addressLow = readData;
                if (operation == Operation.Jsr)
                    PrepareReadCycle(StackAddress, BusCycle.ReadStackBeforeJsrPush);
                else
                    PrepareReadCycle(ProgramCounter, BusCycle.FetchAbsoluteHigh);
                break;
        }
    }

    private void LatchAbsoluteAddressHigh(byte highByte)
    {
        AdvanceProgramCounter();
        ushort baseAddress = JoinAddressBytes(addressLow, highByte);

        switch (addressingMode)
        {
            case AddressingMode.Indirect:
                effectiveAddress = baseAddress;
                PrepareReadCycle(baseAddress, BusCycle.ReadIndirectLow);
                break;
            case AddressingMode.AbsoluteX:
                PrepareIndexedAccess(baseAddress, X);
                break;
            case AddressingMode.AbsoluteY:
                PrepareIndexedAccess(baseAddress, Y);
                break;
            default:
                if (operation == Operation.Jmp)
                    PrepareOpcodeFetchAt(baseAddress);
                else
                    PrepareMemoryAccess(baseAddress);
                break;
        }
    }

    private void CompleteZeroPageIndexRead()
    {
        byte index = addressingMode == AddressingMode.ZeroPageY ? Y : X;
        byte indexedAddress = unchecked((byte)(zeroPagePointer + index));
        if (addressingMode == AddressingMode.IndexedIndirectX)
        {
            zeroPagePointer = indexedAddress;
            PrepareReadCycle(zeroPagePointer, BusCycle.ReadIndirectLow);
        }
        else
        {
            PrepareMemoryAccess(indexedAddress);
        }
    }

    private void LatchIndirectAddressLow(byte lowByte)
    {
        addressLow = lowByte;
        // Both zero-page pointers and indirect JMP take the high byte within the old page.
        ushort highByteAddress = addressingMode == AddressingMode.Indirect
            ? NextAddressWithinPage(effectiveAddress)
            : unchecked((byte)(zeroPagePointer + 1));
        PrepareReadCycle(highByteAddress, BusCycle.ReadIndirectHigh);
    }

    private void LatchIndirectAddressHigh(byte highByte)
    {
        ushort pointedAddress = JoinAddressBytes(addressLow, highByte);
        if (addressingMode == AddressingMode.Indirect)
            PrepareOpcodeFetchAt(pointedAddress);
        else if (addressingMode == AddressingMode.IndirectIndexedY)
            PrepareIndexedAccess(pointedAddress, Y);
        else
            PrepareMemoryAccess(pointedAddress);
    }

    private void PrepareIndexedAccess(ushort baseAddress, byte index)
    {
        tentativeIndexedReadHeld = false;
        effectiveAddress = unchecked((ushort)(baseAddress + index));
        // The low-byte adder supplies the bus before the page carry reaches the high byte.
        ushort tentativeAddress = WithPageOf(baseAddress, effectiveAddress);
        PrepareReadCycle(tentativeAddress, BusCycle.ReadTentativeIndexedAddress);
    }

    private void CompleteTentativeIndexedRead(byte readData)
    {
        if (operation is Operation.Ahx or Operation.Tas or Operation.Shy or Operation.Shx)
            PrepareUnstableIndexedStore();
        else if (WritesRegisterToMemory)
            PrepareWriteCycle(effectiveAddress, RegisterStoreByte(), BusCycle.WriteResult);
        else if (ModifiesMemory || BusAddress != effectiveAddress)
            PrepareReadCycle(effectiveAddress, BusCycle.ReadOperand);
        else
            ApplyReadOperand(readData);
    }

    private void PrepareMemoryAccess(ushort address)
    {
        effectiveAddress = address;
        if (WritesRegisterToMemory)
            PrepareWriteCycle(address, RegisterStoreByte(), BusCycle.WriteResult);
        else
            PrepareReadCycle(address, BusCycle.ReadOperand);
    }

    private void CompleteMemoryOperandRead(byte readData)
    {
        if (ModifiesMemory)
        {
            originalMemoryByte = readData;
            PrepareWriteCycle(effectiveAddress, originalMemoryByte, BusCycle.WriteOriginalOperand);
        }
        else
        {
            ApplyReadOperand(readData);
        }
    }

    private void PrepareBranchDisplacement(sbyte displacement)
    {
        if (BranchConditionIsTrue())
        {
            effectiveAddress = unchecked((ushort)(ProgramCounter + displacement));
            PrepareReadCycle(ProgramCounter, BusCycle.ReadBranchNextAddress);
        }
        else
        {
            PrepareOpcodeFetch();
        }
    }

    private void CompleteTakenBranchRead()
    {
        ushort tentativeTarget = WithPageOf(ProgramCounter, effectiveAddress);
        if (tentativeTarget == effectiveAddress)
            PrepareOpcodeFetchAt(effectiveAddress);
        else
            PrepareReadCycle(tentativeTarget, BusCycle.ReadBranchAcrossPage);
    }

    private void PrepareOpcodeFetch() => PrepareReadCycle(ProgramCounter, BusCycle.FetchOpcode);

    private void PrepareReadCycle(ushort address, BusCycle cycle)
    {
        BusAddress = address;
        BusRead = true;
        BusWriteData = 0;
        busCycle = cycle;
    }

    private void PrepareWriteCycle(ushort address, byte data, BusCycle cycle)
    {
        BusAddress = address;
        BusRead = false;
        BusWriteData = data;
        busCycle = cycle;
    }

    private void AdvanceProgramCounter() => ProgramCounter = unchecked((ushort)(ProgramCounter + 1));

    private static ushort JoinAddressBytes(byte low, byte high) => (ushort)((high << 8) | low);

    private static ushort WithPageOf(ushort pageSource, ushort lowAddressSource)
        => (ushort)((pageSource & 0xFF00) | (lowAddressSource & 0x00FF));

    private static ushort NextAddressWithinPage(ushort address) => WithPageOf(address, unchecked((ushort)(address + 1)));
}
