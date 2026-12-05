namespace OpenDelcom.Transport;

/// <summary>
/// Abstraction over the operating system's HID stack. It finds HID collections and opens them.
/// </summary>
/// <remarks>
/// <para>
/// OpenDelcom has built-in implementations for Windows (<c>hid.dll</c>) and Linux (<c>hidraw</c>).
/// <see cref="HidTransport.Default"/> picks the right one. Implement this interface to support
/// another platform or to use a fake device in unit tests.
/// </para>
/// <para>Implementations must be safe to call from multiple threads.</para>
/// </remarks>
public interface IHidTransport
{
    /// <summary>
    /// Lists every HID collection that belongs to a device with the given vendor ID.
    /// </summary>
    /// <param name="vendorId">The USB vendor ID to look for.</param>
    /// <returns>The matching collections. The list is empty when none are attached.</returns>
    IReadOnlyList<HidDeviceInfo> Enumerate(ushort vendorId);

    /// <summary>
    /// Opens a HID collection for reading and writing feature reports.
    /// </summary>
    /// <param name="device">A collection returned by <see cref="Enumerate"/>.</param>
    /// <returns>An open connection. The caller must dispose it.</returns>
    /// <exception cref="DelcomAccessDeniedException">The process may not open the device.</exception>
    /// <exception cref="DelcomException">The device could not be opened for another reason.</exception>
    IHidConnection Open(HidDeviceInfo device);
}
