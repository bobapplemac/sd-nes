namespace SDNES.Hardware;

// Logical U3 decoder. The physical gate truth table is in MotherboardEvidence.md.
internal sealed class CpuAddressDecoder(
    AddressBus16 cpuAddress,
    Signal m2,
    Signal m2Driven,
    Signal cpuBusValid,
    Signal wramChipEnableN,
    Signal ppuChipSelectN,
    Signal cartridgeRomSelectN)
{
    public void DecodeCpuAddress()
    {
        ushort address = cpuAddress.Value;
        bool accessSelected = m2.Value && m2Driven.Value && cpuBusValid.Value;
        wramChipEnableN.Value = !accessSelected || (address & 0xE000) != 0x0000;
        ppuChipSelectN.Value = !accessSelected || (address & 0xE000) != 0x2000;
        cartridgeRomSelectN.Value = !accessSelected || (address & 0x8000) == 0;
    }
}
