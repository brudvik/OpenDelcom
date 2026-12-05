using System.Globalization;

namespace OpenDelcom.Transport.Linux;

/// <summary>
/// Parsers for the Linux sysfs files that describe hidraw devices. The code only parses text and
/// bytes, so it runs on every platform and can be unit tested anywhere.
/// </summary>
internal static class LinuxSysfs
{
    /// <summary>The identity of a HID device as described by its sysfs <c>uevent</c> file.</summary>
    /// <param name="VendorId">The vendor ID from <c>HID_ID</c>.</param>
    /// <param name="ProductId">The product ID from <c>HID_ID</c>.</param>
    /// <param name="Name">The device name from <c>HID_NAME</c> (usually "Manufacturer Product").</param>
    /// <param name="UniqueId">The serial or unique ID from <c>HID_UNIQ</c>, or <see langword="null"/> when empty.</param>
    public readonly record struct HidUevent(ushort VendorId, ushort ProductId, string? Name, string? UniqueId);

    /// <summary>
    /// Parses the <c>uevent</c> file of a HID device (<c>/sys/class/hidraw/hidrawN/device/uevent</c>).
    /// </summary>
    /// <remarks>
    /// The relevant line looks like <c>HID_ID=0003:00000FC5:0000B080</c>: bus type, vendor ID and
    /// product ID as 32-bit hexadecimal numbers.
    /// </remarks>
    /// <param name="text">The file contents.</param>
    /// <returns>The parsed identity, or <see langword="null"/> when <c>HID_ID</c> is missing or malformed.</returns>
    public static HidUevent? ParseUevent(string text)
    {
        ushort? vendorId = null;
        ushort? productId = null;
        string? name = null;
        string? uniqueId = null;

        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.Trim();
            int equals = line.IndexOf('=', StringComparison.Ordinal);
            if (equals <= 0)
            {
                continue;
            }

            string key = line[..equals];
            string value = line[(equals + 1)..];
            switch (key)
            {
                case "HID_ID":
                    string[] parts = value.Split(':');
                    if (parts.Length == 3
                        && uint.TryParse(parts[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint vid)
                        && uint.TryParse(parts[2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint pid)
                        && vid <= ushort.MaxValue
                        && pid <= ushort.MaxValue)
                    {
                        vendorId = (ushort)vid;
                        productId = (ushort)pid;
                    }

                    break;
                case "HID_NAME":
                    name = value.Length == 0 ? null : value;
                    break;
                case "HID_UNIQ":
                    uniqueId = value.Length == 0 ? null : value;
                    break;
            }
        }

        return vendorId is { } v && productId is { } p ? new HidUevent(v, p, name, uniqueId) : null;
    }

    /// <summary>
    /// Lists every <em>Usage Page</em> item in a HID report descriptor, in order of appearance.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A report descriptor is a sequence of items. A short item starts with a prefix byte:
    /// bits 0–1 give the data size (0, 1, 2 or 4 bytes), bits 2–3 the type (main, global, local)
    /// and bits 4–7 the tag. Usage Page is the global item with tag 0, so its prefix is
    /// <c>0x04</c>–<c>0x07</c>. A long item starts with <c>0xFE</c>, followed by its data size and tag.
    /// </para>
    /// <para>See the USB "Device Class Definition for HID", section 6.2.2.</para>
    /// </remarks>
    /// <param name="descriptor">The raw descriptor, as read from <c>/sys/class/hidraw/hidrawN/device/report_descriptor</c>.</param>
    /// <returns>The usage pages.</returns>
    public static List<ushort> GetUsagePages(ReadOnlySpan<byte> descriptor)
    {
        var pages = new List<ushort>();
        int i = 0;
        while (i < descriptor.Length)
        {
            byte prefix = descriptor[i];
            if (prefix == 0xFE)
            {
                // Long item: prefix, data size, long tag, data.
                if (i + 1 >= descriptor.Length)
                {
                    break;
                }

                i += 3 + descriptor[i + 1];
                continue;
            }

            int size = (prefix & 0x03) == 3 ? 4 : prefix & 0x03;
            if (i + 1 + size > descriptor.Length)
            {
                break;
            }

            if ((prefix & 0xFC) == 0x04)
            {
                uint value = 0;
                for (int b = 0; b < size; b++)
                {
                    value |= (uint)descriptor[i + 1 + b] << (8 * b);
                }

                pages.Add((ushort)value);
            }

            i += 1 + size;
        }

        return pages;
    }

    /// <summary>
    /// Picks the usage page that represents a hidraw node: the first vendor-defined page when there is one,
    /// otherwise the first page, otherwise 0.
    /// </summary>
    /// <param name="descriptor">The raw report descriptor.</param>
    /// <returns>The representative usage page.</returns>
    public static ushort GetPrimaryUsagePage(ReadOnlySpan<byte> descriptor)
    {
        List<ushort> pages = GetUsagePages(descriptor);
        foreach (ushort page in pages)
        {
            if (page >= 0xFF00)
            {
                return page;
            }
        }

        return pages.Count > 0 ? pages[0] : (ushort)0;
    }
}
