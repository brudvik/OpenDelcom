using OpenDelcom.Messaging;

namespace OpenDelcom.Commands;

/// <summary>
/// Shows exactly the given colors as steady light. Every other color turns off, and flashing stops on all colors.
/// </summary>
/// <param name="Colors">The colors to show. <see cref="LightColors.None"/> turns the light off.</param>
public sealed record SetColorCommand(LightColors Colors) : IDelcomCommand;

/// <summary>Turns the given colors on without changing the others.</summary>
/// <param name="Colors">The colors to turn on.</param>
public sealed record TurnOnCommand(LightColors Colors) : IDelcomCommand;

/// <summary>Turns the given colors off and stops their flashing, without changing the others.</summary>
/// <param name="Colors">The colors to turn off.</param>
public sealed record TurnOffCommand(LightColors Colors) : IDelcomCommand;

/// <summary>Turns every LED off, stops all flashing and stops the buzzer.</summary>
public sealed record TurnOffAllCommand : IDelcomCommand
{
    /// <summary>Gets a shared instance. The command has no parameters.</summary>
    public static TurnOffAllCommand Instance { get; } = new();
}

/// <summary>
/// Makes the given colors flash in sync. Other colors are not changed.
/// </summary>
/// <param name="Colors">The colors to flash.</param>
/// <param name="OnTime">How long the LED is on in each cycle, 13 ms – 3.26 s.</param>
/// <param name="OffTime">How long the LED is off in each cycle, 13 ms – 3.26 s. <see langword="null"/> uses <paramref name="OnTime"/>.</param>
public sealed record FlashCommand(LightColors Colors, TimeSpan OnTime, TimeSpan? OffTime = null) : IDelcomCommand;

/// <summary>
/// Shows the given colors one at a time in a repeating sequence (green → red → yellow/blue).
/// Colors that are not included are turned off.
/// </summary>
/// <param name="Colors">The colors to cycle through.</param>
/// <param name="StepTime">How long each color is shown. Step × (number of colors − 1) must not exceed 3.26 s.</param>
public sealed record CycleColorsCommand(LightColors Colors, TimeSpan StepTime) : IDelcomCommand;

/// <summary>Stops flashing or cycling on the given colors. Each color keeps its current steady state.</summary>
/// <param name="Colors">The colors to stop flashing.</param>
public sealed record StopFlashingCommand(LightColors Colors) : IDelcomCommand;

/// <summary>
/// Sets the brightness of the given colors using pulse-width modulation.
/// Not supported by every firmware; unsupported devices ignore it.
/// </summary>
/// <param name="Colors">The colors to change.</param>
/// <param name="Percent">The brightness, 0–100.</param>
public sealed record SetBrightnessCommand(LightColors Colors, int Percent) : IDelcomCommand;

/// <summary>Sounds the buzzer, on models that have one. Models without a buzzer ignore it.</summary>
/// <param name="FrequencyHz">The tone frequency, 16–3906 Hz.</param>
/// <param name="OnTime">The length of each beep, 50 ms – 12.75 s. <see langword="null"/> means 200 ms.</param>
/// <param name="OffTime">The pause between beeps, 0 – 12.75 s. <see langword="null"/> means 100 ms.</param>
/// <param name="Repeat">The number of beeps, 0–255. 0 beeps until a <see cref="StopBuzzerCommand"/>.</param>
public sealed record BeepCommand(int FrequencyHz = 2000, TimeSpan? OnTime = null, TimeSpan? OffTime = null, int Repeat = 1) : IDelcomCommand;

/// <summary>Stops the buzzer.</summary>
public sealed record StopBuzzerCommand : IDelcomCommand
{
    /// <summary>Gets a shared instance. The command has no parameters.</summary>
    public static StopBuzzerCommand Instance { get; } = new();
}

/// <summary>
/// Sends a raw feature report, for device commands that have no dedicated command type.
/// Build the report with <see cref="Protocol.DelcomProtocol"/>.
/// </summary>
/// <param name="Report">The report. Byte 0 is the major command.</param>
public sealed record SendReportCommand(ReadOnlyMemory<byte> Report) : IDelcomCommand;
