using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Desktop;

internal sealed class WorkbenchWindow : Window
{
    private const int MemoryPageSize = 256;
    private readonly NesMachine machine;
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMilliseconds(120) };
    private readonly TextBlock edgeStatus = new();
    private readonly TextBlock commandError = new();
    private readonly TextBlock speedStatus = new();
    private readonly CheckBox faultedLive = new() { Content = "Inspect live hardware (potentially partially settled)", IsVisible = false };
    private readonly Button run;
    private readonly Button power;
    private readonly Button reset;
    private readonly Button[] stepButtons;
    private readonly Dictionary<string, (TextBlock Value, StackPanel Bits)> panelReadouts = new();
    private readonly ComboBox explorerComponent = new();
    private readonly TextBox explorerSignals = ReadOnlyText();
    private readonly ComboBox memoryRegion = new() { ItemsSource = Enum.GetValues<MemoryRegion>(), SelectedIndex = 0 };
    private readonly TextBox memoryOffset = new() { Text = "0", Width = 76 };
    private readonly TextBlock memoryStatus = new();
    private readonly TextBox memoryBytes = ReadOnlyText();
    private readonly TraceInstrument trace;
    private readonly TabControl instruments;

    public WorkbenchWindow(NesMachine machine, Action togglePower, Action toggleRun)
    {
        this.machine = machine;
        Title = "SD-NES Workbench";
        Width = 950;
        Height = 660;
        MinWidth = 660;
        MinHeight = 470;

        // Both control surfaces use the same power and run actions so the game
        // window opens fresh playback readers on power-on and clears PCM on pause.
        run = Command("Run", toggleRun);
        power = Command("Power on", togglePower);
        reset = Command("Reset", () => machine.QueueReset());
        stepButtons =
        [
            Command("Step edge", () => machine.StepEdges(1)),
            Command("Step CPU", () => machine.StepCpuCycle()),
            Command("Step PPU", () => machine.StepPpuDot())
        ];
        var pacing = new TextBox { Width = 110, PlaceholderText = "Uncapped" };
        Button setPacing = Command("Set edges/s", () =>
        {
            if (string.IsNullOrWhiteSpace(pacing.Text))
                machine.SetPacing(null);
            else if (double.TryParse(pacing.Text, CultureInfo.InvariantCulture, out double rate))
                machine.SetPacing(rate);
            else
                throw new ArgumentException("Enter a positive edge rate, or leave it blank for uncapped.");
        });
        var controls = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        Control[] transportControls = [power, run, reset, ..stepButtons, pacing, setPacing];
        foreach (Control control in transportControls)
            controls.Children.Add(control);

        trace = new TraceInstrument(machine);
        instruments = new TabControl
        {
            ItemsSource = new TabItem[]
            {
                new() { Header = "Front panel", Content = BuildFrontPanel() },
                new() { Header = "Hardware explorer", Content = BuildExplorer() },
                new() { Header = "Physical memory", Content = BuildMemoryInspector() },
                new() { Header = "Logic analyzer", Content = new ScrollViewer { Content = trace } }
            },
            SelectedIndex = 0
        };
        instruments.SelectionChanged += (_, args) =>
        {
            if (ReferenceEquals(args.Source, instruments))
                RefreshReadouts();
        };

        var header = new StackPanel { Spacing = 5, Margin = new Thickness(0, 0, 0, 10) };
        foreach (Control item in new Control[] { controls, edgeStatus, faultedLive, speedStatus, commandError })
            header.Children.Add(item);
        var layout = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(header, Dock.Top);
        layout.Children.Add(header);
        layout.Children.Add(instruments);
        Content = layout;

        refresh.Tick += (_, _) => RefreshReadouts();
        Opened += (_, _) =>
        {
            RefreshReadouts();
            refresh.Start();
        };
        Closed += (_, _) =>
        {
            refresh.Stop();
            trace.Dispose();
        };
    }

    private Control BuildFrontPanel()
    {
        var panel = new StackPanel { Spacing = 8, Margin = new Thickness(10) };
        (string Label, string SignalId)[] pins =
        [
            ("Master clock", "Board.MasterClock"), ("/RESET", "Board.ResetN"),
            ("M2", "Rp2A03G.M2"), ("R/W", "Rp2A03G.Read"), ("/NMI", "Rp2A03G.NmiN"),
            ("CPU address", "Board.CpuAddress"), ("CPU data", "Board.CpuData"),
            ("PC", "Rp2A03G.PC"), ("A", "Rp2A03G.A"), ("X", "Rp2A03G.X"), ("Y", "Rp2A03G.Y"),
            ("P", "Rp2A03G.P"), ("SP", "Rp2A03G.SP"), ("PPU v", "Rp2C02G.v"), ("PPU t", "Rp2C02G.t")
        ];
        foreach ((string label, string signalId) in pins)
        {
            var value = new TextBlock { Width = 55, FontFamily = FontFamily.Parse("monospace") };
            var bits = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            panelReadouts.Add(signalId, (value, bits));
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            row.Children.Add(new TextBlock { Text = label, Width = 100 });
            row.Children.Add(value);
            row.Children.Add(bits);
            panel.Children.Add(row);
        }
        panel.Children.Add(new TextBlock { Text = "1 / 0: raw level    ?: unknown    r: retained    !: contention" });
        return new ScrollViewer { Content = panel };
    }

    private Control BuildExplorer()
    {
        HardwareExplorerSnapshot snapshot = HardwareExplorerSnapshot.Capture(machine);
        explorerComponent.ItemsSource = snapshot.Sections.Select(section => section.Label).ToArray();
        explorerComponent.SelectedIndex = 0;
        return StackAbove(explorerComponent, explorerSignals);
    }

    private Control BuildMemoryInspector()
    {
        var selectors = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        selectors.Children.Add(memoryRegion);
        selectors.Children.Add(new TextBlock { Text = "Chip offset ($hex)", VerticalAlignment = VerticalAlignment.Center });
        selectors.Children.Add(memoryOffset);
        selectors.Children.Add(Command("Previous", () => MoveMemoryPage(-MemoryPageSize)));
        selectors.Children.Add(Command("Next", () => MoveMemoryPage(MemoryPageSize)));
        selectors.Children.Add(memoryStatus);
        memoryRegion.SelectionChanged += (_, _) => memoryOffset.Text = "0";
        return StackAbove(selectors, memoryBytes);
    }

    private void RefreshReadouts()
    {
        MachineControlSnapshot control = machine.GetControlSnapshot();
        MachineState state = control.State;
        edgeStatus.Text = state.Fault is MachineFault fault
            ? $"Fault at edge {fault.AttemptedEdge:N0} · completed edge {fault.LastCompletedEdge:N0} · {fault.Access} · address {fault.Address:X4}\n"
                + $"{fault.Sample.SignalId} · value {fault.Sample.Value:X2} · driven {fault.Sample.DrivenMask:X2} · known {fault.KnownMask:X2} · conflict {fault.Sample.ConflictMask:X2} · undefined {fault.Sample.UndefinedMask:X2}"
            : $"{state.PowerState} · Edge {state.Edge:N0} · CPU phase {state.CpuCyclePhase} · PPU {state.Scanline}:{state.Dot}";
        faultedLive.IsVisible = state.PowerState == MachinePowerState.Faulted;
        if (!faultedLive.IsVisible)
            faultedLive.IsChecked = false;
        speedStatus.Text = control.TargetMasterEdgesPerSecond is double rate ? $"Target {rate:N0} edges/s" : "Target uncapped";
        bool paused = state.PowerState == MachinePowerState.Paused;
        bool running = state.PowerState == MachinePowerState.Running;
        run.IsEnabled = reset.IsEnabled = paused || running;
        run.Content = running ? "Pause" : "Run";
        power.Content = state.PowerState == MachinePowerState.Off ? "Power on" : "Power off";
        power.IsEnabled = control.CartridgeInserted || state.PowerState != MachinePowerState.Off;
        foreach (Button step in stepButtons)
            step.IsEnabled = paused;

        switch (instruments.SelectedIndex)
        {
            case 0: ReadFrontPanel(); break;
            case 1: ReadExplorer(); break;
            case 2: ReadMemoryPage(); break;
        }
        trace.ReadCapture();
    }

    private void ReadFrontPanel()
    {
        string[] signalIds = panelReadouts.Keys.ToArray();
        MachineSnapshot? snapshot = InspectLiveFault ? null : machine.GetSnapshot(signalIds);
        IReadOnlyDictionary<string, SignalReading> readings = snapshot?.Signals ?? machine.InspectFaultedHardware(signalIds).Signals;
        foreach (SignalDescription signal in machine.GetSignalDescriptions())
        {
            if (!panelReadouts.TryGetValue(signal.Id, out var row))
                continue;
            DigitalReadout readout = DigitalReadout.FromSignal(signal,
                readings.TryGetValue(signal.Id, out SignalReading reading) ? reading : null);
            row.Value.Text = snapshot?.UnavailableSignalIds.Contains(signal.Id) == true ? "N/A"
                : readout.HexadecimalValue is string hex ? $"${hex}" : "—";
            row.Bits.Children.Clear();
            foreach (SignalIndicator bit in readout.Indicators)
            {
                string label = bit.High is bool high ? high ? "1" : "0" : "?";
                if (bit.Contended)
                    label += "!";
                else if (bit.Driven == false && bit.High.HasValue)
                    label += "r";
                row.Bits.Children.Add(new Border
                {
                    Width = 25,
                    CornerRadius = new CornerRadius(4),
                    Background = bit.Contended ? Brushes.DarkRed : bit.High == true ? Brushes.DarkGreen : Brushes.DimGray,
                    Child = new TextBlock { Text = label, HorizontalAlignment = HorizontalAlignment.Center }
                });
            }
        }
    }

    private void ReadExplorer()
    {
        HardwareExplorerSnapshot snapshot = HardwareExplorerSnapshot.Capture(machine, InspectLiveFault);
        int index = explorerComponent.SelectedIndex;
        if (index >= 0)
        {
            HardwareExplorerSection section = snapshot.Sections[index];
            var text = new StringBuilder(snapshot.LiveFault is MachineFault fault
                ? $"Live hardware after attempted edge {fault.AttemptedEdge:N0} · potentially partially settled\n"
                : $"Settled edge {snapshot.State.Edge:N0}\n");
            if (section.ModelingNote is not null)
                text.AppendLine(section.ModelingNote);
            if (section.MemoryRegions.Count != 0)
                text.AppendLine($"Physical storage · {string.Join(", ", section.MemoryRegions)}");
            foreach (HardwareExplorerSignal signal in section.Signals)
            {
                DigitalReadout readout = DigitalReadout.FromSignal(signal.Description, signal.Reading);
                string value = readout.HexadecimalValue ?? (snapshot.State.PowerState == MachinePowerState.Faulted
                    && snapshot.LiveFault is null ? "unavailable" : "—");
                text.Append($"{signal.Description.Id,-44} {value,-11} {signal.Description.Kind}");
                if (signal.Description.Direction is SignalDirection direction)
                    text.Append($" · {direction}");
                if (signal.Description.ActiveLow)
                    text.Append(" · active low");
                if (signal.Reading is SignalReading reading && signal.Description.Kind != SignalKind.RegisterOrCounter)
                    text.Append($" · drive {reading.DrivenMask:X} known {reading.KnownMask:X} conflict {reading.ConflictMask:X}");
                text.AppendLine();
            }
            explorerSignals.Text = text.ToString();
        }
    }

    private void ReadMemoryPage()
    {
        try
        {
            MemoryRegion region = (MemoryRegion)memoryRegion.SelectedItem!;
            int offset = ParseMemoryOffset();
            PhysicalMemoryPage page = ReadMemoryRange(region, offset);
            memoryStatus.Text = page.IsPartiallySettled
                ? $"Attempted edge {page.Edge:N0} · potentially partially settled · {page.RegionCapacity:N0} bytes"
                : $"Edge {page.Edge:N0} · {page.RegionCapacity:N0} bytes";
            memoryBytes.Text = string.Join(Environment.NewLine, page.Rows.Select(row =>
                $"${row.ChipOffset:X4}  {string.Join(" ", row.Bytes.Select(value => value.ToString("X2")))}"));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            memoryBytes.Text = "";
            memoryStatus.Text = exception.Message;
        }
    }

    private PhysicalMemoryPage ReadMemoryRange(MemoryRegion region, int offset)
    {
        PhysicalMemoryRead bounds = ReadMemoryBounds(region);
        if (offset >= bounds.RegionCapacity)
            throw new ArgumentException($"Offset must be below ${bounds.RegionCapacity:X}.");
        return PhysicalMemoryPage.Capture(machine, region, offset, Math.Min(MemoryPageSize, bounds.RegionCapacity - offset), InspectLiveFault);
    }

    private int ParseMemoryOffset()
    {
        if (!int.TryParse(memoryOffset.Text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int offset)
            || offset < 0)
            throw new ArgumentException("Enter a nonnegative hexadecimal chip offset.");
        return offset;
    }

    private void MoveMemoryPage(int distance)
    {
        int offset = ParseMemoryOffset();
        PhysicalMemoryRead bounds = ReadMemoryBounds((MemoryRegion)memoryRegion.SelectedItem!);
        int lastPageStart = Math.Max(0, (bounds.RegionCapacity - 1) / MemoryPageSize * MemoryPageSize);
        memoryOffset.Text = Math.Clamp((long)offset + distance, 0, lastPageStart).ToString("X");
    }

    private bool InspectLiveFault => faultedLive.IsVisible && faultedLive.IsChecked == true;

    private PhysicalMemoryRead ReadMemoryBounds(MemoryRegion region) => InspectLiveFault
        ? machine.InspectFaultedPhysicalMemory(region, 0, 0) : machine.InspectPhysicalMemory(region, 0, 0);

    private Button Command(string label, Action command)
    {
        var button = new Button { Content = label };
        button.Click += (_, _) =>
        {
            try
            {
                command();
                commandError.Text = "";
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                commandError.Text = exception.Message;
            }
            RefreshReadouts();
        };
        return button;
    }

    private static TextBox ReadOnlyText() => new()
    {
        IsReadOnly = true, AcceptsReturn = true, FontFamily = FontFamily.Parse("monospace")
    };

    private static DockPanel StackAbove(Control top, Control content)
    {
        var panel = new DockPanel { Margin = new Thickness(10) };
        DockPanel.SetDock(top, Dock.Top);
        panel.Children.Add(top);
        panel.Children.Add(content);
        return panel;
    }
}
