using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using SDNES.Cartridges;
using SDNES.Observation;
using SDNES.Presentation;

namespace SDNES.Desktop;

internal sealed class GameWindow : Window
{
    private readonly NesMachine machine = new();
    private readonly Image display = new() { Stretch = Stretch.Uniform, Focusable = true };
    private readonly TextBlock cartridgeLabel = new() { Text = "No cartridge loaded" };
    private readonly TextBlock machineStatus = new();
    private readonly TextBlock audioStatus = new() { Text = "Audio off" };
    private readonly TextBlock presentationLoss = new() { IsVisible = false, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock controllerStatus = new() { Text = "Player 1 · No buttons held" };
    private readonly TextBlock message = new() { TextWrapping = TextWrapping.Wrap };
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private readonly HashSet<Key> heldKeys = [];
    private readonly Button load = new() { Content = "Load cartridge…" };
    private readonly Button power;
    private readonly Button run;
    private readonly Button reset;
    private readonly Button stepEdge;
    private readonly Button stepCpu;
    private readonly Button stepDot;
    private readonly ComboBox speed = new()
    {
        ItemsSource = new[] { "Uncapped", "1M edges/s", "1,000 edges/s", "1 edge/s", "Custom pacing" },
        SelectedIndex = 0
    };
    private WorkbenchWindow? workbench;
    private readonly GamePaletteControls paletteControls;
    private WriteableBitmap? bitmap;
    private DisplayFrame? displayedFrame;
    private ObservationReader<VideoEvent>? video;
    private VideoFrameAssembler? frameAssembler;
    private NtscAudioPlayback? audio;
    private WindowsAudioOutput? windowsAudio;
    private GameControllerInput? controller;
    private long submittedAudioSamples;
    private ulong droppedVideoRecords;
    private ulong omittedDisplayFrames;
    private ulong droppedDacRecords;
    private ulong skippedPcmSamples;
    private ulong audioQueueOverruns;
    private bool showingPacing;
    private bool closed;

    public GameWindow(string? initialImage)
    {
        Title = "SD-NES";
        Width = 820;
        Height = 730;
        MinWidth = 560;
        MinHeight = 490;

        power = MakeButton("Power on", TogglePower);
        run = MakeButton("Run", ToggleRun);
        reset = MakeButton("Reset", () => machine.QueueReset());
        stepEdge = MakeButton("Step edge", () => machine.StepEdges(1));
        stepCpu = MakeButton("Step CPU", () => machine.StepCpuCycle());
        stepDot = MakeButton("Step PPU", () => machine.StepPpuDot());
        load.Click += PickCartridge;

        speed.SelectionChanged += (_, _) =>
        {
            if (!showingPacing && speed.SelectedIndex is >= 0 and < 4)
            {
                ApplyControl(() => machine.SetPacing(speed.SelectedIndex switch
                {
                    1 => 1_000_000, 2 => 1_000, 3 => 1, _ => null
                }));
            }
        };
        var toolbar = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        foreach (Control control in new Control[] { load, power, run, reset, stepEdge, stepCpu, stepDot, speed,
                     MakeButton("Workbench…", OpenWorkbench) })
            toolbar.Children.Add(control);

        RenderOptions.SetBitmapInterpolationMode(display, BitmapInterpolationMode.None);
        var page = new DockPanel { Margin = new Thickness(16) };
        var header = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        header.Children.Add(cartridgeLabel);
        header.Children.Add(toolbar);
        paletteControls = new GamePaletteControls(this, message);
        paletteControls.PaletteChanged += RedrawDisplayedFrame;
        paletteControls.GotFocus += (_, _) => ReleaseController();
        header.Children.Add(paletteControls);
        DockPanel.SetDock(header, Dock.Top);
        page.Children.Add(header);

        var footer = new StackPanel { Spacing = 4, Margin = new Thickness(0, 12, 0, 0) };
        footer.Children.Add(machineStatus);
        footer.Children.Add(new TextBlock { Text = "Player 1 · Arrows: move   Z: A   X: B   Enter: Start   Right Shift: Select", TextWrapping = TextWrapping.Wrap });
        footer.Children.Add(controllerStatus);
        footer.Children.Add(audioStatus);
        footer.Children.Add(presentationLoss);
        footer.Children.Add(message);
        DockPanel.SetDock(footer, Dock.Bottom);
        page.Children.Add(footer);
        var screen = new Border { Background = Brushes.Black, Child = display };
        screen.PointerPressed += (_, _) => display.Focus();
        page.Children.Add(screen);
        Content = page;

        AddHandler(KeyDownEvent, PressControllerKey, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, ReleaseControllerKey, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => ReleaseController();
        Opened += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(initialImage))
                ApplyControl(() =>
                {
                    using FileStream stream = File.OpenRead(initialImage);
                    LoadCartridge(stream, Path.GetFileName(initialImage));
                });
            refresh.Start();
        };
        refresh.Tick += (_, _) => RefreshPresentation();
        Closed += (_, _) =>
        {
            closed = true;
            refresh.Stop();
            workbench?.Close();
            ClosePresentation();
            machine.Dispose();
        };
        ShowMachineState(machine.GetControlSnapshot());
    }

