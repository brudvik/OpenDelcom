using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace OpenDelcom.Transport.Linux;

/// <summary>
/// An open <c>/dev/hidrawN</c> node that exchanges feature reports through ioctls.
/// </summary>
[SupportedOSPlatform("linux")]
internal sealed partial class LinuxHidConnection : IHidConnection
{
    private const int ENODEV = 19;

    private readonly SafeFileHandle _handle;
    private readonly string _path;

    /// <summary>Initializes a new instance of the <see cref="LinuxHidConnection"/> class.</summary>
    /// <param name="handle">An open read/write handle to the hidraw node. The connection takes ownership.</param>
    /// <param name="path">The node path, used in error messages.</param>
    public LinuxHidConnection(SafeFileHandle handle, string path)
    {
        _handle = handle;
        _path = path;
    }

    /// <inheritdoc/>
    public unsafe void SetFeature(ReadOnlySpan<byte> report)
    {
        if (report.IsEmpty)
        {
            throw new ArgumentException("The report must contain at least the report ID.", nameof(report));
        }

        // The kernel reads the report from the buffer, but the ioctl signature takes a mutable pointer.
        Span<byte> buffer = stackalloc byte[report.Length];
        report.CopyTo(buffer);
        fixed (byte* p = buffer)
        {
            Ioctl(HidIocSFeature(buffer.Length), p, "HIDIOCSFEATURE");
        }
    }

    /// <inheritdoc/>
    public unsafe int GetFeature(Span<byte> buffer)
    {
        if (buffer.IsEmpty)
        {
            throw new ArgumentException("The buffer must contain at least the report ID.", nameof(buffer));
        }

        fixed (byte* p = buffer)
        {
            return Ioctl(HidIocGFeature(buffer.Length), p, "HIDIOCGFEATURE");
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _handle.Dispose();

    /// <summary>
    /// Builds an ioctl request number like the kernel's <c>_IOC(dir, type, nr, size)</c> macro:
    /// direction in bits 30–31, size in bits 16–29, type in bits 8–15 and number in bits 0–7.
    /// This encoding is used by x86, x86-64, ARM and ARM64.
    /// </summary>
    private static nuint Ioc(uint direction, char type, uint number, int size) =>
        (nuint)((direction << 30) | ((uint)size << 16) | ((uint)type << 8) | number);

    /// <summary><c>HIDIOCSFEATURE(len)</c> = <c>_IOC(_IOC_WRITE | _IOC_READ, 'H', 0x06, len)</c>.</summary>
    private static nuint HidIocSFeature(int length) => Ioc(3, 'H', 0x06, length);

    /// <summary><c>HIDIOCGFEATURE(len)</c> = <c>_IOC(_IOC_WRITE | _IOC_READ, 'H', 0x07, len)</c>.</summary>
    private static nuint HidIocGFeature(int length) => Ioc(3, 'H', 0x07, length);

    private unsafe int Ioctl(nuint request, byte* data, string name)
    {
        bool added = false;
        try
        {
            _handle.DangerousAddRef(ref added);
            int fd = (int)_handle.DangerousGetHandle();
            int result = ioctl(fd, request, data);
            if (result < 0)
            {
                int errno = Marshal.GetLastPInvokeError();
                string hint = errno == ENODEV ? " The device was probably unplugged." : string.Empty;
                throw new DelcomException($"{name} on {_path} failed: {Marshal.GetPInvokeErrorMessage(errno)} (errno {errno}).{hint}");
            }

            return result;
        }
        finally
        {
            if (added)
            {
                _handle.DangerousRelease();
            }
        }
    }

    [LibraryImport("libc", SetLastError = true)]
    private static unsafe partial int ioctl(int fd, nuint request, byte* data);
}
