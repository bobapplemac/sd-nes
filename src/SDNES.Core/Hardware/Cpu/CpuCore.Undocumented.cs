namespace SDNES.Hardware.Cpu;

internal sealed partial class CpuCore
{
    // These two opcodes have analog-sensitive bits. The canonical NES fixture
    // uses one fixed value for both, as documented in CpuCorePlan.md.
    private const byte UnstableImmediateMask = 0xEE;

    private static (Operation Operation, AddressingMode Addressing) DecodeUndocumentedOpcode(byte opcode)
    {
        switch (opcode)
        {
            case 0x02 or 0x12 or 0x22 or 0x32 or 0x42 or 0x52 or 0x62 or 0x72 or 0x92 or 0xB2 or 0xD2 or 0xF2:
                return (Operation.Jam, AddressingMode.Implied);
            case 0x1A or 0x3A or 0x5A or 0x7A or 0xDA or 0xFA:
                return (Operation.Nop, AddressingMode.Implied);
            case 0x80 or 0x82 or 0x89 or 0xC2 or 0xE2:
                return (Operation.Nop, AddressingMode.Immediate);
            case 0x04 or 0x44 or 0x64:
                return (Operation.Nop, AddressingMode.ZeroPage);
            case 0x14 or 0x34 or 0x54 or 0x74 or 0xD4 or 0xF4:
                return (Operation.Nop, AddressingMode.ZeroPageX);
            case 0x0C:
                return (Operation.Nop, AddressingMode.Absolute);
            case 0x1C or 0x3C or 0x5C or 0x7C or 0xDC or 0xFC:
                return (Operation.Nop, AddressingMode.AbsoluteX);

            case 0x0B or 0x2B: return (Operation.Anc, AddressingMode.Immediate);
            case 0x4B: return (Operation.Alr, AddressingMode.Immediate);
            case 0x6B: return (Operation.Arr, AddressingMode.Immediate);
            case 0x8B: return (Operation.Ane, AddressingMode.Immediate);
            case 0xAB: return (Operation.Lxa, AddressingMode.Immediate);
            case 0xCB: return (Operation.Axs, AddressingMode.Immediate);
            case 0xEB: return (Operation.Sbc, AddressingMode.Immediate);
            case 0x93: return (Operation.Ahx, AddressingMode.IndirectIndexedY);
            case 0x9F: return (Operation.Ahx, AddressingMode.AbsoluteY);
            case 0x9B: return (Operation.Tas, AddressingMode.AbsoluteY);
            case 0x9C: return (Operation.Shy, AddressingMode.AbsoluteX);
            case 0x9E: return (Operation.Shx, AddressingMode.AbsoluteY);
            case 0x97: return (Operation.Sax, AddressingMode.ZeroPageY);
            case 0xB7: return (Operation.Lax, AddressingMode.ZeroPageY);
            case 0xBB: return (Operation.Las, AddressingMode.AbsoluteY);
            case 0xBF: return (Operation.Lax, AddressingMode.AbsoluteY);
        }

        // The remaining cc=11 operations use the same operand-address encoding
        // as cc=01, with read-modify-write operations in six of the eight rows.
        if ((opcode & 3) != 3)
            throw new InvalidOperationException($"Opcode ${opcode:X2} has no decode path.");

        Operation groupOperation = (opcode >> 5) switch
        {
            0 => Operation.Slo,
            1 => Operation.Rla,
            2 => Operation.Sre,
            3 => Operation.Rra,
            4 => Operation.Sax,
            5 => Operation.Lax,
            6 => Operation.Dcp,
            _ => Operation.Isc
        };

        AddressingMode groupAddressing = ((opcode >> 2) & 7) switch
        {
            0 => AddressingMode.IndexedIndirectX,
            1 => AddressingMode.ZeroPage,
            3 => AddressingMode.Absolute,
            4 => AddressingMode.IndirectIndexedY,
            5 => AddressingMode.ZeroPageX,
            6 => AddressingMode.AbsoluteY,
            7 => AddressingMode.AbsoluteX,
            _ => throw new InvalidOperationException($"Opcode ${opcode:X2} has no undocumented address path.")
        };

        return (groupOperation, groupAddressing);
    }

