using System.Buffers.Binary;
using System.Text;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class WaveRecordingTests
{
    [TestMethod]
    public void StopFinalizesMonoPcmAndRetainsAllSamplesFromAHeldLevel()
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        using var stream = new MemoryStream();
        using var recording = new NtscWaveRecording(machine, stream);
        recording.RecordAvailable();
        Assert.AreEqual(0L, recording.SamplesWritten);

        machine.StepEdges(3_000);
        recording.RecordAvailable();
        Assert.AreEqual(4L, recording.SamplesWritten);
        Assert.AreEqual(52L, stream.Length);
        machine.StepEdges(1_122_001);
        recording.Stop();

        Assert.IsTrue(recording.Finished);
        Assert.IsNull(recording.IncompleteReason);
        Assert.AreEqual(1_258L, recording.SamplesWritten);
        Assert.AreEqual(TimeSpan.FromSeconds(1258 / 48_000.0), recording.RecordedDuration);
        Assert.AreEqual(2_560L, recording.FileBytes);
        Assert.IsFalse(stream.CanWrite);
        byte[] wav = stream.ToArray();
        AssertHeader(wav, 1_258);
        // At the start only the triangle DAC is held at 15. The first sample includes its AC-coupling transient.
        Assert.AreEqual((short)2826, BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(44)));
        Assert.AreNotEqual((short)2826, BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(46)));
    }

    [TestMethod]
    public void RunningPausedAndResumedWithDifferentPacingMatchesAManualReplayByteForByte()
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        using var actual = new MemoryStream();
        using var recording = new NtscWaveRecording(machine, actual);
        machine.SetPacing(10_000);
        machine.Start();
        WaitForEdge(machine, 1_000);
        machine.Pause();
        recording.RecordAvailable();
        long beforeIdle = recording.SamplesWritten;
        Thread.Sleep(15);
        recording.RecordAvailable();
        recording.RecordAvailable();
        Assert.AreEqual(beforeIdle, recording.SamplesWritten);

        machine.StepEdges(2_000);
        ulong resumeEdge = machine.GetState().Edge;
        machine.SetPacing(50_000);
        machine.Start();
        WaitForEdge(machine, resumeEdge + 1_000);
        machine.Pause();
        ulong endEdge = machine.GetState().Edge;
        recording.Stop();

        using var replay = FrontendFixtureMachine.StartDmcLevelWrites();
        using var expected = new MemoryStream();
        using var replayRecording = new NtscWaveRecording(replay, expected);
        replay.StepEdges((int)endEdge);
        replayRecording.Stop();
        Assert.IsNull(recording.IncompleteReason);
        Assert.IsNull(replayRecording.IncompleteReason);
        CollectionAssert.AreEqual(expected.ToArray(), actual.ToArray());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void MachineShutdownFinalizesAtTheOldSessionsLastEdge(bool dispose)
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        using var stream = new MemoryStream();
        using var recording = new NtscWaveRecording(machine, stream);
        machine.StepEdges(6_000);
        if (dispose)
            machine.Dispose();
        else
        {
            machine.PowerOff();
            machine.PowerOn();
            machine.StepEdges(3_000);
        }

        recording.RecordAvailable();
        Assert.IsTrue(recording.Finished);
        Assert.IsNull(recording.IncompleteReason);
        AssertHeader(stream.ToArray(), 7);
    }

    [TestMethod]
    public void OverrunClosesWithAPlayableVerifiedPrefixAndAnIncompleteMarker()
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        using var stream = new MemoryStream();
        using var recording = new NtscWaveRecording(machine, stream, observationCapacity: 1);
        machine.StepEdges(100);
        recording.RecordAvailable();
        Assert.AreEqual(1L, recording.SamplesWritten);
        machine.StepEdges(2_400);
        recording.RecordAvailable();

        Assert.IsTrue(recording.Finished);
        StringAssert.Contains(recording.IncompleteReason, "overrun lost 2 DAC records");
        byte[] bytes = stream.ToArray();
        AssertHeader(bytes, 1);
        Assert.AreEqual("LIST", Encoding.ASCII.GetString(bytes, 46, 4));
        Assert.AreEqual(28U, ReadUInt32(bytes, 50));
        Assert.AreEqual("INFOICMT", Encoding.ASCII.GetString(bytes, 54, 8));
        Assert.AreEqual(15U, ReadUInt32(bytes, 62));
        Assert.AreEqual("Incomplete WAV", Encoding.ASCII.GetString(bytes, 66, 14));
    }

    [TestMethod]
    public void EmptyRecordingProducesAValidHeaderWithoutSyntheticSamples()
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        using var stream = new MemoryStream();
        using var recording = new NtscWaveRecording(machine, stream);
        recording.Stop();
        Assert.AreEqual(44, stream.ToArray().Length);
        AssertHeader(stream.ToArray(), 0);
    }

    [TestMethod]
    public void MidSessionRecordingStartsFromTheCurrentDacLevels()
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        machine.StepEdges(6_000);
        using var stream = new MemoryStream();
        using var recording = new NtscWaveRecording(machine, stream);
        machine.StepEdges(3_000);
        recording.Stop();
        byte[] wav = stream.ToArray();
        AssertHeader(wav, 4);
        Assert.IsTrue(BinaryPrimitives.ReadInt16LittleEndian(wav.AsSpan(44)) > 2826);
    }

    [TestMethod]
    public void PartialDiskWriteKeepsThePreviouslyWrittenPcmAndMarksTheFileIncomplete()
    {
        using var machine = FrontendFixtureMachine.StartDmcLevelWrites();
        using var stream = new FailingWriteStream();
        using var recording = new NtscWaveRecording(machine, stream);
        machine.StepEdges(3_000);
        recording.RecordAvailable();
        stream.FailNextWrite = true;
        machine.StepEdges(3_000);
        recording.RecordAvailable();

        Assert.IsTrue(recording.Finished);
        StringAssert.Contains(recording.IncompleteReason, "Writing audio failed");
        byte[] wav = stream.ToArray();
        AssertHeader(wav, 4);
        Assert.AreEqual("LIST", Encoding.ASCII.GetString(wav, 52, 4));
    }

    private static void WaitForEdge(NesMachine machine, ulong edge) => Assert.IsTrue(
        SpinWait.SpinUntil(() => machine.GetState().Edge >= edge, TimeSpan.FromSeconds(10)),
        "The paced runner did not reach the required settled edge.");

    private static void AssertHeader(byte[] bytes, uint samples)
    {
        Assert.AreEqual("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
        Assert.AreEqual((uint)bytes.Length - 8, ReadUInt32(bytes, 4));
        Assert.AreEqual("WAVEfmt ", Encoding.ASCII.GetString(bytes, 8, 8));
        Assert.AreEqual(16U, ReadUInt32(bytes, 16));
        Assert.AreEqual((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(20)));
        Assert.AreEqual((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(22)));
        Assert.AreEqual(48_000U, ReadUInt32(bytes, 24));
        Assert.AreEqual(96_000U, ReadUInt32(bytes, 28));
        Assert.AreEqual((ushort)2, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(32)));
        Assert.AreEqual((ushort)16, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(34)));
        Assert.AreEqual("data", Encoding.ASCII.GetString(bytes, 36, 4));
        Assert.AreEqual(samples * 2, ReadUInt32(bytes, 40));
    }

    private static uint ReadUInt32(byte[] bytes, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset));

    private sealed class FailingWriteStream : MemoryStream
    {
        public bool FailNextWrite { get; set; }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (!FailNextWrite)
            {
                base.Write(buffer);
                return;
            }

            FailNextWrite = false;
            base.Write(buffer[..1]);
            throw new IOException("Simulated partial disk write.");
        }
    }
}
