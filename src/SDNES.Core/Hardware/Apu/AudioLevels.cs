namespace SDNES.Hardware.Apu;

internal readonly record struct AudioLevels(byte Pulse1, byte Pulse2, byte Triangle, byte Noise, byte Dmc);
