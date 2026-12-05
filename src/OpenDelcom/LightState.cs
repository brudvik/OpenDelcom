namespace OpenDelcom;

/// <summary>
/// The visible state of a light: which colors are steadily on and which are flashing.
/// </summary>
/// <remarks>
/// <para>
/// The device reports only the <em>instantaneous</em> level of each LED pin, which toggles while a color
/// flashes. It does not report which colors are in flash mode, so <see cref="DelcomLight"/> tracks
/// <see cref="Flashing"/> from the built-in commands it has executed, and derives <see cref="Steady"/>
/// from the port state with the flashing colors removed. This makes the state stable while colors flash.
/// </para>
/// <para>
/// Flash mode set by another program or by a custom command is not tracked; such colors may appear
/// to switch between steady and off.
/// </para>
/// </remarks>
/// <param name="Steady">The colors that are steadily on.</param>
/// <param name="Flashing">The colors in flash or cycle mode.</param>
public readonly record struct LightState(LightColors Steady, LightColors Flashing)
{
    /// <summary>Gets the state with every LED off.</summary>
    public static LightState Off => default;

    /// <summary>Gets every color that is visible, steadily or flashing.</summary>
    public LightColors Active => Steady | Flashing;

    /// <summary>Gets a value indicating whether every LED is off.</summary>
    public bool IsOff => Active == LightColors.None;

    /// <inheritdoc/>
    public override string ToString() => IsOff ? "Off" : $"Steady: {Steady.ToDisplayString()}, flashing: {Flashing.ToDisplayString()}";
}
