using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware.Cpu;

namespace SDNES.Tests.Hardware.Cpu;

[TestClass]
public sealed class CpuDataPathTests
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(false, true)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public void ArithmeticMatchesUnsignedAndSignedReferenceForAllOperands(bool subtract, bool decimalFlag)
    {
        var core = new CpuCore();
        int retainedStatus = decimalFlag ? 0x0C : 0x04;

        for (int accumulator = 0; accumulator <= byte.MaxValue; accumulator++)
        for (int operand = 0; operand <= byte.MaxValue; operand++)
        for (int carryIn = 0; carryIn <= 1; carryIn++)
        {
            core.LoadAccumulator((byte)accumulator);
            core.RestoreStatusFromStack((byte)(retainedStatus | carryIn));

            if (subtract)
                core.SubtractWithCarry((byte)operand);
            else
                core.AddWithCarry((byte)operand);

            int borrowIn = 1 - carryIn;
            int unsignedResult = subtract ? accumulator - operand - borrowIn : accumulator + operand + carryIn;
            int signedResult = subtract
                ? ToSignedByte(accumulator) - ToSignedByte(operand) - borrowIn
                : ToSignedByte(accumulator) + ToSignedByte(operand) + carryIn;
            int result = unsignedResult & 0xFF;
            bool carryOut = subtract ? unsignedResult >= 0 : unsignedResult > 255;
            bool overflow = signedResult is < -128 or > 127;

            int expectedStatus = retainedStatus
                | (carryOut ? 0x01 : 0)
                | (result == 0 ? 0x02 : 0)
                | (overflow ? 0x40 : 0)
                | (result >= 128 ? 0x80 : 0);

            if (core.A != result || core.ProcessorStatus != expectedStatus)
            {
                string operation = subtract ? "SBC" : "ADC";
                Assert.Fail(
                    $"{operation} A=${accumulator:X2}, operand=${operand:X2}, carry={carryIn}, decimal={decimalFlag}. " +
                    $"Expected A=${result:X2}, P=${expectedStatus:X2}; " +
                    $"observed A=${core.A:X2}, P=${core.ProcessorStatus:X2}.");
            }
        }
    }

    [TestMethod]
    public void StatusStackBitsAreDerivedFromPushCause()
    {
        var core = new CpuCore();
        core.RestoreStatusFromStack(0xFF);

        Assert.AreEqual((byte)0xCF, core.ProcessorStatus);
        Assert.AreEqual((byte)0xFF, core.GetStatusForStackPush(softwarePush: true));
        Assert.AreEqual((byte)0xEF, core.GetStatusForStackPush(softwarePush: false));

        core.RestoreStatusFromStack(0x30);
        Assert.AreEqual((byte)0, core.ProcessorStatus);
    }

    [TestMethod]
    public void StackPointerTransferPreservesFlagsButTransferBackSetsNegativeAndZero()
    {
        var core = new CpuCore();
        core.LoadIndexX(0x80);
        core.RestoreStatusFromStack(0x03);
        core.TransferXToStackPointer();
        Assert.AreEqual((byte)0x80, core.StackPointer);
        Assert.AreEqual((byte)0x03, core.ProcessorStatus);

        core.LoadIndexX(0);
        core.TransferStackPointerToX();
        Assert.AreEqual((byte)0x80, core.X);
        Assert.AreEqual((byte)0x81, core.ProcessorStatus);
    }

    [TestMethod]
    public void BitTestAndCompareWriteOnlyTheirDefinedFlags()
    {
        var core = new CpuCore();
        core.LoadAccumulator(0x01);
        core.RestoreStatusFromStack(0x09);
        core.TestAccumulatorBits(0xC0);
        Assert.AreEqual((byte)0x01, core.A);
        Assert.AreEqual((byte)0xCB, core.ProcessorStatus);

        core.CompareRegister(core.A, 0x02);
        Assert.AreEqual((byte)0x01, core.A);
        Assert.AreEqual((byte)0xC8, core.ProcessorStatus);
    }

    [TestMethod]
    public void ShiftsAndRotatesUseTheOutgoingAndIncomingCarryBits()
    {
        var core = new CpuCore();
        Assert.AreEqual((byte)0x02, core.ShiftLeft(0x81));
        Assert.AreEqual((byte)0x01, core.ProcessorStatus);
        Assert.AreEqual((byte)0x01, core.RotateLeftThroughCarry(0x80));
        Assert.AreEqual((byte)0x01, core.ProcessorStatus);
        Assert.AreEqual((byte)0x80, core.RotateRightThroughCarry(0x01));
        Assert.AreEqual((byte)0x81, core.ProcessorStatus);
        Assert.AreEqual((byte)0x00, core.ShiftRight(0x01));
        Assert.AreEqual((byte)0x03, core.ProcessorStatus);
    }

    [TestMethod]
    public void IndexIncrementsAndDecrementsWrapWithoutChangingCarry()
    {
        var core = new CpuCore();
        core.LoadIndexY(0xFF);
        core.SetStatusFlag(ProcessorStatusFlag.Carry, true);

        core.IncrementIndexY();
        Assert.AreEqual((byte)0, core.Y);
        Assert.AreEqual((byte)0x03, core.ProcessorStatus);
        core.DecrementIndexY();
        Assert.AreEqual((byte)0xFF, core.Y);
        Assert.AreEqual((byte)0x81, core.ProcessorStatus);
    }

    private static int ToSignedByte(int value) => value < 128 ? value : value - 256;
}
