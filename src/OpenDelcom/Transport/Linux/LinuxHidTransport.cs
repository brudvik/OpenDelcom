using System.Globalization;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace OpenDelcom.Transport.Linux;

/// <summary>
/// <see cref="IHidTransport"/> for Linux, built on the kernel's <c>hidraw</c> interface.
/// </summary>
/// <remarks>
/// <para>
/// Devices are found through <c>/sys/class/hidraw</c> and opened through <c>/dev/hidrawN</c>.
/// Feature reports are exchanged with the <c>HIDIOCSFEATURE</c> and <c>HIDIOCGFEATURE</c> ioctls.
/// No libraries (such as libusb or hidapi) are needed.
/// </para>
/// <para>
/// By default only root may open hidraw nodes. Install <c>udev/99-opendelcom.rules</c> from the
/// repository to give logged-in users access.
/// </para>
/// </remarks>
[SupportedOSPlatform("linux")]
public sealed class LinuxHidTransport : IHidTransport
{
    private const string HidrawClassPath = "/sys/class/hidraw";

    /// <inheritdoc/>
    public IReadOnlyList<HidDeviceInfo> Enumerate(ushort vendorId)
    {
        var result = new List<HidDeviceInfo>();
        if (!Directory.Exists(HidrawClassPath))
        {
            return result;
        }

        foreach (string entry in Directory.EnumerateDirectories(HidrawClassPath).Order(StringComparer.Ordinal))
        {
            string name = Path.GetFileName(entry);
            string deviceDir = Path.Combine(entry, "device");

            LinuxSysfs.HidUevent? uevent = LinuxSysfs.ParseUevent(TryReadText(Path.Combine(deviceDir, "uevent")) ?? string.Empty);
            if (uevent is not { } id || id.VendorId != vendorId)
            {
                continue;
            }

            byte[] descriptor = TryReadBytes(Path.Combine(deviceDir, "report_descriptor"));
            UsbStrings usb = ReadUsbStrings(deviceDir);

            result.Add(new HidDeviceInfo(
                Path: "/dev/" + name,
                VendorId: id.VendorId,
                ProductId: id.ProductId,
                ReleaseNumber: usb.ReleaseNumber,
                Manufacturer: usb.Manufacturer,
                Product: usb.Product ?? id.Name,
                SerialNumber: usb.SerialNumber ?? id.UniqueId,
                UsagePage: LinuxSysfs.GetPrimaryUsagePage(descriptor),
                FeatureReportLength: 0));
        }

        return result;
    }

    /// <inheritdoc/>
    public IHidConnection Open(HidDeviceInfo device)
    {
        ArgumentNullException.ThrowIfNull(device);
        try
        {
            SafeFileHandle handle = File.OpenHandle(device.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            return new LinuxHidConnection(handle, device.Path);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new DelcomAccessDeniedException(
                $"Access to {device.Path} was denied. Install udev/99-opendelcom.rules (see docs/linux.md) and re-plug the device.", ex);
        }
        catch (IOException ex)
        {
            throw new DelcomException($"Could not open {device.Path}: {ex.Message}", ex);
        }
    }

    private readonly record struct UsbStrings(string? Manufacturer, string? Product, string? SerialNumber, ushort ReleaseNumber);

    /// <summary>
    /// Reads the USB string descriptors from the USB device that owns the HID device.
    /// In sysfs the HID device's parent is the USB interface, and the interface's parent is the USB device.
    /// </summary>
    private static UsbStrings ReadUsbStrings(string hidDeviceDir)
    {
        try
        {
            FileSystemInfo? resolved = new DirectoryInfo(hidDeviceDir).ResolveLinkTarget(returnFinalTarget: true);
            string? usbDevice = Path.GetDirectoryName(Path.GetDirectoryName(resolved?.FullName ?? hidDeviceDir));
            if (usbDevice is null)
            {
                return default;
            }

            string? bcd = TryReadText(Path.Combine(usbDevice, "bcdDevice"))?.Trim();
            ushort release = ushort.TryParse(bcd, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort r) ? r : (ushort)0;

            return new UsbStrings(
                NullIfEmpty(TryReadText(Path.Combine(usbDevice, "manufacturer"))),
                NullIfEmpty(TryReadText(Path.Combine(usbDevice, "product"))),
                NullIfEmpty(TryReadText(Path.Combine(usbDevice, "serial"))),
                release);
        }
        catch (IOException)
        {
            return default;
        }
        catch (UnauthorizedAccessException)
        {
            return default;
        }
    }

    private static string? NullIfEmpty(string? value)
    {
        value = value?.Trim();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private static string? TryReadText(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static byte[] TryReadBytes(string path)
    {
        try
        {
            return File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