    private void ApplyUndocumentedReadOperation(byte operand)
    {
        switch (operation)
        {
            case Operation.Lax:
                LoadAccumulatorAndIndexX(operand);
                break;
            case Operation.Las:
                StackPointer &= operand;
                LoadAccumulatorAndIndexX(StackPointer);
                break;
            case Operation.Anc:
                AndAccumulator(operand);
                SetStatusFlag(ProcessorStatusFlag.Carry, IsStatusFlagSet(ProcessorStatusFlag.Negative));
                break;
            case Operation.Alr:
                A = ShiftRight((byte)(A & operand));
                break;
            case Operation.Arr:
                A = RotateRightThroughCarry((byte)(A & operand));
                // ARR replaces the rotate carry and uses adjacent result bits for V.
                bool bit6 = (A & 0x40) != 0;
                bool bit5 = (A & 0x20) != 0;
                SetStatusFlag(ProcessorStatusFlag.Carry, bit6);
                SetStatusFlag(ProcessorStatusFlag.Overflow, bit6 != bit5);
                break;
            case Operation.Ane:
                LoadAccumulator((byte)((A | UnstableImmediateMask) & X & operand));
                break;
            case Operation.Lxa:
                LoadAccumulatorAndIndexX((byte)((A | UnstableImmediateMask) & operand));
                break;
            case Operation.Axs:
                int difference = (A & X) - operand;
                SetStatusFlag(ProcessorStatusFlag.Carry, difference >= 0);
                LoadIndexX(unchecked((byte)difference));
                break;
            default:
                throw new InvalidOperationException($"{operation} has no undocumented operand path.");
        }
    }

    private void LoadAccumulatorAndIndexX(byte value)
    {
        X = value;
        LoadAccumulator(value);
    }

    private byte ModifyOperandWithUndocumentedOperation(byte operand)
    {
        byte modified;
        switch (operation)
        {
            case Operation.Slo:
                modified = ShiftLeft(operand);
                OrAccumulator(modified);
                return modified;
            case Operation.Rla:
                modified = RotateLeftThroughCarry(operand);
                AndAccumulator(modified);
                return modified;
            case Operation.Sre:
                modified = ShiftRight(operand);
                ExclusiveOrAccumulator(modified);
                return modified;
            case Operation.Rra:
                modified = RotateRightThroughCarry(operand);
                AddWithCarry(modified);
                return modified;
            case Operation.Dcp:
                modified = DecrementByte(operand);
                CompareRegister(A, modified);
                return modified;
            case Operation.Isc:
                modified = IncrementByte(operand);
                SubtractWithCarry(modified);
                return modified;
            default:
                throw new InvalidOperationException($"{operation} has no undocumented modify path.");
        }
    }

    private void PrepareUnstableIndexedStore()
    {
        byte source = operation switch
        {
            Operation.Shx => X,
            Operation.Shy => Y,
            _ => (byte)(A & X)
        };
        if (operation == Operation.Tas)
            StackPointer = source;

        // The tentative read exposes the original page even on a crossing.
        byte incrementedBasePage = unchecked((byte)((BusAddress >> 8) + 1));
        byte maskedSource = (byte)(source & incrementedBasePage);
        ushort writeAddress = effectiveAddress;
        if (BusAddress != effectiveAddress)
            writeAddress = WithPageOf((ushort)(maskedSource << 8), effectiveAddress);

        byte writeData = tentativeIndexedReadHeld ? source : maskedSource;
        PrepareWriteCycle(writeAddress, writeData, BusCycle.WriteResult);
    }
}
