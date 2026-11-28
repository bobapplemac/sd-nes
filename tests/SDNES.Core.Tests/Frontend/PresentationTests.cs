using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Core.Tests.Frontend;

[TestClass]
public sealed class PresentationTests
{
    [TestMethod]
    public void CompleteRasterMapsPaletteCodesAndEmphasisInCoordinateOrder()
    {
        var video = new VideoFrameAssembler();
        Guid session = Guid.NewGuid();
        Assert.IsNull(video.AcceptVideoEvent(new VideoEvent(session, 24, 1, VideoEventKind.FrameStart,
            0, 0, 0, 0, 0, 0)));

        DisplayFrame? complete = null;
        for (int y = 0; y < VideoFrameAssembler.Height; y++)
        {
            for (int x = 0; x < VideoFrameAssembler.Width; x++)
            {
                ulong edge = (ulong)(32 + (y * 341 + x) * 8);
                byte emphasis = (byte)((x + y) % 8);
                complete = video.AcceptVideoEvent(new VideoEvent(session, edge, 1, VideoEventKind.Pixel,
                    y, x + 1, (byte)x, (byte)y, 0x30, emphasis));
            }
        }

        Assert.IsNotNull(complete);
        Assert.AreEqual(24UL, complete.FirstEdge);
        Assert.AreEqual(654_064UL, complete.LastEdge);
        Assert.AreEqual(61_440, complete.OpaqueArgbPixels.Count);
        Assert.AreEqual(0xFFFFFFFFU, complete.OpaqueArgbPixels[0]);
        Assert.AreEqual(0xFFFFD1D1U, complete.OpaqueArgbPixels[1]);
        Assert.AreEqual(0xFFD1FFD1U, complete.OpaqueArgbPixels[2]);
        Assert.AreEqual(0xFFABD1D1U, complete.OpaqueArgbPixels[^1]);
        Assert.AreEqual(0xFF000000U, NtscDisplayPalette.ToOpaqueArgb(0x2F, 7));
    }

    [TestMethod]
    public void MissingPixelInvalidatesOnlyThatFrame()
    {
        var video = new VideoFrameAssembler();
        Guid session = Guid.NewGuid();
        Assert.IsNull(video.AcceptVideoEvent(new VideoEvent(session, 24, 1, VideoEventKind.FrameStart,
            0, 0, 0, 0, 0, 0)));
        Assert.IsNull(video.AcceptVideoEvent(new VideoEvent(session, 40, 1, VideoEventKind.Pixel,
            0, 2, 1, 0, 0, 0)));
        Assert.IsNull(video.AcceptVideoEvent(new VideoEvent(session, 48, 1, VideoEventKind.Pixel,
            0, 3, 2, 0, 0, 0)));
        Assert.IsNull(video.AcceptVideoEvent(new VideoEvent(session, 714_760, 2, VideoEventKind.FrameStart,
            0, 0, 0, 0, 0, 0)));
        Assert.IsNull(video.AcceptVideoEvent(new VideoEvent(session, 714_768, 2, VideoEventKind.Pixel,
            0, 1, 0, 0, 0, 0)));
    }

    [TestMethod]
    public void AudioMixAndResamplingAreIndependentOfBatchSize()
    {
        Guid session = Guid.NewGuid();
        AudioEvent zero = new(session, 5, 0, 0, 0, 0, 0);
        AudioEvent pulse = zero with { Edge = 850, Pulse1 = 15 };
        AudioEvent mixed = pulse with { Edge = 1_000, Triangle = 10, Noise = 3, Dmc = 40 };
        AudioEvent silent = zero with { Edge = 3_250 };
        Assert.AreEqual(0, NesAudioMixer.Mix(zero));
        Assert.AreEqual(0.1494, NesAudioMixer.Mix(pulse), 0.0001);
        Assert.AreEqual(0.5393, NesAudioMixer.Mix(mixed), 0.0001);

        var oneBatch = new NtscAudioResampler(zero);
        var severalBatches = new NtscAudioResampler(zero);
        float[] expected = oneBatch.ResampleThrough(4_000, [pulse, mixed, silent]).ToArray();
        float[] actual =
        [
            .. severalBatches.ResampleThrough(850, [pulse]),
            .. severalBatches.ResampleThrough(1_800, [mixed]),
            .. severalBatches.ResampleThrough(4_000, [silent])
        ];
        Assert.HasCount(5, expected);
        CollectionAssert.AreEqual(expected, actual);
        Assert.AreEqual(0f, expected[0]);
        Assert.AreEqual((float)NesAudioMixer.Mix(pulse), expected[1]);
        Assert.AreEqual((float)NesAudioMixer.Mix(mixed), expected[2]);
        Assert.AreEqual(0f, expected[^1]);
    }
}
