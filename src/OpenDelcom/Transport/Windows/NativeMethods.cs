using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace OpenDelcom.Transport.Windows;

/// <summary>
/// P/Invoke declarations for the Windows HID (<c>hid.dll</c>), Configuration Manager
/// (<c>CfgMgr32.dll</c>) and file (<c>kernel32.dll</c>) APIs.
/// </summary>
/// <remarks>
/// The declarations use <see cref="LibraryImportAttribute"/>, so the marshalling code is generated
/// at compile time. This keeps the library trimming- and Native AOT-compatible.
/// </remarks>
[SupportedOSPlatform("windows")]
internal static partial class NativeMethods
{
    /// <summary>The NTSTATUS value returned by HidP functions on success.</summary>
    public const int HidpStatusSuccess = 0x00110000;

    /// <summary>The CONFIGRET value for success.</summary>
    public const uint CrSuccess = 0;

    /// <summary>CONFIGRET: the buffer was too small (the interface list changed between calls).</summary>
    public const uint CrBufferSmall = 0x1A;

    /// <summary>Flag for <see cref="CM_Get_Device_Interface_ListW"/>: only interfaces that are present.</summary>
    public const uint CmGetDeviceInterfaceListPresent = 0;

    /// <summary>Access right: read.</summary>
    public const uint GenericRead = 0x80000000;

    /// <summary>Access right: write.</summary>
    public const uint GenericWrite = 0x40000000;

    /// <summary>Share mode: allow other handles to read and write.</summary>
    public const uint FileShareReadWrite = 0x00000001 | 0x00000002;

    /// <summary>Creation disposition: open an existing file or device only.</summary>
    public const uint OpenExisting = 3;

    /// <summary>Win32 error: access denied.</summary>
    public const int ErrorAccessDenied = 5;

    /// <summary>Win32 error: the device is not connected.</summary>
    public const int ErrorDeviceNotConnected = 1167;

    [LibraryImport("hid.dll")]
    public static partial void HidD_GetHidGuid(out Guid hidGuid);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool HidD_GetAttributes(SafeFileHandle device, ref HiddAttributes attributes);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool HidD_GetPreparsedData(SafeFileHandle device, out nint preparsedData);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool HidD_FreePreparsedData(nint preparsedData);

    [LibraryImport("hid.dll")]
    public static partial int HidP_GetCaps(nint preparsedData, out HidpCaps capabilities);

    [LibraryImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool HidD_GetFeature(SafeFileHandle device, byte* buffer, uint bufferLength);

    [LibraryImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool HidD_SetFeature(SafeFileHandle device, byte* buffer, uint bufferLength);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool HidD_GetManufacturerString(SafeFileHandle device, char* buffer, uint bufferLength);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool HidD_GetProductString(SafeFileHandle device, char* buffer, uint bufferLength);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static unsafe partial bool HidD_GetSerialNumberString(SafeFileHandle device, char* buffer, uint bufferLength);

    [LibraryImport("CfgMgr32.dll")]
    public static unsafe partial uint CM_Get_Device_Interface_List_SizeW(out uint length, in Guid interfaceClassGuid, char* deviceId, uint flags);

    [LibraryImport("CfgMgr32.dll")]
    public static unsafe partial uint CM_Get_Device_Interface_ListW(in Guid interfaceClassGuid, char* deviceId, char* buffer, uint bufferLength, uint flags);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, nint securityAttributes, uint creationDisposition, uint flagsAndAttributes, nint templateFile);

    /// <summary>Native <c>HIDD_ATTRIBUTES</c>: vendor ID, product ID and version of a HID device.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct HiddAttributes
    {
        /// <summary>Size of the structure in bytes. Must be set before the call.</summary>
        public int Size;

        /// <summary>USB vendor ID.</summary>
        public ushort VendorId;

        /// <summary>USB product ID.</summary>
        public ushort ProductId;

        /// <summary>Device release number.</summary>
        public ushort VersionNumber;
    }

    /// <summary>Native <c>HIDP_CAPS</c>: capabilities of a HID top-level collection.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct HidpCaps
    {
        /// <summary>Top-level collection usage.</summary>
        public ushort Usage;

        /// <summary>Top-level collection usage page.</summary>
        public ushort UsagePage;

        /// <summary>Input report length including the report ID byte.</summary>
        public ushort InputReportByteLength;

        /// <summary>Output report length including the report ID byte.</summary>
        public ushort OutputReportByteLength;

        /// <summary>Feature report length including the report ID byte.</summary>
        public ushort FeatureReportByteLength;

        /// <summary>Reserved.</summary>
        public fixed ushort Reserved[17];

        /// <summary>Remaining count fields, not used by OpenDelcom.</summary>
        public fixed ushort Counts[10];
    }
}
