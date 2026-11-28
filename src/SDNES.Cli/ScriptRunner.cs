using System.Globalization;
using System.Text;
using SDNES.Cartridges;
using SDNES.Observation;

namespace SDNES.Cli;

internal static class ScriptRunner
{
    public static int Run(TextReader script, TextWriter output, string scriptDirectory, int ppuStartupOffset = 0)
    {
        using var machine = new NesMachine(ppuStartupOffset);
        TraceCapture? trace = null;
        int lineNumber = 0;
        bool hardwareFaultObserved = false;
        try
        {
            while (script.ReadLine() is string scriptLine)
            {
                lineNumber++;
                string line = scriptLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;

                string[] words = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                string command = words[0];
                switch (command)
                {
                    case "load":
                        using (FileStream image = File.OpenRead(ResolvePath(line, command, scriptDirectory)))
                            machine.InsertCartridge(CartridgeImageLoader.Load(image));
                        break;
                    case "power-on":
                        RequireArgumentCount(words, 0);
                        machine.PowerOn();
                        break;
                    case "power-off":
                        RequireArgumentCount(words, 0);
                        machine.PowerOff();
                        break;
                    case "eject":
                        RequireArgumentCount(words, 0);
                        machine.EjectCartridge();
                        break;
                    case "step":
                    {
                        RequireArgumentCount(words, 1);
                        MachineState state = words[1] switch
                        {
                            "cpu" => machine.StepCpuCycle(),
                            "dot" => machine.StepPpuDot(),
                            _ => machine.StepEdges(ParseInt(words[1]))
                        };
                        WriteState(output, state);
                        hardwareFaultObserved |= state.Fault is not null;
                        break;
                    }
                    case "reset":
                        RequireArgumentCount(words, 1);
                        WriteAdmission(output, machine.QueueReset(ParseEdge(words[1])));
                        break;
                    case "buttons":
                        RequireArgumentCount(words, 3);
                        WriteAdmission(output, machine.QueueControllerButtons(
                            ParseInt(words[1]), (ControllerButtons)checked((byte)ParseNumber(words[2])), ParseEdge(words[3])));
                        break;
                    case "signals":
                        RequireArgumentCount(words, 0);
                        foreach (SignalDescription signal in machine.GetSignalDescriptions())
                            output.WriteLine($"{signal.Id} {signal.Width} {signal.Kind}");
                        break;
                    case "snapshot":
                        WriteSnapshot(output, machine.GetSnapshot(words[1..]));
                        break;
                    case "inspect":
                        RequireArgumentCount(words, 3);
                        WriteMemory(output, machine.InspectPhysicalMemory(
                            ParseEnum<MemoryRegion>(words[1]), ParseInt(words[2]), ParseInt(words[3])));
                        break;
                    case "capture":
                        if (words.Length < 3)
                            throw new FormatException("Expected capacity and at least one signal ID.");
                        ReplaceCapture(ref trace, machine.CreateTraceCapture(words[2..], ParseInt(words[1])));
                        break;
                    case "capture-on":
                        if (words.Length < 7)
                            throw new FormatException("Expected capacity, trigger kind, signal, mask, value and signal IDs.");
                        var trigger = new TraceTrigger(words[3], ParseEnum<TraceTriggerKind>(words[2]),
                            checked((uint)ParseNumber(words[4])), checked((uint)ParseNumber(words[5])));
                        ReplaceCapture(ref trace, machine.CreateTraceCapture(words[6..], ParseInt(words[1]), trigger));
                        break;
                    case "export":
                        if (trace is null)
                            throw new InvalidOperationException("Start a trace capture before exporting.");
                        ExportTrace(trace, ResolvePath(line, command, scriptDirectory), output);
                        break;
                    default:
                        throw new FormatException($"Unknown command '{command}'.");
                }
            }
            return hardwareFaultObserved ? 1 : 0;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException
            or InvalidOperationException or NotSupportedException or FormatException or OverflowException)
        {
            throw new ScriptLineException(lineNumber, exception);
        }
        finally
        {
            trace?.Dispose();
        }
    }

    private static void ReplaceCapture(ref TraceCapture? current, TraceCapture next)
    {
        current?.Dispose();
        current = next;
    }

