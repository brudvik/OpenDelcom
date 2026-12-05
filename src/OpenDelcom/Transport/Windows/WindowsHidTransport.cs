using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using static OpenDelcom.Transport.Windows.NativeMethods;

namespace OpenDelcom.Transport.Windows;

/// <summary>
/// <see cref="IHidTransport"/> for Windows, built on <c>hid.dll</c> and <c>CfgMgr32.dll</c>.
/// No driver is needed: Windows' built-in HID class driver handles Delcom indicators.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsHidTransport : IHidTransport
{
    /// <inheritdoc/>
    public IReadOnlyList<HidDeviceInfo> Enumerate(ushort vendorId)
    {
        var result = new List<HidDeviceInfo>();
        foreach (string path in GetHidInterfacePaths())
        {
            // Access 0 lets us query attributes even for collections that Windows opens
            // exclusively, such as keyboards and mice.
            using SafeFileHandle handle = CreateFile(path, 0, FileShareReadWrite, 0, OpenExisting, 0, 0);
            if (handle.IsInvalid)
            {
                continue;
            }

            var attributes = new HiddAttributes { Size = Marshal.SizeOf<HiddAttributes>() };
            if (!HidD_GetAttributes(handle, ref attributes) || attributes.VendorId != vendorId)
            {
                continue;
            }

            (ushort usagePage, int featureLength) = GetCapabilities(handle);
            result.Add(new HidDeviceInfo(
                path,
                attributes.VendorId,
                attributes.ProductId,
                attributes.VersionNumber,
                ReadString(handle, StringKind.Manufacturer),
                ReadString(handle, StringKind.Product),
                ReadString(handle, StringKind.SerialNumber),
                usagePage,
                featureLength));
        }

        return result;
    }

    /// <inheritdoc/>
    public IHidConnection Open(HidDeviceInfo device)
    {
        ArgumentNullException.ThrowIfNull(device);

        SafeFileHandle handle = CreateFile(device.Path, GenericRead | GenericWrite, FileShareReadWrite, 0, OpenExisting, 0, 0);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastPInvokeError();
            handle.Dispose();
            var inner = new Win32Exception(error);
            if (error == ErrorAccessDenied)
            {
                throw new DelcomAccessDeniedException($"Access to {device.Path} was denied. Another program may have opened the device exclusively.", inner);
            }

            throw new DelcomException($"Could not open {device.Path}: {inner.Message}", inner);
        }

        int featureLength = device.FeatureReportLength > 0 ? device.FeatureReportLength : GetCapabilities(handle).FeatureLength;
        return new WindowsHidConnection(handle, featureLength);
    }

    /// <summary>Lists the device interface paths of every present HID collection.</summary>
    private static unsafe List<string> GetHidInterfacePaths()
    {
        HidD_GetHidGuid(out Guid hidGuid);

        // The list can grow between the size query and the read, so retry on CR_BUFFER_SMALL.
        while (true)
        {
            uint status = CM_Get_Device_Interface_List_SizeW(out uint length, hidGuid, null, CmGetDeviceInterfaceListPresent);
            if (status != CrSuccess)
            {
                throw new DelcomException($"CM_Get_Device_Interface_List_Size failed with CONFIGRET 0x{status:X}.");
            }

            char[] buffer = new char[length];
            fixed (char* p = buffer)
            {
                status = CM_Get_Device_Interface_ListW(hidGuid, null, p, length, CmGetDeviceInterfaceListPresent);
            }

            if (status == CrBufferSmall)
            {
                continue;
            }

            if (status != CrSuccess)
            {
                throw new DelcomException($"CM_Get_Device_Interface_List failed with CONFIGRET 0x{status:X}.");
            }

            // The result is a double-null-terminated list of null-terminated strings.
            return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
        }
    }

    /// <summary>Reads the usage page and feature report length of a collection.</summary>
    private static (ushort UsagePage, int FeatureLength) GetCapabilities(SafeFileHandle handle)
    {
        if (!HidD_GetPreparsedData(handle, out nint preparsed))
        {
            return (0, 0);
        }

        try
        {
            return HidP_GetCaps(preparsed, out HidpCaps caps) == HidpStatusSuccess
                ? (caps.UsagePage, caps.FeatureReportByteLength)
                : ((ushort)0, 0);
        }
        finally
        {
            HidD_FreePreparsedData(preparsed);
        }
    }

    private enum StringKind
    {
        Manufacturer,
        Product,
        SerialNumber,
    }

    /// <summary>Reads one of the USB string descriptors, or returns <see langword="null"/> when it is missing or empty.</summary>
    private static unsafe string? ReadString(SafeFileHandle handle, StringKind kind)
    {
        // USB string descriptors hold at most 126 UTF-16 characters.
        const int Capacity = 127;
        char* buffer = stackalloc char[Capacity];
        new Span<char>(buffer, Capacity).Clear();
        uint bytes = Capacity * sizeof(char);

        bool ok = kind switch
        {
            StringKind.Manufacturer => HidD_GetManufacturerString(handle, buffer, bytes),
            StringKind.Product => HidD_GetProductString(handle, buffer, bytes),
            _ => HidD_GetSerialNumberString(handle, buffer, bytes),
        };

        if (!ok)
        {
            return null;
        }

        string value = new string(buffer).Trim();
        return value.Length == 0 ? null : value;
    }
}
