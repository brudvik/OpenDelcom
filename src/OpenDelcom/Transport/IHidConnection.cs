namespace OpenDelcom.Transport;

/// <summary>
/// An open connection to a HID collection that exchanges <em>feature reports</em>.
/// </summary>
/// <remarks>
/// Delcom indicators are controlled only through feature reports (HID class requests
/// <c>SET_REPORT</c>/<c>GET_REPORT</c> on the control endpoint); they have no interrupt
/// input or output reports on the control collection. Implementations need not be
/// thread-safe; <see cref="DelcomLight"/> serializes access.
/// </remarks>
public interface IHidConnection : IDisposable
{
    /// <summary>
    /// Sends a feature report to the device.
    /// </summary>
    /// <param name="report">
    /// The report. The first byte is the report ID (for Delcom, the major command).
    /// Implementations pad the report with zeros when the platform requires a fixed length.
    /// </param>
    /// <exception cref="DelcomException">The device rejected the report or was disconnected.</exception>
    void SetFeature(ReadOnlySpan<byte> report);

    /// <summary>
    /// Requests a feature report from the device.
    /// </summary>
    /// <param name="buffer">
    /// On input, the first byte must contain the report ID to request. On output, the buffer holds
    /// the raw bytes returned by the device. Delcom devices overwrite the report ID byte with data.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="buffer"/>.</returns>
    /// <exception cref="DelcomException">The request failed or the device was disconnected.</exception>
    int GetFeature(Span<byte> buffer);
}
