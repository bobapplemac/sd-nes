using Microsoft.VisualStudio.TestTools.UnitTesting;
using SDNES.Hardware.Cpu;

namespace SDNES.Tests.Hardware.Cpu;

[TestClass]
public sealed partial class CpuBusCycleTests
{
    // Official opcode cycle counts with zero indices and P=0. These counts
    // include the extra read of taken on-page branches.
    private const string OfficialOpcodeCycles = """
        007 016 053 065 083 092 0A2 0D4 0E6
        103 115 154 166 182 194 1D4 1E7
        206 216 243 253 265 284 292 2A2 2C4 2D4 2E6
        302 315 354 366 382 394 3D4 3E7
        406 416 453 465 483 492 4A2 4C3 4D4 4E6
        503 515 554 566 582 594 5D4 5E7
        606 616 653 665 684 692 6A2 6C5 6D4 6E6
        702 715 754 766 782 794 7D4 7E7
        816 843 853 863 882 8A2 8C4 8D4 8E4
        903 916 944 954 964 982 995 9A2 9D5
        A02 A16 A22 A43 A53 A63 A82 A92 AA2 AC4 AD4 AE4
        B02 B15 B44 B54 B64 B82 B94 BA2 BC4 BD4 BE4
        C02 C16 C43 C53 C65 C82 C92 CA2 CC4 CD4 CE6
        D03 D15 D54 D66 D82 D94 DD4 DE7
        E02 E16 E43 E53 E65 E82 E92 EA2 EC4 ED4 EE6
        F02 F15 F54 F66 F82 F94 FD4 FE7
        """;

    [TestMethod]
    public void EveryOfficialOpcodeUsesItsUncrossedCycleCount()
    {
        string[] entries = OfficialOpcodeCycles.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        Assert.HasCount(151, entries);
        Assert.HasCount(151, entries.Select(entry => entry[..2]).Distinct().ToArray());

        foreach (string entry in entries)
        {
            byte opcode = Convert.ToByte(entry[..2], 16);
            int expectedCycles = entry[2] - '0';
            var fixture = new CpuBusFixture(0x8000, opcode, 0x02, 0x20);
            fixture.RunInstruction();

            Assert.HasCount(expectedCycles, fixture.Cycles, $"Opcode ${opcode:X2}");
            Assert.AreEqual(opcode, fixture.Core.InstructionRegister);
        }
    }

    [TestMethod]
    public void IndexedReadExposesTentativePageAndConsumesCorrectedByte()
    {
        var fixture = new CpuBusFixture(0x8000, 0xBD, 0xFF, 0x12);
        fixture.Core.LoadIndexX(1);
        fixture.Memory[0x1200] = 0x19;
        fixture.Memory[0x1300] = 0xA5;

        fixture.RunInstruction();

        Assert.AreEqual((byte)0xA5, fixture.Core.A);
        fixture.ExpectAddresses(0x8000, 0x8001, 0x8002, 0x1200, 0x1300);
    }

