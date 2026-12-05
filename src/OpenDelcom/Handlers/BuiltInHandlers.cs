using OpenDelcom.Commands;
using OpenDelcom.Messaging;
using OpenDelcom.Protocol;
using OpenDelcom.Queries;

namespace OpenDelcom.Handlers;

/// <summary>
/// Handlers for every built-in command and query. Each handler translates one message into
/// the feature reports described in <see cref="DelcomProtocol"/>.
/// </summary>
internal sealed class BuiltInHandlers :
    IDelcomCommandHandler<SetColorCommand>,
    IDelcomCommandHandler<TurnOnCommand>,
    IDelcomCommandHandler<TurnOffCommand>,
    IDelcomCommandHandler<TurnOffAllCommand>,
    IDelcomCommandHandler<FlashCommand>,
    IDelcomCommandHandler<CycleColorsCommand>,
    IDelcomCommandHandler<StopFlashingCommand>,
    IDelcomCommandHandler<SetBrightnessCommand>,
    IDelcomCommandHandler<BeepCommand>,
    IDelcomCommandHandler<StopBuzzerCommand>,
    IDelcomCommandHandler<SendReportCommand>,
    IDelcomQueryHandler<GetPortStateQuery, PortState>,
    IDelcomQueryHandler<GetFirmwareInfoQuery, FirmwareInfo>,
    IDelcomQueryHandler<ReadReportQuery, byte[]>
{
    /// <summary>Registers one shared instance for every built-in message type.</summary>
    /// <param name="registry">The registry to fill.</param>
    public static void RegisterAll(DelcomHandlerRegistry registry)
    {
        var h = new BuiltInHandlers();
        registry
            .Register<SetColorCommand>(h)
            .Register<TurnOnCommand>(h)
            .Register<TurnOffCommand>(h)
            .Register<TurnOffAllCommand>(h)
            .Register<FlashCommand>(h)
            .Register<CycleColorsCommand>(h)
            .Register<StopFlashingCommand>(h)
            .Register<SetBrightnessCommand>(h)
            .Register<BeepCommand>(h)
            .Register<StopBuzzerCommand>(h)
            .Register<SendReportCommand>(h)
            .Register<GetPortStateQuery, PortState>(h)
            .Register<GetFirmwareInfoQuery, FirmwareInfo>(h)
            .Register<ReadReportQuery, byte[]>(h);
    }

    /// <inheritdoc/>
    public void Handle(SetColorCommand command, IDelcomDeviceContext device)
    {
        LightColors colors = command.Colors & LightColors.All;
        device.SendReport(DelcomProtocol.SetFlashing(LightColors.All, LightColors.None));
        device.SendReport(DelcomProtocol.SetLeds(colors, LightColors.All & ~colors));
    }

    /// <inheritdoc/>
    public void Handle(TurnOnCommand command, IDelcomDeviceContext device) =>
        device.SendReport(DelcomProtocol.SetLeds(command.Colors & LightColors.All, LightColors.None));

    /// <inheritdoc/>
    public void Handle(TurnOffCommand command, IDelcomDeviceContext device)
    {
        LightColors colors = command.Colors & LightColors.All;
        device.SendReport(DelcomProtocol.SetFlashing(colors, LightColors.None));
        device.SendReport(DelcomProtocol.SetLeds(LightColors.None, colors));
    }

    /// <inheritdoc/>
    public void Handle(TurnOffAllCommand command, IDelcomDeviceContext device)
    {
        device.SendReport(DelcomProtocol.SetFlashing(LightColors.All, LightColors.None));
        device.SendReport(DelcomProtocol.SetLeds(LightColors.None, LightColors.All));
        device.SendReport(DelcomProtocol.SetBuzzer(false, 0, 0, 0, 0));
    }

    /// <inheritdoc/>
    public void Handle(FlashCommand command, IDelcomDeviceContext device)
    {
        LightColors colors = command.Colors & LightColors.All;
        byte on = DelcomProtocol.ToUnits(command.OnTime, DelcomProtocol.FlashTimeUnit, paramName: nameof(command.OnTime));
        byte off = DelcomProtocol.ToUnits(command.OffTime ?? command.OnTime, DelcomProtocol.FlashTimeUnit, paramName: nameof(command.OffTime));

        foreach (int pin in DelcomProtocol.GetPins(colors))
        {
            device.SendReport(DelcomProtocol.SetDutyCycle(pin, off, on));
            device.SendReport(DelcomProtocol.SetPhaseDelay(pin, 0));
        }

        device.SendReport(DelcomProtocol.SetLeds(colors, LightColors.None));
        device.SendReport(DelcomProtocol.SetFlashing(LightColors.None, colors));
        device.SendReport(DelcomProtocol.SynchronizeFlashing(colors));
    }

    /// <inheritdoc/>
    public void Handle(CycleColorsCommand command, IDelcomDeviceContext device)
    {
        LightColors colors = command.Colors & LightColors.All;
        int[] pins = DelcomProtocol.GetPins(colors).ToArray();
        if (pins.Length == 0)
        {
            Handle(new SetColorCommand(LightColors.None), device);
            return;
        }

        byte step = DelcomProtocol.ToUnits(command.StepTime, DelcomProtocol.FlashTimeUnit, paramName: nameof(command.StepTime));
        if (step * (pins.Length - 1) > DelcomProtocol.MaxUnits)
        {
            throw new ArgumentOutOfRangeException(nameof(command), command.StepTime, "The step time is too long for this number of colors.");
        }

        // Each color is on for one step and off while the others are shown; the phase delay staggers them.
        // A single color would never turn off with an off time of 0, so it gets an equal off time instead.
        byte off = pins.Length == 1 ? step : (byte)(step * (pins.Length - 1));

        device.SendReport(DelcomProtocol.SetFlashing(LightColors.All, LightColors.None));
        device.SendReport(DelcomProtocol.SetLeds(LightColors.None, LightColors.All & ~colors));
        for (int i = 0; i < pins.Length; i++)
        {
            device.SendReport(DelcomProtocol.SetDutyCycle(pins[i], off, step));
            device.SendReport(DelcomProtocol.SetPhaseDelay(pins[i], (byte)(i * step)));
        }

        device.SendReport(DelcomProtocol.SetLeds(colors, LightColors.None));
        device.SendReport(DelcomProtocol.SetFlashing(LightColors.None, colors));
        device.SendReport(DelcomProtocol.SynchronizeFlashing(colors));
    }

    /// <inheritdoc/>
    public void Handle(StopFlashingCommand command, IDelcomDeviceContext device) =>
        device.SendReport(DelcomProtocol.SetFlashing(command.Colors & LightColors.All, LightColors.None));

    /// <inheritdoc/>
    public void Handle(SetBrightnessCommand command, IDelcomDeviceContext device) =>
        device.SendReport(DelcomProtocol.SetPower(command.Colors & LightColors.All, command.Percent));

    /// <inheritdoc/>
    public void Handle(BeepCommand command, IDelcomDeviceContext device)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(command.Repeat, nameof(command.Repeat));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(command.Repeat, byte.MaxValue, nameof(command.Repeat));
        byte period = DelcomProtocol.FrequencyToBuzzerPeriod(command.FrequencyHz);
        byte on = DelcomProtocol.ToUnits(command.OnTime ?? TimeSpan.FromMilliseconds(200), DelcomProtocol.BuzzerTimeUnit, paramName: nameof(command.OnTime));
        byte off = DelcomProtocol.ToUnits(command.OffTime ?? TimeSpan.FromMilliseconds(100), DelcomProtocol.BuzzerTimeUnit, allowZero: true, paramName: nameof(command.OffTime));
        device.SendReport(DelcomProtocol.SetBuzzer(true, period, (byte)command.Repeat, on, off));
    }

    /// <inheritdoc/>
    public void Handle(StopBuzzerCommand command, IDelcomDeviceContext device) =>
        device.SendReport(DelcomProtocol.SetBuzzer(false, 0, 0, 0, 0));

    /// <inheritdoc/>
    public void Handle(SendReportCommand command, IDelcomDeviceContext device) =>
        device.SendReport(command.Report.Span);

    /// <inheritdoc/>
    public PortState Handle(GetPortStateQuery query, IDelcomDeviceContext device)
    {
        Span<byte> buffer = stackalloc byte[DelcomProtocol.ReportLength];
        device.ReadReport(DelcomProtocol.ReadPortsReportId, buffer);
        return DelcomProtocol.ParsePorts(buffer);
    }

    /// <inheritdoc/>
    public FirmwareInfo Handle(GetFirmwareInfoQuery query, IDelcomDeviceContext device)
    {
        Span<byte> buffer = stackalloc byte[DelcomProtocol.ReportLength];
        device.ReadReport(DelcomProtocol.ReadFirmwareReportId, buffer);
        return DelcomProtocol.ParseFirmware(buffer);
    }

    /// <inheritdoc/>
    public byte[] Handle(ReadReportQuery query, IDelcomDeviceContext device)
    {
        byte[] buffer = new byte[DelcomProtocol.ReportLength];
        int count = device.ReadReport(query.ReportId, buffer);
        return buffer[..count];
    }
}
