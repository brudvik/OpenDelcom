using OpenDelcom.Messaging;
using OpenDelcom.Transport;

namespace OpenDelcom.Events;

/// <summary>
/// The base type of every event published on <see cref="DelcomLight.Events"/> and
/// <see cref="DelcomDeviceManager.Events"/>.
/// </summary>
/// <remarks>
/// Events are immutable facts about something that has already happened. Use pattern matching or
/// <see cref="DelcomEventBusExtensions.On{TEvent}"/> to react to specific event types.
/// </remarks>
/// <param name="DeviceId">The ID of the device the event concerns (see <see cref="DelcomLight.Id"/>).</param>
/// <param name="Timestamp">When the event happened (or was detected).</param>
public abstract record DelcomEvent(string DeviceId, DateTimeOffset Timestamp);

/// <summary>A device was plugged in and opened by a <see cref="DelcomDeviceManager"/>.</summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the device was detected.</param>
/// <param name="Device">The HID collection of the device.</param>
/// <param name="Firmware">The device's firmware information, or <see langword="null"/> when it could not be read.</param>
public sealed record DeviceConnectedEvent(string DeviceId, DateTimeOffset Timestamp, HidDeviceInfo Device, FirmwareInfo? Firmware)
    : DelcomEvent(DeviceId, Timestamp);

/// <summary>A device was unplugged or stopped responding.</summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the loss was detected.</param>
/// <param name="Reason">The error that revealed the loss, or <see langword="null"/> when the device simply disappeared.</param>
public sealed record DeviceDisconnectedEvent(string DeviceId, DateTimeOffset Timestamp, Exception? Reason)
    : DelcomEvent(DeviceId, Timestamp);

/// <summary>
/// The LEDs changed: a color turned on or off, or started or stopped flashing.
/// Raised after commands and, while monitoring runs, when another program changes the light.
/// </summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the change was detected.</param>
/// <param name="Previous">The previous visible state, or <see langword="null"/> when this is the first known state.</param>
/// <param name="Current">The new visible state.</param>
/// <param name="Ports">The raw port state read from the device when the change was detected.</param>
public sealed record LightStateChangedEvent(string DeviceId, DateTimeOffset Timestamp, LightState? Previous, LightState Current, PortState Ports)
    : DelcomEvent(DeviceId, Timestamp)
{
    /// <summary>Gets the colors that are visible (steady or flashing) now but were not before.</summary>
    public LightColors TurnedOn => Current.Active & ~(Previous?.Active ?? LightColors.None);

    /// <summary>Gets the colors that were visible before but are not now.</summary>
    public LightColors TurnedOff => (Previous?.Active ?? LightColors.None) & ~Current.Active;
}

/// <summary>The push button was pressed. Requires monitoring (<see cref="DelcomLight.StartMonitoring"/>).</summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the press was detected.</param>
public sealed record ButtonPressedEvent(string DeviceId, DateTimeOffset Timestamp)
    : DelcomEvent(DeviceId, Timestamp);

/// <summary>The push button was released. Requires monitoring (<see cref="DelcomLight.StartMonitoring"/>).</summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the release was detected.</param>
/// <param name="HeldFor">How long the button was held, or <see langword="null"/> when the press was not seen.</param>
public sealed record ButtonReleasedEvent(string DeviceId, DateTimeOffset Timestamp, TimeSpan? HeldFor)
    : DelcomEvent(DeviceId, Timestamp);

/// <summary>A command was executed successfully.</summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the command finished.</param>
/// <param name="Command">The command.</param>
public sealed record CommandExecutedEvent(string DeviceId, DateTimeOffset Timestamp, IDelcomCommand Command)
    : DelcomEvent(DeviceId, Timestamp);

/// <summary>A command failed. The exception is also thrown to the caller.</summary>
/// <param name="DeviceId">The ID of the device.</param>
/// <param name="Timestamp">When the command failed.</param>
/// <param name="Command">The command.</param>
/// <param name="Error">The error.</param>
public sealed record CommandFailedEvent(string DeviceId, DateTimeOffset Timestamp, IDelcomCommand Command, Exception Error)
    : DelcomEvent(DeviceId, Timestamp);
