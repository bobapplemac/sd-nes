using SDNES.Cartridges;

namespace SDNES.Core.Tests.Frontend;

internal static class FrontendFixtureMachine
{
    internal static NesMachine StartDmcLevelWrites() => PowerOnWithProgram(
    [
        0xA9, 0x10, 0x8D, 0x11, 0x40, // LDA #$10, STA $4011
        0xA9, 0x20, 0x8D, 0x11, 0x40,
        0xA9, 0x30, 0x8D, 0x11, 0x40,
        0x4C, 0x0F, 0x80              // Hold the final DAC level.
    ]);

    internal static NesMachine PowerOnWithProgram(ReadOnlySpan<byte> program, int ppuStartupOffset = 0)
    {
        var prg = new byte[16_384];
        program.CopyTo(prg);
        prg[0x3FFD] = 0x80;
        var machine = new NesMachine(ppuStartupOffset);
        machine.InsertCartridge(NromCartridge.Create(NromVariant.Nrom128, NametableMirroring.Horizontal,
            prg, new byte[8_192]));
        machine.PowerOn();
        return machine;
    }
}
