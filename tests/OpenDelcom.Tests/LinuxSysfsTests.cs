using OpenDelcom.Transport.Linux;

namespace OpenDelcom.Tests;

/// <summary>Tests of the Linux sysfs parsers. They run on every platform.</summary>
public class LinuxSysfsTests
{
    [Fact]
    public void ParseUevent_ReadsIdsNameAndSerial()
    {
        const string text = "DRIVER=hid-generic\nHID_ID=0003:00000FC5:0000B080\nHID_NAME=Delcom Products Inc. USB FS IO\nHID_PHYS=usb-0000:00:14.0-1/input0\nHID_UNIQ=\nMODALIAS=hid:b0003g0001v00000FC5p0000B080\n";

        LinuxSysfs.HidUevent? result = LinuxSysfs.ParseUevent(text);

        Assert.NotNull(result);
        Assert.Equal(0x0FC5, result.Value.VendorId);
        Assert.Equal(0xB080, result.Value.ProductId);
        Assert.Equal("Delcom Products Inc. USB FS IO", result.Value.Name);
        Assert.Null(result.Value.UniqueId);
    }

    [Fact]
    public void ParseUevent_ReturnsNullWithoutHidId()
    {
        Assert.Null(LinuxSysfs.ParseUevent("DRIVER=hid-generic\n"));
    }

    [Fact]
    public void GetUsagePages_FindsOneAndTwoByteUsagePageItems()
    {
        byte[] descriptor =
        [
            0x06, 0x00, 0xFF,       // Usage Page (Vendor 0xFF00), 2-byte data
            0x09, 0x01,             // Usage (1)
            0xA1, 0x01,             // Collection (Application)
            0xC0,                   // End Collection
            0x05, 0x01,             // Usage Page (Generic Desktop), 1-byte data
            0x09, 0x06,             // Usage (Keyboard)
            0x05, 0x0C,             // Usage Page (Consumer)
        ];

        Assert.Equal(new ushort[] { 0xFF00, 0x0001, 0x000C }, LinuxSysfs.GetUsagePages(descriptor));
    }

    [Fact]
    public void GetUsagePages_SkipsLongItems()
    {
        byte[] descriptor = [0xFE, 0x02, 0x10, 0x05, 0x01, 0x05, 0x0C];

        Assert.Equal(new ushort[] { 0x000C }, LinuxSysfs.GetUsagePages(descriptor));
    }

    [Fact]
    public void GetPrimaryUsagePage_PrefersVendorDefinedPage()
    {
        byte[] descriptor = [0x05, 0x01, 0x09, 0x06, 0x06, 0x00, 0xFF];

        Assert.Equal(0xFF00, LinuxSysfs.GetPrimaryUsagePage(descriptor));
    }

    [Fact]
    public void GetUsagePages_StopsAtTruncatedItem()
    {
        Assert.Empty(LinuxSysfs.GetUsagePages([0x06, 0x00]));
    }
}
