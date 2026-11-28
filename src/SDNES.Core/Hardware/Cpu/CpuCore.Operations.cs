namespace SDNES.Hardware.Cpu;

internal sealed partial class CpuCore
{
    private void ApplyReadOperand(byte operand)
    {
        switch (operation)
        {
            case Operation.Adc: AddWithCarry(operand); break;
            case Operation.And: AndAccumulator(operand); break;
            case Operation.Bit: TestAccumulatorBits(operand); break;
            case Operation.Cmp: CompareRegister(A, operand); break;
            case Operation.Cpx: CompareRegister(X, operand); break;
            case Operation.Cpy: CompareRegister(Y, operand); break;
            case Operation.Eor: ExclusiveOrAccumulator(operand); break;
            case Operation.Lda: LoadAccumulator(operand); break;
            case Operation.Ldx: LoadIndexX(operand); break;
            case Operation.Ldy: LoadIndexY(operand); break;
            case Operation.Nop: break;
            case Operation.Ora: OrAccumulator(operand); break;
            case Operation.Sbc: SubtractWithCarry(operand); break;
            default: ApplyUndocumentedReadOperation(operand); break;
        }

        PrepareOpcodeFetch();
    }

    private byte RegisterStoreByte() => operation switch
    {
        Operation.Sta => A,
        Operation.Stx => X,
        Operation.Sty => Y,
        Operation.Sax => (byte)(A & X),
        _ => throw new InvalidOperationException($"{operation} is not a register store.")
    };

    private byte ModifyOperandByte(byte operand) => operation switch
    {
        Operation.Asl => ShiftLeft(operand),
        Operation.Dec => DecrementByte(operand),
        Operation.Inc => IncrementByte(operand),
        Operation.Lsr => ShiftRight(operand),
        Operation.Rol => RotateLeftThroughCarry(operand),
        Operation.Ror => RotateRightThroughCarry(operand),
        _ => ModifyOperandWithUndocumentedOperation(operand)
    };

    private bool BranchConditionIsTrue() => operation switch
    {
        Operation.Bcc => !IsStatusFlagSet(ProcessorStatusFlag.Carry),
        Operation.Bcs => IsStatusFlagSet(ProcessorStatusFlag.Carry),
        Operation.Beq => IsStatusFlagSet(ProcessorStatusFlag.Zero),
        Operation.Bmi => IsStatusFlagSet(ProcessorStatusFlag.Negative),
        Operation.Bne => !IsStatusFlagSet(ProcessorStatusFlag.Zero),
        Operation.Bpl => !IsStatusFlagSet(ProcessorStatusFlag.Negative),
        Operation.Bvc => !IsStatusFlagSet(ProcessorStatusFlag.Overflow),
        Operation.Bvs => IsStatusFlagSet(ProcessorStatusFlag.Overflow),
        _ => throw new InvalidOperationException($"{operation} is not a branch.")
    };

    private void CompleteImpliedRead()
    {
        if (addressingMode == AddressingMode.Accumulator)
        {
            A = ModifyOperandByte(A);
            PrepareOpcodeFetch();
            return;
        }

        switch (operation)
        {
            case Operation.Brk:
                AdvanceProgramCounter(); // BRK skips the padding byte in its return address.
                interruptEntryFromBrk = true;
                PrepareInterruptReturnHigh();
                return;
            case Operation.Pha:
                PrepareWriteCycle(StackAddress, A, BusCycle.PushRegister);
                return;
            case Operation.Php:
                PrepareWriteCycle(StackAddress, GetStatusForStackPush(softwarePush: true), BusCycle.PushRegister);
                return;
            case Operation.Pla:
            case Operation.Plp:
            case Operation.Rti:
            case Operation.Rts:
                PrepareReadCycle(StackAddress, BusCycle.ReadStackBeforePull);
                return;
            case Operation.Clc: SetStatusFlag(ProcessorStatusFlag.Carry, false); break;
            case Operation.Cld: SetStatusFlag(ProcessorStatusFlag.Decimal, false); break;
            case Operation.Cli: SetStatusFlag(ProcessorStatusFlag.InterruptDisable, false); break;
            case Operation.Clv: SetStatusFlag(ProcessorStatusFlag.Overflow, false); break;
            case Operation.Dex: DecrementIndexX(); break;
            case Operation.Dey: DecrementIndexY(); break;
            case Operation.Inx: IncrementIndexX(); break;
            case Operation.Iny: IncrementIndexY(); break;
            case Operation.Nop: break;
            case Operation.Sec: SetStatusFlag(ProcessorStatusFlag.Carry, true); break;
            case Operation.Sed: SetStatusFlag(ProcessorStatusFlag.Decimal, true); break;
            case Operation.Sei: SetStatusFlag(ProcessorStatusFlag.InterruptDisable, true); break;
            case Operation.Tax: TransferAccumulatorToX(); break;
            case Operation.Tay: TransferAccumulatorToY(); break;
            case Operation.Tsx: TransferStackPointerToX(); break;
            case Operation.Txa: TransferXToAccumulator(); break;
            case Operation.Txs: TransferXToStackPointer(); break;
            case Operation.Tya: TransferYToAccumulator(); break;
            default: throw new InvalidOperationException($"{operation} has no implied path.");
        }

        PrepareOpcodeFetch();
    }
}
