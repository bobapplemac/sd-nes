using SDNES.Cli;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class CliTests
{
    [TestMethod]
    public void ScriptReplaysExactEdgesAndExportsTriggeredMasksAsUtf8()
    {
        DirectoryInfo fixture = Directory.CreateTempSubdirectory("sdnes-cli-test-");
        try
        {
            byte[] image = new byte[16 + 16_384 + 8_192];
            "NES\u001A"u8.CopyTo(image);
            image[4] = 1;
            image[5] = 1;
            image[16] = 0x4C;
            image[18] = 0x80;
            image[16 + 0x3FFD] = 0x80;
            File.WriteAllBytes(Path.Combine(fixture.FullName, "synthetic fixture.nes"), image);
            const string commands = """
                load synthetic fixture.nes
                power-on
                capture-on 32 Rising Rp2A03G.M2 1 0 Rp2A03G.M2 Board.CpuData
                buttons 1 0x81 2
                reset 48
                step cpu
                step dot
                step 64
                inspect Wram 0x10 2
                snapshot Board.CpuData
                """;

            string first = RunScript("first.csv");
            string second = RunScript("second.csv");
            Assert.AreEqual(first, second);
            StringAssert.Contains(first, "input=ControllerButtons edge=2 order=0");
            StringAssert.Contains(first, "edge=24 state=Paused");
            StringAssert.Contains(first, "edge=32 state=Paused");
            StringAssert.Contains(first, "edge=96 region=Wram offset=0x10 bytes=0000");

            string[] trace = File.ReadAllLines(Path.Combine(fixture.FullName, "first.csv"));
            string[] repeatedTrace = File.ReadAllLines(Path.Combine(fixture.FullName, "second.csv"));
            Assert.AreNotEqual(trace[1].Split(',')[0], repeatedTrace[1].Split(',')[0]);
            CollectionAssert.AreEqual(trace.Select(WithoutSession).ToArray(), repeatedTrace.Select(WithoutSession).ToArray());
            Assert.IsTrue(trace.Any(line => line.Contains(",33,Rp2A03G.M2,1,0x1,0x1,0x1,0x0,Trigger,0")));

            string RunScript(string exportPath)
            {
                using var script = new StringReader(commands + $"\nexport {exportPath}");
                using var report = new StringWriter();
                Assert.AreEqual(0, ScriptRunner.Run(script, report, fixture.FullName));
                return report.ToString();
            }
        }
        finally
        {
            fixture.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void InvalidCommandReportsItsOriginalLineNumber()
    {
        using var script = new StringReader("# comment\n\nstep cpu");
        var failure = Assert.ThrowsExactly<ScriptLineException>(
            () => ScriptRunner.Run(script, TextWriter.Null, Directory.GetCurrentDirectory()));
        StringAssert.Contains(failure.Message, "Line 3");
        StringAssert.Contains(failure.Message, "Paused");
    }

    private static string WithoutSession(string csvLine) => csvLine[(csvLine.IndexOf(',') + 1)..];
}
