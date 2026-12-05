namespace OpenDelcom;

/// <summary>
/// A snapshot of the device's I/O ports, read with <see cref="DelcomLight.ReadPorts"/>
/// (feature report 100).
/// </summary>
/// <remarks>
/// Port pins on Delcom devices are <em>active-low</em>: a cleared bit (0) means the LED is lit
/// or the button is pressed, and a set bit (1) means off or released. The convenience properties
/// do this conversion for you. While a color flashes its pin toggles, so <see cref="LitColors"/> shows the
/// instantaneous level; use <see cref="DelcomLight.State"/> for a stable view.
/// </remarks>
/// <param name="Port0">Raw value of port 0. Pin 0 is the push button on models that have one.</param>
/// <param name="Port1">Raw value of port 1. Pins 0–2 drive the green, red and yellow/blue LEDs.</param>
/// <param name="Port1ClockEnable">
/// Raw byte 2 of the report, described by other implementations as the port 1 clock (flash) enable mask.
/// Firmware version 64 always reports 0 here, so OpenDelcom tracks flash mode itself (see <see cref="LightState"/>).
/// </param>
/// <param name="Port2">Raw value of port 2, which is unused on most indicator models.</param>
public readonly record struct PortState(byte Port0, byte Port1, byte Port1ClockEnable, byte Port2)
{
    /// <summary>Gets the colors whose port 1 pin is currently driven on (active-low bit cleared).</summary>
    public LightColors LitColors => (LightColors)(~Port1 & (int)LightColors.All);

    /// <summary>Gets a value indicating whether the push button (port 0, pin 0) is pressed.</summary>
    public bool IsButtonPressed => (Port0 & 0x01) == 0;

    /// <inheritdoc/>
    public override string ToString() =>
        $"Lit: {LitColors.ToDisplayString()}, button: {(IsButtonPressed ? "pressed" : "released")} " +
        $"(P0=0x{Port0:X2} P1=0x{Port1:X2} CLK=0x{Port1ClockEnable:X2} P2=0x{Port2:X2})";
}
