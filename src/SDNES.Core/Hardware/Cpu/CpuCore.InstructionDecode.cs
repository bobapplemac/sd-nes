namespace SDNES.Hardware.Cpu;

internal sealed partial class CpuCore
{
    private enum Operation
    {
        Adc, And, Asl, Bcc, Bcs, Beq, Bit, Bmi, Bne, Bpl, Brk, Bvc, Bvs,
        Clc, Cld, Cli, Clv, Cmp, Cpx, Cpy, Dec, Dex, Dey, Eor, Inc, Inx, Iny,
        Jmp, Jsr, Lda, Ldx, Ldy, Lsr, Nop, Ora, Pha, Php, Pla, Plp, Rol, Ror,
        Rti, Rts, Sbc, Sec, Sed, Sei, Sta, Stx, Sty, Tax, Tay, Tsx, Txa, Txs, Tya,
        Jam, Slo, Rla, Sre, Rra, Sax, Lax, Dcp, Isc, Anc, Alr, Arr, Ane, Lxa,
        Axs, Ahx, Tas, Shy, Shx, Las
    }

    private enum AddressingMode
    {
        Implied, Accumulator, Immediate, Relative,
        ZeroPage, ZeroPageX, ZeroPageY, Absolute, AbsoluteX, AbsoluteY,
        Indirect, IndexedIndirectX, IndirectIndexedY
    }