    private Button MakeButton(string label, Action action)
    {
        var button = new Button { Content = label };
        button.Click += (_, _) => ApplyControl(action);
        return button;
    }

    private void OpenWorkbench()
    {
        if (workbench is not null)
        {
            workbench.Activate();
            return;
        }

        workbench = new WorkbenchWindow(machine, TogglePower, ToggleRun);
        workbench.Closed += (_, _) => workbench = null;
        workbench.Show(this);
    }

    private async void PickCartridge(object? sender, RoutedEventArgs args)
    {
        load.IsEnabled = false;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Load a local NROM cartridge",
                FileTypeFilter = [new FilePickerFileType("NES cartridge") { Patterns = ["*.nes"] }]
            });
            if (closed || files.Count == 0)
                return;

            using IStorageFile file = files[0];
            await using Stream stream = await file.OpenReadAsync();
            if (!closed)
                LoadCartridge(stream, file.Name);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or NotSupportedException)
        {
            message.Text = exception.Message;
        }
        finally
        {
            load.IsEnabled = true;
            if (!closed)
                ShowMachineState(machine.GetControlSnapshot());
        }
    }

    private void LoadCartridge(Stream stream, string name)
    {
        NromCartridge cartridge = CartridgeImageLoader.Load(stream);
        machine.PowerOff();
        ClosePresentation();
        machine.InsertCartridge(cartridge);
        cartridgeLabel.Text = $"{name} · {cartridge.Variant} · {cartridge.Mirroring} mirroring";
        message.Text = "";
        PowerOn();
    }

    private void TogglePower()
    {
        if (machine.GetState().PowerState == MachinePowerState.Off)
            PowerOn();
        else
        {
            machine.PowerOff();
            ClosePresentation();
        }
    }

    private void PowerOn()
    {
        machine.PowerOn();
        frameAssembler = new VideoFrameAssembler();
        video = machine.OpenVideoReader((VideoFrameAssembler.Width * VideoFrameAssembler.Height + 1) * 3);
        audio = new NtscAudioPlayback(machine, capacity: 4096);
        controller = new GameControllerInput(machine, 1);
        if (OperatingSystem.IsWindows())
        {
            try
            {
                windowsAudio = new WindowsAudioOutput();
                audioStatus.Text = "Windows audio ready";
            }
            catch (Exception exception) when (exception is NAudio.MmException or InvalidOperationException)
            {
                audioStatus.Text = $"Audio device unavailable. {exception.Message}";
            }
        }
        else
            audioStatus.Text = "Device audio is available on Windows in this build.";
    }

    private void ToggleRun()
    {
        if (machine.GetState().PowerState == MachinePowerState.Running)
        {
            machine.Pause();
            ClearDeviceAudio();
        }
        else
            machine.Start();
    }

    private void RefreshPresentation()
    {
        MachineControlSnapshot snapshot = machine.GetControlSnapshot();
        if (video is not null && frameAssembler is not null)
        {
            ObservationBatch<VideoEvent> batch = video.ReadAvailable();
            droppedVideoRecords = batch.DroppedCount;
            IReadOnlyList<DisplayFrame> frames = frameAssembler.AcceptVideoBatch(batch);
            if (frames.Count != 0)
            {
                omittedDisplayFrames += (ulong)(frames.Count - 1);
                displayedFrame = frames[^1];
                RedrawDisplayedFrame();
            }
        }

        if (audio is not null)
        {
            AudioPlaybackBatch pcm = audio.ReadAvailable();
            droppedDacRecords = pcm.DroppedCount;
            skippedPcmSamples += pcm.SkippedBacklogSamples;
            if (OperatingSystem.IsWindows() && windowsAudio is not null)
            {
                if (pcm.Discontinuity)
                    ClearDeviceAudio();
                if (snapshot.State.PowerState == MachinePowerState.Running && pcm.Samples.Count != 0 &&
                    windowsAudio is not null)
                {
                    try
                    {
                        if (windowsAudio.EnqueueSamples(pcm.Samples))
                            audioQueueOverruns++;
                        submittedAudioSamples += pcm.Samples.Count;
                        audioStatus.Text = $"Windows audio · {submittedAudioSamples:N0} PCM samples submitted";
                    }
                    catch (Exception exception) when (exception is NAudio.MmException or InvalidOperationException)
                    {
                        ReportAudioFailure(exception);
                    }
                }
            }
        }

        ShowPresentationLoss();
        ShowMachineState(snapshot);
    }

    private void ShowPresentationLoss()
    {
        var losses = new List<string>();
        if (droppedVideoRecords != 0)
            losses.Add($"Video records dropped {droppedVideoRecords:N0}");
        if (omittedDisplayFrames != 0)
            losses.Add($"Display frames omitted {omittedDisplayFrames:N0}");
        if (droppedDacRecords != 0)
            losses.Add($"DAC records dropped {droppedDacRecords:N0}");
        if (skippedPcmSamples != 0)
            losses.Add($"Stale PCM samples skipped {skippedPcmSamples:N0}");
        if (audioQueueOverruns != 0)
            losses.Add($"Windows audio queue overruns {audioQueueOverruns:N0}");
        presentationLoss.Text = string.Join(" · ", losses);
        presentationLoss.IsVisible = losses.Count != 0;
    }

    private unsafe void RedrawDisplayedFrame()
    {
        if (displayedFrame is not DisplayFrame frame)
            return;

        IReadOnlyList<uint> colors = frame.MapColors(paletteControls.SelectedPalette);
        bitmap ??= new WriteableBitmap(new PixelSize(VideoFrameAssembler.Width, VideoFrameAssembler.Height),
            new Vector(96, 96), PixelFormats.Bgra8888, AlphaFormat.Opaque);
        using (ILockedFramebuffer framebuffer = bitmap.Lock())
        {
            for (int y = 0; y < VideoFrameAssembler.Height; y++)
            {
                var row = new Span<uint>((byte*)framebuffer.Address + y * framebuffer.RowBytes, VideoFrameAssembler.Width);
                for (int x = 0; x < row.Length; x++)
                    row[x] = colors[y * VideoFrameAssembler.Width + x];
            }
        }
        display.Source = bitmap;
        display.InvalidateVisual();
    }

    private void ShowMachineState(MachineControlSnapshot snapshot)
    {
        MachineState state = snapshot.State;
        bool paused = state.PowerState == MachinePowerState.Paused;
        bool running = state.PowerState == MachinePowerState.Running;
        power.IsEnabled = snapshot.CartridgeInserted;
        power.Content = state.PowerState == MachinePowerState.Off ? "Power on" : "Power off";
        run.IsEnabled = paused || running;
        run.Content = running ? "Pause" : "Run";
        reset.IsEnabled = paused || running;
        stepEdge.IsEnabled = stepCpu.IsEnabled = stepDot.IsEnabled = paused;
        showingPacing = true;
        speed.SelectedIndex = snapshot.TargetMasterEdgesPerSecond switch
        {
            null => 0, 1_000_000 => 1, 1_000 => 2, 1 => 3, _ => 4
        };
        showingPacing = false;
        machineStatus.Text = state.Fault is MachineFault fault
            ? $"Fault at edge {fault.AttemptedEdge:N0} · {fault.Access} · address {fault.Address:X4} · known mask {fault.KnownMask:X2}"
            : $"{state.PowerState} · Edge {state.Edge:N0} · CPU phase {state.CpuCyclePhase} · PPU {state.Scanline}:{state.Dot}"
                + (state.ResetAsserted ? " · Reset asserted" : "")
                + (snapshot.TargetMasterEdgesPerSecond is double rate ? $" · Target {rate:N0} edges/s" : "");
    }

    private void ApplyControl(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or NotSupportedException
            or UnauthorizedAccessException or InvalidOperationException)
        {
            message.Text = exception.Message;
        }
        ShowMachineState(machine.GetControlSnapshot());
    }

    private void PressControllerKey(object? sender, KeyEventArgs args)
    {
        ControllerButtons button = ButtonForKey(args.Key);
        if (controller is null || paletteControls.HasKeyboardFocus || button == ControllerButtons.None)
            return;
        if (heldKeys.Add(args.Key))
        {
            ApplyControl(() => ShowControllerInput(controller.SetButton(button, pressed: true), $"{button} pressed"));
        }
        args.Handled = true;
    }

    private void ReleaseControllerKey(object? sender, KeyEventArgs args)
    {
        if (controller is not null && heldKeys.Remove(args.Key))
        {
            ControllerButtons button = ButtonForKey(args.Key);
            ApplyControl(() => ShowControllerInput(controller.SetButton(button, pressed: false), $"{button} released"));
            args.Handled = true;
        }
    }

    private void ReleaseController()
    {
        if (!closed && controller is not null && heldKeys.Count != 0)
        {
            heldKeys.Clear();
            ApplyControl(() => ShowControllerInput(controller.ReleaseAll(), "Released all"));
        }
    }

    private void ClosePresentation()
    {
        heldKeys.Clear();
        controllerStatus.Text = "Player 1 · No buttons held";
        controller = null;
        video?.Dispose();
        video = null;
        frameAssembler = null;
        displayedFrame = null;
        audio?.Dispose();
        audio = null;
        if (OperatingSystem.IsWindows())
            windowsAudio?.Dispose();
        windowsAudio = null;
        submittedAudioSamples = 0;
        droppedVideoRecords = omittedDisplayFrames = droppedDacRecords = skippedPcmSamples = audioQueueOverruns = 0;
        ShowPresentationLoss();
        audioStatus.Text = "Audio off";
        display.Source = null;
        bitmap?.Dispose();
        bitmap = null;
    }

    private void ShowControllerInput(ScheduledInput input, string transition)
    {
        string held = input.Buttons == ControllerButtons.None ? "No buttons held" : input.Buttons.ToString();
        controllerStatus.Text = $"Player 1 · {held} · {transition} queued for edge {input.TargetEdge:N0}";
    }

    private void ClearDeviceAudio()
    {
        if (OperatingSystem.IsWindows() && windowsAudio is not null)
        {
            try { windowsAudio.Clear(); }
            catch (Exception exception) when (exception is NAudio.MmException or InvalidOperationException)
            {
                ReportAudioFailure(exception);
            }
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private void ReportAudioFailure(Exception exception)
    {
        WindowsAudioOutput? failedOutput = windowsAudio;
        windowsAudio = null;
        audioStatus.Text = $"Audio device stopped. {exception.Message}";
        failedOutput?.Dispose();
    }

    private static ControllerButtons ButtonForKey(Key key) => key switch
    {
        Key.Up => ControllerButtons.Up,
        Key.Down => ControllerButtons.Down,
        Key.Left => ControllerButtons.Left,
        Key.Right => ControllerButtons.Right,
        Key.Z => ControllerButtons.A,
        Key.X => ControllerButtons.B,
        Key.Enter => ControllerButtons.Start,
        Key.RightShift => ControllerButtons.Select,
        _ => ControllerButtons.None
    };
}
