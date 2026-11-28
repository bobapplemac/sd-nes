namespace SDNES.Hardware.Cpu;

[Flags]
internal enum ProcessorStatusFlag : byte
{
    Carry = 0x01,
    Zero = 0x02,
    InterruptDisable = 0x04,
    Decimal = 0x08,
    Overflow = 0x40,
    Negative = 0x80
}
