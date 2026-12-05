using OpenDelcom.Transport.Linux;
using OpenDelcom.Transport.Windows;

namespace OpenDelcom.Transport;

/// <summary>
/// Provides the built-in <see cref="IHidTransport"/> for the current operating system.
/// </summary>
public static class HidTransport
{
    private static readonly Lazy<IHidTransport> s_default = new(Create);

    /// <summary>
    /// Gets the transport for the current operating system: Windows (<c>hid.dll</c>)
    /// or Linux (<c>/dev/hidraw*</c>).
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">
    /// The current operating system is neither Windows nor Linux.
    /// </exception>
    public static IHidTransport Default => s_default.Value;

    /// <summary>
    /// Gets a value indicating whether a built-in transport exists for the current operating system.
    /// </summary>
    public static bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsLinux();

    private static IHidTransport Create()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsHidTransport();
        }

        if (OperatingSystem.IsLinux())
        {
            return new LinuxHidTransport();
        }

        throw new PlatformNotSupportedException(
            "OpenDelcom has built-in support for Windows and Linux only. " +
            "Implement IHidTransport to add another platform.");
    }
}