    [TestMethod]
    public void IndexedStoreExposesDummyReadEvenWithoutPageCarry()
    {
        var fixture = new CpuBusFixture(0x8000, 0x9D, 0x34, 0x12);
        fixture.Core.LoadIndexX(1);
        fixture.Core.LoadAccumulator(0xC7);
        fixture.Memory[0x1235] = 0x96;

        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8000, 0x8001, 0x8002, 0x1235, 0x1235);
        Assert.AreEqual(new BusTransfer(0x1235, true, 0x96), fixture.Cycles[3]);
        Assert.AreEqual(new BusTransfer(0x1235, false, 0xC7), fixture.Cycles[4]);
    }

    [TestMethod]
    public void IndexedIndirectReadWrapsPointerAddressWithinZeroPage()
    {
        var fixture = new CpuBusFixture(0x8000, 0xA1, 0xFE);
        fixture.Core.LoadIndexX(1);
        fixture.Memory[0x00FF] = 0x10;
        fixture.Memory[0x0000] = 0x23;
        fixture.Memory[0x2310] = 0xC5;

        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8000, 0x8001, 0x00FE, 0x00FF, 0x0000, 0x2310);
        Assert.AreEqual((byte)0xC5, fixture.Core.A);
    }

    [TestMethod]
    public void IndirectIndexedReadWrapsPointerAndCorrectsIndexedPage()
    {
        var fixture = new CpuBusFixture(0x8000, 0xB1, 0xFF);
        fixture.Core.LoadIndexY(1);
        fixture.Memory[0x00FF] = 0xFF;
        fixture.Memory[0x0000] = 0x25;
        fixture.Memory[0x2600] = 0x82;

        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8000, 0x8001, 0x00FF, 0x0000, 0x2500, 0x2600);
        Assert.AreEqual((byte)0x82, fixture.Core.A);
    }

    [TestMethod]
    public void IndirectJumpReadsHighByteFromThePointersPage()
    {
        var fixture = new CpuBusFixture(0x8000, 0x6C, 0xFF, 0x12);
        fixture.Memory[0x12FF] = 0x34;
        fixture.Memory[0x1200] = 0xC0;
        fixture.Memory[0x1300] = 0xA5;

        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8000, 0x8001, 0x8002, 0x12FF, 0x1200);
        Assert.AreEqual((ushort)0xC034, fixture.Core.BusAddress);
    }

    [TestMethod]
    public void MemoryReadModifyWriteDrivesOriginalBeforeModifiedByte()
    {
        var fixture = new CpuBusFixture(0x8000, 0x06, 0x10);
        fixture.Memory[0x0010] = 0x81;

        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8000, 0x8001, 0x0010, 0x0010, 0x0010);
        Assert.AreEqual(new BusTransfer(0x0010, true, 0x81), fixture.Cycles[2]);
        Assert.AreEqual(new BusTransfer(0x0010, false, 0x81), fixture.Cycles[3]);
        Assert.AreEqual(new BusTransfer(0x0010, false, 0x02), fixture.Cycles[4]);
        Assert.AreEqual((byte)0x01, fixture.Core.ProcessorStatus);
    }

    [TestMethod]
    public void TakenBranchExposesIntermediateReadsInBothAddressPages()
    {
        var fixture = new CpuBusFixture(0x80FD, 0xD0, 0x02);

        fixture.RunInstruction();

        fixture.ExpectAddresses(0x80FD, 0x80FE, 0x80FF, 0x8001);
        Assert.AreEqual((ushort)0x8101, fixture.Core.BusAddress);
    }

    [TestMethod]
    public void JsrPushesBeforeTargetHighReadAndRtsReadsBeforeIncrement()
    {
        var fixture = new CpuBusFixture(0x8000, 0x20, 0x34, 0x90);
        fixture.Memory[0x9034] = 0x60;
        fixture.Core.LoadIndexX(0xFD);
        fixture.Core.TransferXToStackPointer();
        fixture.RunInstruction();

        fixture.ExpectAddresses(0x8000, 0x8001, 0x01FD, 0x01FD, 0x01FC, 0x8002);
        Assert.AreEqual(new BusTransfer(0x01FD, false, 0x80), fixture.Cycles[3]);
        Assert.AreEqual(new BusTransfer(0x01FC, false, 0x02), fixture.Cycles[4]);
        Assert.AreEqual((ushort)0x9034, fixture.Core.BusAddress);

        fixture.RunInstruction();
        fixture.ExpectAddresses(0x9034, 0x9035, 0x01FB, 0x01FC, 0x01FD, 0x8002);
        Assert.AreEqual((ushort)0x8003, fixture.Core.BusAddress);
        Assert.AreEqual((byte)0xFD, fixture.Core.StackPointer);
    }

    [TestMethod]
    public void BrkAndRtiPreserveTheSoftwareInterruptReturnAddressAndFlags()
    {
        var fixture = new CpuBusFixture(0x8000, 0x00, 0xA5);
        fixture.Core.LoadIndexX(0xFD);
        fixture.Core.TransferXToStackPointer();
        fixture.Core.RestoreStatusFromStack(0x01);
        fixture.Memory[0xFFFE] = 0x34;
        fixture.Memory[0xFFFF] = 0x90;
        fixture.Memory[0x9034] = 0x40;

        fixture.RunInstruction();
        fixture.ExpectAddresses(0x8000, 0x8001, 0x01FD, 0x01FC, 0x01FB, 0xFFFE, 0xFFFF);
        Assert.AreEqual((byte)0x31, fixture.Memory[0x01FB]);
        Assert.IsTrue(fixture.Core.IsStatusFlagSet(ProcessorStatusFlag.InterruptDisable));

        fixture.RunInstruction();
        fixture.ExpectAddresses(0x9034, 0x9035, 0x01FA, 0x01FB, 0x01FC, 0x01FD);
        Assert.AreEqual((ushort)0x8002, fixture.Core.BusAddress);
        Assert.AreEqual((byte)0x01, fixture.Core.ProcessorStatus);
    }

    private readonly record struct BusTransfer(ushort Address, bool Read, byte Data);

    private sealed class CpuBusFixture
    {
        public CpuCore Core { get; } = new();
        public byte[] Memory { get; } = new byte[65536];
        public List<BusTransfer> Cycles { get; } = [];

        public CpuBusFixture(ushort programAddress, params byte[] program)
        {
            program.CopyTo(Memory, programAddress);
            Core.PrepareOpcodeFetchAt(programAddress);
        }

        public void RunInstruction()
        {
            Cycles.Clear();
            for (int remainingCycles = 8; remainingCycles > 0; remainingCycles--)
            {
                CompleteNextCycle();
                if (Core.OpcodeFetchPending)
                    return;
            }

            Assert.Fail("The core did not reach an opcode fetch within eight cycles.");
        }

        public void CompleteNextCycle(bool nmiN = true, bool irqN = true)
        {
            ushort address = Core.BusAddress;
            bool read = Core.BusRead;
            byte data = read ? Memory[address] : Core.BusWriteData;
            if (!read)
                Memory[address] = data;
            Cycles.Add(new BusTransfer(address, read, data));
            Core.SampleInterruptLines(nmiN, irqN);
            Core.CompleteBusCycle(read ? data : (byte)0);
        }

        public void ExpectAddresses(params ushort[] expected)
        {
            CollectionAssert.AreEqual(expected, Cycles.Select(transfer => transfer.Address).ToArray());
        }
    }
}
