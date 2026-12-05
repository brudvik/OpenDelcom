namespace OpenDelcom;

/// <summary>
/// Firmware information stored in a Delcom indicator, read with
/// <see cref="DelcomLight.ReadFirmwareInfo"/> (feature report 10).
/// </summary>
/// <param name="SerialNumber">
/// The device's unique serial number. Use it to tell several indicators apart, for example with
/// <see cref="DelcomLight.OpenBySerialNumber"/>.
/// </param>
/// <param name="Version">The firmware version number.</param>
/// <param name="Date">The firmware date, or <see langword="null"/> when the device reports an invalid date.</param>
public readonly record struct FirmwareInfo(uint SerialNumber, byte Version, DateOnly? Date)
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"Serial {SerialNumber}, firmware v{Version}" + (Date is { } d ? $" ({d:yyyy-MM-dd})" : string.Empty);
}
