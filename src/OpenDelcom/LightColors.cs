namespace OpenDelcom;

/// <summary>
/// The LED colors of a Delcom visual signal indicator, expressed as a bit mask of
/// port 1 pins. Values can be combined with the bitwise OR operator.
/// </summary>
/// <remarks>
/// <para>
/// Each value corresponds to one output pin on the device's port 1:
/// pin 0 is <see cref="Green"/>, pin 1 is <see cref="Red"/> and pin 2 is the third color,
/// which is <see cref="Yellow"/> or <see cref="Blue"/> depending on the model you own.
/// Both names map to the same pin, so pick the one that matches your hardware.
/// </para>
/// <para>
/// Because <see cref="Yellow"/> and <see cref="Blue"/> share a value,
/// <see cref="Enum.ToString()"/> may print either name for pin 2.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// light.SetColor(LightColors.Red | LightColors.Green);
/// </code>
/// </example>
[Flags]
public enum LightColors
{
    /// <summary>No color (all LEDs).</summary>
    None = 0,

    /// <summary>The green LED (port 1, pin 0).</summary>
    Green = 1 << 0,

    /// <summary>The red LED (port 1, pin 1).</summary>
    Red = 1 << 1,

    /// <summary>The yellow LED on red/green/yellow models (port 1, pin 2).</summary>
    Yellow = 1 << 2,

    /// <summary>The blue LED on red/green/blue models (port 1, pin 2). Same pin as <see cref="Yellow"/>.</summary>
#pragma warning disable CA1069 // Intentional alias: yellow and blue models wire the third color to the same pin.
    Blue = Yellow,
#pragma warning restore CA1069

    /// <summary>All three LEDs.</summary>
    All = Green | Red | Yellow,
}
