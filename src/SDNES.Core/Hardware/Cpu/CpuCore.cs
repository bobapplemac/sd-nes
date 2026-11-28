namespace SDNES.Hardware.Cpu;

// The 6502-compatible core inside the RP2A03G owns registers and the binary data path.
internal sealed partial class CpuCore
{
    private const byte StackBreakBit = 0x10;
    private const byte StackAlwaysSetBit = 0x20;
    private const byte StoredStatusMask = 0xCF;

    public byte A { get; private set; }
    public byte X { get; private set; }
    public byte Y { get; private set; }
    public byte StackPointer { get; private set; }
    public ushort ProgramCounter { get; private set; }
    public byte ProcessorStatus { get; private set; }

    public bool IsStatusFlagSet(ProcessorStatusFlag flag)
    {
        return (ProcessorStatus & (byte)flag) != 0;
    }

    public void SetStatusFlag(ProcessorStatusFlag flag, bool set)
    {
        byte flagMask = (byte)((byte)flag & StoredStatusMask);
        ProcessorStatus = set
            ? (byte)(ProcessorStatus | flagMask)
            : (byte)(ProcessorStatus & ~flagMask);
    }

    public byte GetStatusForStackPush(bool softwarePush)
    {
        return (byte)(ProcessorStatus | StackAlwaysSetBit | (softwarePush ? StackBreakBit : 0));
    }

    public void RestoreStatusFromStack(byte stackByte)
    {
        ProcessorStatus = (byte)(stackByte & StoredStatusMask);
    }

    public void LoadAccumulator(byte value)
    {
        A = value;
        SetNegativeAndZero(A);
    }

    public void LoadIndexX(byte value)
    {
        X = value;
        SetNegativeAndZero(X);
    }

    public void LoadIndexY(byte value)
    {
        Y = value;
        SetNegativeAndZero(Y);
    }

    public void TransferAccumulatorToX() => LoadIndexX(A);
    public void TransferAccumulatorToY() => LoadIndexY(A);
    public void TransferXToAccumulator() => LoadAccumulator(X);
    public void TransferYToAccumulator() => LoadAccumulator(Y);
    public void TransferStackPointerToX() => LoadIndexX(StackPointer);
    public void TransferXToStackPointer() => StackPointer = X;

    public void IncrementIndexX() => X = IncrementByte(X);
    public void IncrementIndexY() => Y = IncrementByte(Y);
    public void DecrementIndexX() => X = DecrementByte(X);
    public void DecrementIndexY() => Y = DecrementByte(Y);

    public void AddWithCarry(byte operand)
    {
        AddBinary(operand);
    }

    public void SubtractWithCarry(byte operand)
    {
        // SBC adds the one's complement with carry. The outgoing carry means no borrow.
        AddBinary((byte)(operand ^ byte.MaxValue));
    }

    public void AndAccumulator(byte operand) => LoadAccumulator((byte)(A & operand));
    public void OrAccumulator(byte operand) => LoadAccumulator((byte)(A | operand));
    public void ExclusiveOrAccumulator(byte operand) => LoadAccumulator((byte)(A ^ operand));

    public void TestAccumulatorBits(byte operand)
    {
        SetStatusFlag(ProcessorStatusFlag.Negative, (operand & 0x80) != 0);
        SetStatusFlag(ProcessorStatusFlag.Overflow, (operand & 0x40) != 0);
        SetStatusFlag(ProcessorStatusFlag.Zero, (operand & A) == 0);
    }

    public void CompareRegister(byte registerValue, byte operand)
    {
        SetStatusFlag(ProcessorStatusFlag.Carry, registerValue >= operand);
        SetNegativeAndZero(unchecked((byte)(registerValue - operand)));
    }

    public byte ShiftLeft(byte value)
    {
        SetStatusFlag(ProcessorStatusFlag.Carry, (value & 0x80) != 0);
        byte result = unchecked((byte)(value << 1));
        SetNegativeAndZero(result);
        return result;
    }

    public byte ShiftRight(byte value)
    {
        SetStatusFlag(ProcessorStatusFlag.Carry, (value & 1) != 0);
        byte result = (byte)(value >> 1);
        SetNegativeAndZero(result);
        return result;
    }

    public byte RotateLeftThroughCarry(byte value)
    {
        int incomingCarry = IsStatusFlagSet(ProcessorStatusFlag.Carry) ? 1 : 0;
        SetStatusFlag(ProcessorStatusFlag.Carry, (value & 0x80) != 0);
        byte result = unchecked((byte)((value << 1) | incomingCarry));
        SetNegativeAndZero(result);
        return result;
    }

    public byte RotateRightThroughCarry(byte value)
    {
        int incomingHighBit = IsStatusFlagSet(ProcessorStatusFlag.Carry) ? 0x80 : 0;
        SetStatusFlag(ProcessorStatusFlag.Carry, (value & 1) != 0);
        byte result = (byte)((value >> 1) | incomingHighBit);
        SetNegativeAndZero(result);
        return result;
    }

    public byte IncrementByte(byte value)
    {
        byte result = unchecked((byte)(value + 1));
        SetNegativeAndZero(result);
        return result;
    }

    public byte DecrementByte(byte value)
    {
        byte result = unchecked((byte)(value - 1));
        SetNegativeAndZero(result);
        return result;
    }

    private void AddBinary(byte operand)
    {
        // The RP2A03G stores D but has no decimal correction in the ALU.
        int carryIn = IsStatusFlagSet(ProcessorStatusFlag.Carry) ? 1 : 0;
        int sum = A + operand + carryIn;
        byte result = unchecked((byte)sum);
        bool signedOverflow = ((A ^ result) & (operand ^ result) & 0x80) != 0;
        SetStatusFlag(ProcessorStatusFlag.Carry, sum > byte.MaxValue);
        SetStatusFlag(ProcessorStatusFlag.Overflow, signedOverflow);
        LoadAccumulator(result);
    }

    private void SetNegativeAndZero(byte result)
    {
        SetStatusFlag(ProcessorStatusFlag.Negative, (result & 0x80) != 0);
        SetStatusFlag(ProcessorStatusFlag.Zero, result == 0);
    }
}
