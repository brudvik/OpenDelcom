using OpenDelcom.Messaging;
using OpenDelcom.Transport;

namespace OpenDelcom;

/// <summary>
/// Options for <see cref="DelcomLight"/> and <see cref="DelcomDeviceManager"/>.
/// </summary>
public sealed record DelcomOptions
{
    /// <summary>Gets the default options.</summary>
    public static DelcomOptions Default { get; } = new();

    /// <summary>
    /// Gets the HID transport, or <see langword="null"/> for <see cref="HidTransport.Default"/>.
    /// Replace it to support another platform or to use a fake device in tests.
    /// </summary>
    public IHidTransport? Transport { get; init; }

    /// <summary>
    /// Gets the handler registry, or <see langword="null"/> for <see cref="DelcomHandlerRegistry.Default"/>.
    /// </summary>
    public DelcomHandlerRegistry? Handlers { get; init; }

    /// <summary>
    /// Gets a value indicating whether the light reads its port state after every command and publishes
    /// a <see cref="Events.LightStateChangedEvent"/> when it changed. The default is <see langword="true"/>.
    /// Each read costs one extra USB transfer (about a millisecond).
    /// </summary>
    public bool TrackStateAfterCommands { get; init; } = true;

    /// <summary>Gets the transport to use, resolving <see langword="null"/> to the platform default.</summary>
    internal IHidTransport ResolveTransport() => Transport ?? HidTransport.Default;

    /// <summary>Gets the registry to use, resolving <see langword="null"/> to the shared default.</summary>
    internal DelcomHandlerRegistry ResolveHandlers() => Handlers ?? DelcomHandlerRegistry.Default;
}
