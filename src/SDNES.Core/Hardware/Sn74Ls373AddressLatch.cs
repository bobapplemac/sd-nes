namespace SDNES.Hardware;

// The motherboard enables U2's outputs throughout powered operation.
internal sealed class Sn74Ls373AddressLatch(
    DataBus8 addressData,
    Signal latchEnable,
    AddressBus16 lowAddress)
{
    public void LatchLowAddress()
    {
        if (!latchEnable.Value)
            return;

        if (addressData.KnownMask != byte.MaxValue)
            throw new InvalidOperationException(
                $"PPU low address has undefined bits (known mask ${addressData.KnownMask:X2}).");

        // While ALE is high, the last settled AD value propagates to A0–A7.
        lowAddress.Value = addressData.Value;
    }
}
