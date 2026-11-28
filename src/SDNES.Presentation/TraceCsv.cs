using System.Text;
using SDNES.Observation;

namespace SDNES.Presentation;

public static class TraceCsv
{
    /// <summary>Writes an already drained trace batch as UTF-8 CSV and leaves the destination open.</summary>
    public static void Write(Stream destination, TraceCapture capture, ObservationBatch<TraceRecord> batch)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(batch);

        Dictionary<string, int> widths = capture.Signals.ToDictionary(signal => signal.Id, signal => signal.Width);
        ReferenceConfiguration configuration = capture.Configuration;
        using var csv = new StreamWriter(destination, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            leaveOpen: true) { NewLine = "\n" };
        csv.WriteLine("session,console,board,cpu,ppu,ppu_startup_offset,cartridge,mirroring,timestamp,edge,signal,width,value,driven_mask,known_mask,conflict_mask,kind,dropped_total");
        foreach (TraceRecord record in batch.Records)
        {
            SignalReading reading = record.Reading;
            csv.WriteLine(FormattableString.Invariant(
                $"{capture.SessionId:D},{configuration.Console},{configuration.Motherboard},{configuration.Cpu},{configuration.Ppu},{configuration.PpuStartupOffset},{configuration.Cartridge},{configuration.Mirroring},settled-master-transition,{record.Edge},{record.SignalId},{widths[record.SignalId]},0x{reading.Value:X},0x{reading.DrivenMask:X},0x{reading.KnownMask:X},0x{reading.ConflictMask:X},{record.Kind},{batch.DroppedCount}"));
        }
    }
}
