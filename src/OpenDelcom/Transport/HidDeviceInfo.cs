namespace OpenDelcom.Transport;

/// <summary>
/// Describes one HID top-level collection found by an <see cref="IHidTransport"/>.
/// </summary>
/// <remarks>
/// A single physical USB device can expose several HID collections. Delcom indicators,
/// for example, expose a vendor-defined collection (usage page <c>0xFF00</c>) used for
/// control, plus keyboard, mouse and consumer-control collections used for button
/// emulation. Only the vendor-defined collection can be used to control the light.
/// </remarks>
/// <param name="Path">
/// The operating-system path used to open the collection: a device interface path on
/// Windows (<c>\\?\hid#vid_0fc5&amp;pid_b080...</c>) or a hidraw node on Linux (<c>/dev/hidraw0</c>).
/// </param>
/// <param name="VendorId">The USB vendor ID (VID).</param>
/// <param name="ProductId">The USB product ID (PID).</param>
/// <param name="ReleaseNumber">The device release number (bcdDevice), or 0 when unknown.</param>
/// <param name="Manufacturer">The USB manufacturer string, or <see langword="null"/> when unavailable.</param>
/// <param name="Product">The USB product string, or <see langword="null"/> when unavailable.</param>
/// <param name="SerialNumber">
/// The USB serial number string, or <see langword="null"/> when unavailable. Delcom devices usually
/// leave this empty; use <see cref="DelcomLight.ReadFirmwareInfo"/> to read the real serial number.
/// </param>
/// <param name="UsagePage">The HID usage page of the collection (<c>0xFF00</c> for the Delcom control collection).</param>
/// <param name="FeatureReportLength">
/// The maximum feature report length in bytes, including the report ID byte, or 0 when unknown.
/// </param>
public sealed record HidDeviceInfo(
    string Path,
    ushort VendorId,
    ushort ProductId,
    ushort ReleaseNumber,
    string? Manufacturer,
    string? Product,
    string? SerialNumber,
    ushort UsagePage,
    int FeatureReportLength)
{
    /// <summary>
    /// Gets a value indicating whether the collection uses a vendor-defined usage page
    /// (<c>0xFF00</c>–<c>0xFFFF</c>).
    /// </summary>
    public bool IsVendorDefined => UsagePage >= 0xFF00;

    /// <inheritdoc/>
    public override string ToString() =>
        $"{Manufacturer ?? "?"} {Product ?? "?"} (VID 0x{VendorId:X4}, PID 0x{ProductId:X4}, usage page 0x{UsagePage:X4}) at {Path}";
}
