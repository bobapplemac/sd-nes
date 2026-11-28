using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Desktop;

internal sealed class TraceInstrument : StackPanel, IDisposable
{
    private readonly NesMachine machine;
    private readonly ComboBox firstSignal;
    private readonly ComboBox secondSignal;
    private readonly ComboBox triggerSignal;
    private readonly TextBox firstBit = new() { Width = 68, PlaceholderText = "All bits" };
    private readonly TextBox secondBit = new() { Width = 68, PlaceholderText = "All bits" };
    private readonly ComboBox triggerKind = new()
    {
        ItemsSource = new[] { "Immediate", "Rising", "Falling", "Masked equals" },
        SelectedIndex = 0
    };
    private readonly TextBox triggerMask = new() { Width = 78, Text = "1" };
    private readonly TextBox triggerValue = new() { Width = 78, Text = "0" };
    private readonly ComboBox edgeSpan = new() { ItemsSource = new[] { 128, 512, 2048, 8192 }, SelectedIndex = 0 };
    private readonly TextBlock status = new() { Text = "Choose signals and start a capture.", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock laneSummary = new() { FontFamily = FontFamily.Parse("monospace"), TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock cursorSample = new() { Text = "Point at a trace to inspect a settled edge." };
    private readonly TextBlock message = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TraceWaveform waveform = new() { Height = 135 };
    private readonly Button export = new() { Content = "Export CSV…", IsEnabled = false };
    private LogicAnalyzerCapture? capture;
    private bool disposed;

    public TraceInstrument(NesMachine machine)
    {
        this.machine = machine;
        string[] names = machine.GetSignalDescriptions().Select(signal => signal.Id).ToArray();
        firstSignal = new ComboBox { ItemsSource = names, SelectedItem = "Board.MasterClock", Width = 270 };
        string[] optionalLaneNames = ["(None)", .. names];
        secondSignal = new ComboBox { ItemsSource = optionalLaneNames, SelectedItem = "Rp2A03G.M2", Width = 270 };
        triggerSignal = new ComboBox { ItemsSource = names, SelectedItem = "Rp2A03G.M2", Width = 270 };
        Spacing = 7;
        Margin = new Thickness(10);
        Children.Add(Row(Label("Lane 1"), firstSignal, firstBit));
        Children.Add(Row(Label("Lane 2"), secondSignal, secondBit));
        Children.Add(Row(Label("Trigger"), triggerSignal, triggerKind, Label("Mask ($hex)"), triggerMask, Label("Value ($hex)"), triggerValue));

        var start = new Button { Content = "Start capture" };
        start.Click += (_, _) => StartCapture();
        var stop = new Button { Content = "Stop capture" };
        stop.Click += (_, _) =>
        {
            capture?.Dispose();
            ReadCapture();
        };
        export.Click += async (_, _) => await ExportCapture();
        Children.Add(Row(start, stop, export, Label("Visible edges"), edgeSpan));
        Children.Add(status);
        Children.Add(waveform);
        waveform.PointerMoved += (_, args) =>
            cursorSample.Text = waveform.DescribeSampleAt(args.GetPosition(waveform)) ?? "Point at a trace to inspect a settled edge.";
        waveform.PointerExited += (_, _) => cursorSample.Text = "Point at a trace to inspect a settled edge.";
        Children.Add(cursorSample);
        Children.Add(laneSummary);
        Children.Add(new TextBlock
        {
            Text = "Green: driven/known    Amber: retained    Purple: unknown    Red: contention    Blank: no sample",
            TextWrapping = TextWrapping.Wrap
        });
        Children.Add(message);
    }

    private void StartCapture()
    {
        try
        {
            var lanes = new List<LogicAnalyzerLane> { SelectedLane(firstSignal, firstBit) };
            if (secondSignal.SelectedIndex > 0)
                lanes.Add(SelectedLane(secondSignal, secondBit));

            TraceTrigger? trigger = triggerKind.SelectedIndex switch
            {
                1 => new TraceTrigger((string)triggerSignal.SelectedItem!, TraceTriggerKind.Rising, ParseHex(triggerMask, "mask")),
                2 => new TraceTrigger((string)triggerSignal.SelectedItem!, TraceTriggerKind.Falling, ParseHex(triggerMask, "mask")),
                3 => new TraceTrigger((string)triggerSignal.SelectedItem!, TraceTriggerKind.MaskedEquals,
                    ParseHex(triggerMask, "mask"), ParseHex(triggerValue, "value")),
                _ => null
            };
            var nextCapture = new LogicAnalyzerCapture(machine, lanes, recordCapacity: 4096, segmentsPerLane: 512, trigger);
            capture?.Dispose();
            capture = nextCapture;
            export.IsEnabled = true;
            message.Text = "";
            ReadCapture();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            message.Text = exception.Message;
        }
    }

    public void ReadCapture()
    {
        if (capture is null || disposed)
            return;
        LogicAnalyzerReadout readout = capture.ReadAvailable();
        DigitalWaveform[] recordedLanes = readout.Lanes.Where(lane => lane.Segments.Count != 0).ToArray();
        ulong lastEdge = recordedLanes.Length == 0 ? 0 : recordedLanes.Max(lane => lane.Segments[^1].LastEdge);
        ulong width = (ulong)(int)edgeSpan.SelectedItem!;
        ulong firstEdge = lastEdge >= width - 1 ? lastEdge - width + 1 : 0;
        waveform.ShowLanes(readout.Lanes, firstEdge, lastEdge);
        status.Text = $"{(readout.Closed ? "Stopped" : "Capturing")} · Edges {firstEdge:N0}–{lastEdge:N0}"
            + $" · Capture drops {readout.DroppedCaptureRecords:N0} · Export retired {readout.RetiredExportRecords:N0}"
            + (readout.WaveformHistoryTrimmed ? " · Waveform trimmed" : "");
        laneSummary.Text = string.Join(Environment.NewLine, readout.Lanes.Select(lane =>
        {
            string name = lane.Bit is int bit ? $"{lane.Signal.Id}[{bit}]" : lane.Signal.Id;
            if (lane.Segments.Count == 0)
                return $"{name} · No sample";
            WaveformSegment segment = lane.Segments[^1];
            return $"{name} · {TraceWaveform.DescribeReading(lane, segment.Reading)} · edge {segment.LastEdge:N0}";
        }));
    }

    private async Task ExportCapture()
    {
        LogicAnalyzerCapture? selectedCapture = capture;
        if (selectedCapture is null || TopLevel.GetTopLevel(this) is not TopLevel owner)
            return;
        try
        {
            using IStorageFile? selectedFile = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Export captured digital signals",
                SuggestedFileName = "sd-nes-trace.csv",
                DefaultExtension = "csv",
                FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }]
            });
            if (selectedFile is null || disposed)
                return;
            string path = selectedFile.TryGetLocalPath() ?? throw new NotSupportedException("Choose a local export path.");
            using FileStream output = File.Open(path, FileMode.CreateNew, FileAccess.Write);
            selectedCapture.WriteCsv(output);
            message.Text = $"Exported {selectedFile.Name}.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            message.Text = exception.Message;
        }
    }

    private static LogicAnalyzerLane SelectedLane(ComboBox selection, TextBox bitNumber)
    {
        string signal = (string)selection.SelectedItem!;
        if (string.IsNullOrWhiteSpace(bitNumber.Text))
            return new LogicAnalyzerLane(signal);
        if (!int.TryParse(bitNumber.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int bit))
            throw new ArgumentException("A lane bit must be a decimal bit number.");
        return new LogicAnalyzerLane(signal, bit);
    }

    private static uint ParseHex(TextBox entry, string field)
    {
        if (uint.TryParse(entry.Text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
            return value;
        throw new ArgumentException($"Enter a hexadecimal trigger {field}.");
    }

    private static TextBlock Label(string text) => new() { Text = text, VerticalAlignment = VerticalAlignment.Center };

    private static WrapPanel Row(params Control[] controls)
    {
        var row = new WrapPanel { ItemSpacing = 8, LineSpacing = 5 };
        foreach (Control control in controls)
            row.Children.Add(control);
        return row;
    }

    public void Dispose()
    {
        disposed = true;
        capture?.Dispose();
    }
}
