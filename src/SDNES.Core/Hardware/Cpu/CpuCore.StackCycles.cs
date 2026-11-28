namespace SDNES.Hardware.Cpu;

internal sealed partial class CpuCore
{
    private ushort StackAddress => (ushort)(0x0100 | StackPointer);

    private void CompleteStackCycle(byte readData)
    {
        switch (busCycle)
        {
            case BusCycle.ReadStackBeforeJsrPush:
                // PC points to JSR's high operand while the return address is pushed.
                PrepareWriteCycle(StackAddress, (byte)(ProgramCounter >> 8), BusCycle.PushJsrReturnHigh);
                break;
            case BusCycle.PushJsrReturnHigh:
                DecrementStackPointer();
                PrepareWriteCycle(StackAddress, unchecked((byte)ProgramCounter), BusCycle.PushJsrReturnLow);
                break;
            case BusCycle.PushJsrReturnLow:
                DecrementStackPointer();
                PrepareReadCycle(ProgramCounter, BusCycle.FetchJsrTargetHigh);
                break;
            case BusCycle.FetchJsrTargetHigh:
                PrepareOpcodeFetchAt(JoinAddressBytes(addressLow, readData));
                break;
            case BusCycle.PushRegister:
                DecrementStackPointer();
                PrepareOpcodeFetch();
                break;
            case BusCycle.ReadStackBeforePull:
                IncrementStackPointer();
                PrepareReadCycle(StackAddress,
                    operation == Operation.Rts ? BusCycle.PullReturnLow : BusCycle.PullRegisterOrStatus);
                break;
            case BusCycle.PullRegisterOrStatus:
                CompleteRegisterOrStatusPull(readData);
                break;
            case BusCycle.PullReturnLow:
                addressLow = readData;
                IncrementStackPointer();
                PrepareReadCycle(StackAddress, BusCycle.PullReturnHigh);
                break;
            case BusCycle.PullReturnHigh:
                ProgramCounter = JoinAddressBytes(addressLow, readData);
                if (operation == Operation.Rts)
                    PrepareReadCycle(ProgramCounter, BusCycle.ReadRtsReturnAddress);
                else
                    PrepareOpcodeFetch();
                break;
            case BusCycle.ReadRtsReturnAddress:
                AdvanceProgramCounter();
                PrepareOpcodeFetch();
                break;
            case BusCycle.PushInterruptReturnHigh:
                DecrementStackPointer();
                PrepareWriteCycle(StackAddress, unchecked((byte)ProgramCounter), BusCycle.PushInterruptReturnLow);
                break;
            case BusCycle.PushInterruptReturnLow:
                DecrementStackPointer();
                SelectInterruptVector();
                PrepareWriteCycle(StackAddress,
                    GetStatusForStackPush(softwarePush: interruptEntryFromBrk), BusCycle.PushInterruptStatus);
                break;
            case BusCycle.PushInterruptStatus:
                DecrementStackPointer();
                SetStatusFlag(ProcessorStatusFlag.InterruptDisable, true);
                PrepareReadCycle(interruptVectorAddress, BusCycle.ReadInterruptVectorLow);
                break;
            case BusCycle.ReadInterruptVectorLow:
                addressLow = readData;
                PrepareReadCycle((ushort)(interruptVectorAddress + 1), BusCycle.ReadInterruptVectorHigh);
                break;
            case BusCycle.ReadInterruptVectorHigh:
                PrepareOpcodeFetchAt(JoinAddressBytes(addressLow, readData));
                break;
            default:
                throw new InvalidOperationException($"{busCycle} is not a stack or vector cycle.");
        }
    }

    private void CompleteRegisterOrStatusPull(byte readData)
    {
        if (operation == Operation.Pla)
            LoadAccumulator(readData);
        else
            RestoreStatusFromStack(readData);

        if (operation == Operation.Rti)
        {
            IncrementStackPointer();
            PrepareReadCycle(StackAddress, BusCycle.PullReturnLow);
        }
        else
        {
            PrepareOpcodeFetch();
        }
    }

    private void IncrementStackPointer() => StackPointer = unchecked((byte)(StackPointer + 1));
    private void DecrementStackPointer() => StackPointer = unchecked((byte)(StackPointer - 1));
}