    private static void ExportTrace(TraceCapture trace, string path, TextWriter output)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        using var csv = new StreamWriter(file, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { NewLine = "\n" };
        ObservationBatch<TraceRecord> batch = trace.ReadAvailable();
        Dictionary<string, int> widths = trace.Signals.ToDictionary(signal => signal.Id, signal => signal.Width);
        csv.WriteLine("session,console,board,cpu,ppu,ppu_startup_offset,cartridge,mirroring,timestamp,edge,signal,width,value,driven_mask,known_mask,conflict_mask,kind,dropped_total");
        foreach (TraceRecord record in batch.Records)
        {
            ReferenceConfiguration configuration = trace.Configuration;
            SignalReading read = record.Reading;
            csv.WriteLine(FormattableString.Invariant(
                $"{trace.SessionId:D},{configuration.Console},{configuration.Motherboard},{configuration.Cpu},{configuration.Ppu},{configuration.PpuStartupOffset},{configuration.Cartridge},{configuration.Mirroring},settled-master-transition,{record.Edge},{record.SignalId},{widths[record.SignalId]},0x{read.Value:X},0x{read.DrivenMask:X},0x{read.KnownMask:X},0x{read.ConflictMask:X},{record.Kind},{batch.DroppedCount}"));
        }
        output.WriteLine(FormattableString.Invariant($"capture records={batch.Records.Count} dropped={batch.DroppedCount}"));
    }

    private static void WriteState(TextWriter output, MachineState state)
    {
        output.WriteLine(FormattableString.Invariant(
            $"edge={state.Edge} state={state.PowerState} reset={state.ResetAsserted} cpu_phase={state.CpuCyclePhase} raster={state.Scanline}:{state.Dot}"));
        if (state.Fault is { } fault)
            output.WriteLine(FormattableString.Invariant(
                $"fault edge={fault.AttemptedEdge} access={fault.Access} address=0x{fault.Address:X} known=0x{fault.KnownMask:X2}"));
    }

    private static void WriteSnapshot(TextWriter output, MachineSnapshot snapshot)
    {
        WriteState(output, snapshot.State);
        foreach ((string signalId, SignalReading reading) in snapshot.Signals)
            output.WriteLine($"{signalId} value=0x{reading.Value:X} driven=0x{reading.DrivenMask:X} known=0x{reading.KnownMask:X} conflict=0x{reading.ConflictMask:X}");
    }

    private static void WriteMemory(TextWriter output, PhysicalMemoryRead memory) =>
        output.WriteLine(FormattableString.Invariant(
            $"edge={memory.Edge} region={memory.Region} offset=0x{memory.Offset:X} bytes={Convert.ToHexString(memory.Bytes.ToArray())}"));

    private static void WriteAdmission(TextWriter output, ScheduledInput input) =>
        output.WriteLine(FormattableString.Invariant(
            $"input={input.Kind} edge={input.TargetEdge} order={input.AdmissionOrder}"));

    private static ulong? ParseEdge(string value) => value == "next" ? null : ParseNumber(value);

    private static int ParseInt(string value) => checked((int)ParseNumber(value));

    private static ulong ParseNumber(string value) => value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
        ? ulong.Parse(value.AsSpan(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)
        : ulong.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);

    private static T ParseEnum<T>(string value) where T : struct, Enum
    {
        if (!Enum.TryParse(value, ignoreCase: true, out T result) || !Enum.IsDefined(result))
            throw new FormatException($"Unknown {typeof(T).Name} '{value}'.");
        return result;
    }

    private static string ResolvePath(string line, string command, string scriptDirectory)
    {
        string path = line[command.Length..].Trim();
        if (path.Length == 0)
            throw new FormatException($"The '{command}' command requires a path.");
        return Path.GetFullPath(path, scriptDirectory);
    }

    private static void RequireArgumentCount(string[] words, int argumentCount)
    {
        if (words.Length != argumentCount + 1)
            throw new FormatException($"Command '{words[0]}' expects {argumentCount} arguments.");
    }
}

internal sealed class ScriptLineException(int lineNumber, Exception cause)
    : Exception($"Line {lineNumber}: {cause.Message}", cause);
