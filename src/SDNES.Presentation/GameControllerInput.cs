namespace SDNES.Presentation;

/// <summary>Turns one game view's button transitions into complete pad states for one port.</summary>
public sealed class GameControllerInput
{
    private readonly NesMachine machine;
    private readonly int port;
    private ControllerButtons heldButtons;

    public GameControllerInput(NesMachine machine, int port)
    {
        ArgumentNullException.ThrowIfNull(machine);
        if (port is not (1 or 2))
            throw new ArgumentOutOfRangeException(nameof(port));

        this.machine = machine;
        this.port = port;
    }

    public ScheduledInput SetButton(ControllerButtons button, bool pressed)
    {
        int bit = (byte)button;
        if (bit == 0 || (bit & (bit - 1)) != 0)
            throw new ArgumentOutOfRangeException(nameof(button), "Select one NES button.");

        ControllerButtons nextButtons = pressed ? heldButtons | button : heldButtons & ~button;
        return QueuePadState(nextButtons);
    }

    public ScheduledInput ReleaseAll() => QueuePadState(ControllerButtons.None);

    private ScheduledInput QueuePadState(ControllerButtons buttons)
    {
        // The shared machine chooses the edge and admission order. Keep our held
        // mask only after it accepts this input.
        ScheduledInput input = machine.QueueControllerButtons(port, buttons);
        heldButtons = buttons;
        return input;
    }
}
