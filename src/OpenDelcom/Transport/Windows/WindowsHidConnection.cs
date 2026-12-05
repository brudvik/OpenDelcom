using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using static OpenDelcom.Transport.Windows.NativeMethods;

namespace OpenDelcom.Transport.Windows;

/// <summary>
/// An open Windows HID handle that exchanges feature reports through
/// <c>HidD_SetFeature</c> and <c>HidD_GetFeature</c>.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsHidConnection : IHidConnection
{
    private readonly SafeFileHandle _handle;
    private readonly int _featureLength;

    /// <summary>Initializes a new instance of the <see cref="WindowsHidConnection"/> class.</summary>
    /// <param name="handle">An open handle with read and write access. The connection takes ownership.</param>
    /// <param name="featureLength">
    /// The collection's feature report length. Windows requires every feature buffer to have exactly this length.
    /// </param>
    public WindowsHidConnection(SafeFileHandle handle, int featureLength)
    {
        _handle = handle;
        _featureLength = featureLength > 0 ? featureLength : Protocol.DelcomProtocol.ReportLength;
    }

    /// <inheritdoc/>
    public unsafe void SetFeature(ReadOnlySpan<byte> report)
    {
        ObjectDisposedException.ThrowIf(_handle.IsClosed, this);
        if (report.Length > _featureLength)
        {
            throw new ArgumentException($"The report is {report.Length} bytes; the device accepts at most {_featureLength}.", nameof(report));
        }

        // Windows requires the buffer to be exactly FeatureReportByteLength long, so pad with zeros.
        Span<byte> buffer = stackalloc byte[_featureLength];
        buffer.Clear();
        report.CopyTo(buffer);

        fixed (byte* p = buffer)
        {
            if (!HidD_SetFeature(_handle, p, (uint)buffer.Length))
            {
                throw CreateError("HidD_SetFeature");
            }
        }
    }

    /// <inheritdoc/>
    public unsafe int GetFeature(Span<byte> buffer)
    {
        ObjectDisposedException.ThrowIf(_handle.IsClosed, this);
        if (buffer.IsEmpty)
        {
            throw new ArgumentException("The buffer must contain at least the report ID.", nameof(buffer));
        }

        Span<byte> temp = stackalloc byte[_featureLength];
        temp.Clear();
        temp[0] = buffer[0];

        fixed (byte* p = temp)
        {
            if (!HidD_GetFeature(_handle, p, (uint)temp.Length))
            {
                throw CreateError("HidD_GetFeature");
            }
        }

        int count = Math.Min(buffer.Length, temp.Length);
        temp[..count].CopyTo(buffer);
        return count;
    }

    /// <inheritdoc/>
    public void Dispose() => _handle.Dispose();

    private static DelcomException CreateError(string function)
    {
        int error = Marshal.GetLastPInvokeError();
        var inner = new Win32Exception(error);
        string hint = error == ErrorDeviceNotConnected ? " The device was probably unplugged." : string.Empty;
        return new DelcomException($"{function} failed: {inner.Message}{hint}", inner);
    }
}
