using SDNES.Observation;

namespace SDNES.Presentation;

public readonly record struct SignalIndicator(int BitIndex, bool? High, bool? Driven, bool Contended);

public sealed record DigitalReadout(
    SignalDescription Signal,
    string? HexadecimalValue,
    IReadOnlyList<SignalIndicator> Indicators)
{
    public static DigitalReadout FromSignal(SignalDescription signal, SignalReading? reading)
    {
        ArgumentNullException.ThrowIfNull(signal);
        if (signal.Width is < 1 or > 32)
            throw new ArgumentOutOfRangeException(nameof(signal), "Signal width must be between 1 and 32 bits.");

        var indicators = new SignalIndicator[signal.Width];
        for (int index = 0; index < indicators.Length; index++)
        {
            int bitIndex = signal.Width - 1 - index;
            uint bitMask = 1U << bitIndex;
            bool? high = null;
            bool? driven = null;
            bool contended = false;
            if (reading is SignalReading sample)
            {
                if ((sample.KnownMask & bitMask) != 0)
                    high = (sample.Value & bitMask) != 0;
                // An internal register has a value and no external drive state.
                if (signal.Kind != SignalKind.RegisterOrCounter)
                    driven = (sample.DrivenMask & bitMask) != 0;
                contended = (sample.ConflictMask & bitMask) != 0;
            }

            indicators[index] = new SignalIndicator(bitIndex, high, driven, contended);
        }

        string? hex = reading is SignalReading value ? FormatHexadecimal(signal.Width, value) : null;
        return new DigitalReadout(signal, hex, Array.AsReadOnly(indicators));
    }

    private static string FormatHexadecimal(int width, SignalReading reading)
    {
        const string HexDigits = "0123456789ABCDEF";
        uint widthMask = width == 32 ? uint.MaxValue : (1U << width) - 1;
        uint value = reading.Value & widthMask;
        var digits = new char[(width + 3) / 4];
        for (int index = 0; index < digits.Length; index++)
        {
            int shift = (digits.Length - 1 - index) * 4;
            uint nibbleMask = (0xFU << shift) & widthMask;
            digits[index] = (reading.KnownMask & nibbleMask) == nibbleMask
                ? HexDigits[(int)((value >> shift) & 0xF)]
                : '?';
        }

        return new string(digits);
    }
}