    private static (Operation Operation, AddressingMode Addressing) DecodeOpcode(byte opcode)
    {
        // The cc=01 group encodes the operation in aaa and the address path in bbb.
        // The STA immediate slot is undocumented and has its own decode.
        if ((opcode & 3) == 1 && opcode != 0x89)
        {
            Operation operation = (opcode >> 5) switch
            {
                0 => Operation.Ora,
                1 => Operation.And,
                2 => Operation.Eor,
                3 => Operation.Adc,
                4 => Operation.Sta,
                5 => Operation.Lda,
                6 => Operation.Cmp,
                _ => Operation.Sbc
            };

            AddressingMode addressing = ((opcode >> 2) & 7) switch
            {
                0 => AddressingMode.IndexedIndirectX,
                1 => AddressingMode.ZeroPage,
                2 => AddressingMode.Immediate,
                3 => AddressingMode.Absolute,
                4 => AddressingMode.IndirectIndexedY,
                5 => AddressingMode.ZeroPageX,
                6 => AddressingMode.AbsoluteY,
                _ => AddressingMode.AbsoluteX
            };

            return (operation, addressing);
        }

        return opcode switch
        {
            0x06 => (Operation.Asl, AddressingMode.ZeroPage),
            0x0A => (Operation.Asl, AddressingMode.Accumulator),
            0x0E => (Operation.Asl, AddressingMode.Absolute),
            0x16 => (Operation.Asl, AddressingMode.ZeroPageX),
            0x1E => (Operation.Asl, AddressingMode.AbsoluteX),
            0x26 => (Operation.Rol, AddressingMode.ZeroPage),
            0x2A => (Operation.Rol, AddressingMode.Accumulator),
            0x2E => (Operation.Rol, AddressingMode.Absolute),
            0x36 => (Operation.Rol, AddressingMode.ZeroPageX),
            0x3E => (Operation.Rol, AddressingMode.AbsoluteX),
            0x46 => (Operation.Lsr, AddressingMode.ZeroPage),
            0x4A => (Operation.Lsr, AddressingMode.Accumulator),
            0x4E => (Operation.Lsr, AddressingMode.Absolute),
            0x56 => (Operation.Lsr, AddressingMode.ZeroPageX),
            0x5E => (Operation.Lsr, AddressingMode.AbsoluteX),
            0x66 => (Operation.Ror, AddressingMode.ZeroPage),
            0x6A => (Operation.Ror, AddressingMode.Accumulator),
            0x6E => (Operation.Ror, AddressingMode.Absolute),
            0x76 => (Operation.Ror, AddressingMode.ZeroPageX),
            0x7E => (Operation.Ror, AddressingMode.AbsoluteX),
            0xC6 => (Operation.Dec, AddressingMode.ZeroPage),
            0xCE => (Operation.Dec, AddressingMode.Absolute),
            0xD6 => (Operation.Dec, AddressingMode.ZeroPageX),
            0xDE => (Operation.Dec, AddressingMode.AbsoluteX),
            0xE6 => (Operation.Inc, AddressingMode.ZeroPage),
            0xEE => (Operation.Inc, AddressingMode.Absolute),
            0xF6 => (Operation.Inc, AddressingMode.ZeroPageX),
            0xFE => (Operation.Inc, AddressingMode.AbsoluteX),

            0x84 => (Operation.Sty, AddressingMode.ZeroPage),
            0x8C => (Operation.Sty, AddressingMode.Absolute),
            0x94 => (Operation.Sty, AddressingMode.ZeroPageX),
            0x86 => (Operation.Stx, AddressingMode.ZeroPage),
            0x8E => (Operation.Stx, AddressingMode.Absolute),
            0x96 => (Operation.Stx, AddressingMode.ZeroPageY),
            0xA0 => (Operation.Ldy, AddressingMode.Immediate),
            0xA4 => (Operation.Ldy, AddressingMode.ZeroPage),
            0xAC => (Operation.Ldy, AddressingMode.Absolute),
            0xB4 => (Operation.Ldy, AddressingMode.ZeroPageX),
            0xBC => (Operation.Ldy, AddressingMode.AbsoluteX),
            0xA2 => (Operation.Ldx, AddressingMode.Immediate),
            0xA6 => (Operation.Ldx, AddressingMode.ZeroPage),
            0xAE => (Operation.Ldx, AddressingMode.Absolute),
            0xB6 => (Operation.Ldx, AddressingMode.ZeroPageY),
            0xBE => (Operation.Ldx, AddressingMode.AbsoluteY),
            0xC0 => (Operation.Cpy, AddressingMode.Immediate),
            0xC4 => (Operation.Cpy, AddressingMode.ZeroPage),
            0xCC => (Operation.Cpy, AddressingMode.Absolute),
            0xE0 => (Operation.Cpx, AddressingMode.Immediate),
            0xE4 => (Operation.Cpx, AddressingMode.ZeroPage),
            0xEC => (Operation.Cpx, AddressingMode.Absolute),
            0x24 => (Operation.Bit, AddressingMode.ZeroPage),
            0x2C => (Operation.Bit, AddressingMode.Absolute),

            0x10 => (Operation.Bpl, AddressingMode.Relative),
            0x30 => (Operation.Bmi, AddressingMode.Relative),
            0x50 => (Operation.Bvc, AddressingMode.Relative),
            0x70 => (Operation.Bvs, AddressingMode.Relative),
            0x90 => (Operation.Bcc, AddressingMode.Relative),
            0xB0 => (Operation.Bcs, AddressingMode.Relative),
            0xD0 => (Operation.Bne, AddressingMode.Relative),
            0xF0 => (Operation.Beq, AddressingMode.Relative),
            0x4C => (Operation.Jmp, AddressingMode.Absolute),
            0x6C => (Operation.Jmp, AddressingMode.Indirect),
            0x20 => (Operation.Jsr, AddressingMode.Absolute),
            0x60 => (Operation.Rts, AddressingMode.Implied),
            0x40 => (Operation.Rti, AddressingMode.Implied),
            0x00 => (Operation.Brk, AddressingMode.Implied),
            0x08 => (Operation.Php, AddressingMode.Implied),
            0x28 => (Operation.Plp, AddressingMode.Implied),
            0x48 => (Operation.Pha, AddressingMode.Implied),
            0x68 => (Operation.Pla, AddressingMode.Implied),

            0x18 => (Operation.Clc, AddressingMode.Implied),
            0x38 => (Operation.Sec, AddressingMode.Implied),
            0x58 => (Operation.Cli, AddressingMode.Implied),
            0x78 => (Operation.Sei, AddressingMode.Implied),
            0xB8 => (Operation.Clv, AddressingMode.Implied),
            0xD8 => (Operation.Cld, AddressingMode.Implied),
            0xF8 => (Operation.Sed, AddressingMode.Implied),
            0x8A => (Operation.Txa, AddressingMode.Implied),
            0x98 => (Operation.Tya, AddressingMode.Implied),
            0x9A => (Operation.Txs, AddressingMode.Implied),
            0xA8 => (Operation.Tay, AddressingMode.Implied),
            0xAA => (Operation.Tax, AddressingMode.Implied),
            0xBA => (Operation.Tsx, AddressingMode.Implied),
            0x88 => (Operation.Dey, AddressingMode.Implied),
            0xC8 => (Operation.Iny, AddressingMode.Implied),
            0xCA => (Operation.Dex, AddressingMode.Implied),
            0xE8 => (Operation.Inx, AddressingMode.Implied),
            0xEA => (Operation.Nop, AddressingMode.Implied),
            _ => DecodeUndocumentedOpcode(opcode)
        };
    }

    private bool WritesRegisterToMemory => operation is Operation.Sta or Operation.Stx or Operation.Sty
        or Operation.Sax or Operation.Ahx or Operation.Tas or Operation.Shy or Operation.Shx;

    private bool ModifiesMemory => operation is Operation.Asl or Operation.Rol or Operation.Lsr
        or Operation.Ror or Operation.Dec or Operation.Inc or Operation.Slo or Operation.Rla
        or Operation.Sre or Operation.Rra or Operation.Dcp or Operation.Isc;
}
