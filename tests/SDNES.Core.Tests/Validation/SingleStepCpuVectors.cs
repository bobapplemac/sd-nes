using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using SDNES.Hardware.Cpu;

namespace SDNES.Core.Tests.Validation;

[TestClass]
public sealed class SingleStepCpuVectors
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [TestCategory("ExternalFixtures")]
    public void Nes6502VectorsMatchCoreStateAndEveryBusCycle()
    {
        string? directory = Environment.GetEnvironmentVariable("SDNES_SINGLE_STEP_NES_DIR");
        if (string.IsNullOrWhiteSpace(directory))
            Assert.Inconclusive("Set SDNES_SINGLE_STEP_NES_DIR to use local MIT-licensed NES6502 JSON vectors.");

        string[] vectorFiles = Directory.GetFiles(directory!, "*.json")
            .Where(path => Path.GetFileNameWithoutExtension(path) is { Length: 2 } opcode
                && byte.TryParse(opcode, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
            .Order(StringComparer.Ordinal)
            .ToArray();
        Assert.HasCount(256, vectorFiles, "Full qualification requires one pinned file for every opcode.");
        Dictionary<byte, string> expectedHashes = ReadPinnedVectorHashes();

        int failures = 0;
        int scenarios = 0;
        var examples = new List<string>();
        foreach (string file in vectorFiles)
        {
            byte opcode = byte.Parse(Path.GetFileNameWithoutExtension(file), NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture);
            Assert.IsTrue(expectedHashes.Remove(opcode, out string? expectedHash), $"Unexpected or duplicate opcode ${opcode:X2}.");
            using FileStream source = File.OpenRead(file);
            string sha256 = Convert.ToHexString(SHA256.HashData(source));
            Assert.AreEqual(expectedHash, sha256, $"Fixture hash differs for opcode ${opcode:X2}.");
            source.Position = 0;
            using JsonDocument vectors = JsonDocument.Parse(source);
            int fileScenarios = vectors.RootElement.GetArrayLength();
            Assert.AreEqual(10_000, fileScenarios, $"Unexpected case count in {Path.GetFileName(file)}.");
            int fileFailures = 0;
            string? firstFailure = null;
            foreach (JsonElement scenario in vectors.RootElement.EnumerateArray())
            {
                string? difference = CompareScenario(scenario, opcode);
                if (difference is not null)
                {
                    fileFailures++;
                    firstFailure ??= $"{Path.GetFileName(file)} {scenario.GetProperty("name").GetString()} {difference}";
                }
            }
            scenarios += fileScenarios;
            failures += fileFailures;
            if (firstFailure is not null)
                examples.Add(firstFailure);
            TestContext.WriteLine($"{Path.GetFileName(file)} SHA-256 {sha256} " +
                $"{fileScenarios - fileFailures}/{fileScenarios} passed");
        }
        TestContext.WriteLine($"{scenarios - failures}/{scenarios} scenarios passed across {vectorFiles.Length} opcode files.");
        Assert.AreEqual(0, failures, string.Join(Environment.NewLine, examples));
    }

    private static Dictionary<byte, string> ReadPinnedVectorHashes()
    {
        using Stream manifest = typeof(SingleStepCpuVectors).Assembly.GetManifestResourceStream("CpuVectorManifest.csv")
            ?? throw new InvalidOperationException("The pinned CPU vector manifest is missing.");
        using var reader = new StreamReader(manifest);
        Assert.AreEqual("opcode,sha256", reader.ReadLine());
        var hashes = new Dictionary<byte, string>();
        while (reader.ReadLine() is string row)
        {
            string[] fields = row.Split(',');
            byte opcode = byte.Parse(fields[0], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            hashes.Add(opcode, fields[1]);
        }
        Assert.HasCount(256, hashes, "The pinned manifest must cover all opcode values.");
        return hashes;
    }

    private static string? CompareScenario(JsonElement scenario, byte expectedOpcode)
    {
        JsonElement initial = scenario.GetProperty("initial");
        ushort initialPc = initial.GetProperty("pc").GetUInt16();
        var ram = new Dictionary<ushort, byte>();
        foreach (JsonElement cell in initial.GetProperty("ram").EnumerateArray())
            ram.Add(cell[0].GetUInt16(), cell[1].GetByte());

        byte opcode = ram[initialPc];
        if (opcode != expectedOpcode)
            return $"initial opcode ${opcode:X2} differs from file opcode ${expectedOpcode:X2}";
        bool jams = opcode is 0x02 or 0x12 or 0x22 or 0x32 or 0x42 or 0x52 or 0x62 or 0x72 or 0x92 or 0xB2 or 0xD2 or 0xF2;

        CpuCore cpu = CreateCpu(initial);
        int cycle = 0;
        foreach (JsonElement expected in scenario.GetProperty("cycles").EnumerateArray())
        {
            if (cycle > 0 && cpu.OpcodeFetchPending)
                return $"reached the next opcode early, before cycle {cycle + 1}";
            ushort address = expected[0].GetUInt16();
            byte data = expected[1].GetByte();
            bool read = expected[2].GetString() == "read";
            if (cpu.BusAddress != address || cpu.BusRead != read)
                return $"cycle {cycle + 1} expected {(read ? "read" : "write")} ${address:X4}, " +
                    $"got {(cpu.BusRead ? "read" : "write")} ${cpu.BusAddress:X4}";
            if (read)
            {
                if (!ram.TryGetValue(address, out byte stored))
                    return $"cycle {cycle + 1} read an address missing from fixture RAM";
                if (stored != data)
                    return $"cycle {cycle + 1} expected read ${data:X2}, got ${stored:X2}";
            }
            else
            {
                if (cpu.BusWriteData != data)
                    return $"cycle {cycle + 1} expected write ${data:X2}, got ${cpu.BusWriteData:X2}";
                ram[address] = cpu.BusWriteData;
            }
            cpu.CompleteBusCycle(read ? data : (byte)0);
            cycle++;
        }
        if (!jams && !cpu.OpcodeFetchPending)
            return "did not prepare the next opcode after the recorded cycles";

        JsonElement final = scenario.GetProperty("final");
        if (cpu.ProgramCounter != final.GetProperty("pc").GetUInt16()
            || cpu.StackPointer != final.GetProperty("s").GetByte()
            || cpu.A != final.GetProperty("a").GetByte()
            || cpu.X != final.GetProperty("x").GetByte()
            || cpu.Y != final.GetProperty("y").GetByte()
            || cpu.ProcessorStatus != (final.GetProperty("p").GetByte() & 0xCF))
            return "final registers or stored processor status differ";
        foreach (JsonElement cell in final.GetProperty("ram").EnumerateArray())
        {
            if (!ram.TryGetValue(cell[0].GetUInt16(), out byte stored) || stored != cell[1].GetByte())
                return $"final memory differs at ${cell[0].GetUInt16():X4}";
        }
        if (jams && (cpu.OpcodeFetchPending || !cpu.BusRead || cpu.BusAddress != 0xFFFF))
            return "JAM did not retain its $FFFF read after the fixture prefix";
        return null;
    }

    private static CpuCore CreateCpu(JsonElement registers)
    {
        CpuCore cpu = new();
        cpu.LoadIndexX(registers.GetProperty("s").GetByte());
        cpu.TransferXToStackPointer();
        cpu.LoadIndexX(registers.GetProperty("x").GetByte());
        cpu.LoadIndexY(registers.GetProperty("y").GetByte());
        cpu.LoadAccumulator(registers.GetProperty("a").GetByte());
        cpu.RestoreStatusFromStack(registers.GetProperty("p").GetByte());
        cpu.PrepareOpcodeFetchAt(registers.GetProperty("pc").GetUInt16());
        return cpu;
    }

}
