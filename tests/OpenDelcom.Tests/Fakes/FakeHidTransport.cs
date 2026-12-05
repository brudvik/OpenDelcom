using OpenDelcom.Protocol;
using OpenDelcom.Transport;

namespace OpenDelcom.Tests.Fakes;

/// <summary>
/// An in-memory <see cref="IHidTransport"/> that simulates Delcom indicators, so the library can be tested
/// without hardware. Each simulated device records the reports it receives and emulates the port 1 LEDs.
/// </summary>
public sealed class FakeHidTransport : IHidTransport
{
    private readonly Lock _sync = new();
    private readonly List<FakeDevice> _devices = [];

    /// <summary>Gets the simulated devices.</summary>
    public IReadOnlyList<FakeDevice> Devices
    {
        get
        {
            lock (_sync)
            {
                return [.. _devices];
            }
        }
    }

    /// <summary>Adds a simulated Delcom indicator (plus a keyboard collection, like the real device).</summary>
    public FakeDevice AddDelcom(uint serial = 196314, string path = "fake://delcom/0")
    {
        var device = new FakeDevice(serial, new HidDeviceInfo(
            path, DelcomProtocol.VendorId, DelcomProtocol.ProductIdVisualIndicator, 0x0100,
            "Delcom Products Inc.", "USB FS IO", null, DelcomProtocol.ControlUsagePage, 16));
        var keyboard = new FakeDevice(serial, device.Info with { Path = path + "/kbd", UsagePage = 0x0001 });
        lock (_sync)
        {
            _devices.Add(device);
            _devices.Add(keyboard);
        }

        return device;
    }

    /// <summary>Simulates unplugging a device: it disappears and its open connections start failing.</summary>
    public void Unplug(FakeDevice device)
    {
        lock (_sync)
        {
            _devices.RemoveAll(d => d.Info.Path.StartsWith(device.Info.Path, StringComparison.Ordinal));
        }

        device.IsUnplugged = true;
    }

    /// <inheritdoc/>
    public IReadOnlyList<HidDeviceInfo> Enumerate(ushort vendorId)
    {
        lock (_sync)
        {
            return _devices.Where(d => d.Info.VendorId == vendorId).Select(d => d.Info).ToList();
        }
    }

    /// <inheritdoc/>
    public IHidConnection Open(HidDeviceInfo device)
    {
        lock (_sync)
        {
            FakeDevice? match = _devices.FirstOrDefault(d => d.Info.Path == device.Path)
                ?? throw new DelcomException($"{device.Path} is not attached.");
            return new FakeConnection(match);
        }
    }

    private sealed class FakeConnection(FakeDevice device) : IHidConnection
    {
        public void SetFeature(ReadOnlySpan<byte> report) => device.Receive(report);

        public int GetFeature(Span<byte> buffer) => device.Answer(buffer);

        public void Dispose() => device.OpenConnections--;
    }
}

/// <summary>A simulated Delcom indicator.</summary>
public sealed class FakeDevice
{
    private readonly Lock _sync = new();
    private readonly List<byte[]> _received = [];

    internal FakeDevice(uint serial, HidDeviceInfo info)
    {
        Serial = serial;
        Info = info;
    }

    /// <summary>Gets the firmware serial number.</summary>
    public uint Serial { get; }

    /// <summary>Gets the HID collection description.</summary>
    public HidDeviceInfo Info { get; }

    /// <summary>Gets or sets the raw port 0 value. Clear bit 0 to simulate a pressed button.</summary>
    public byte Port0 { get; set; } = 0xFF;

    /// <summary>Gets or sets the raw port 1 value (active-low LEDs).</summary>
    public byte Port1 { get; set; } = 0xFF;

    /// <summary>Gets or sets a value indicating whether every transfer fails, as after unplugging.</summary>
    public bool IsUnplugged { get; set; }

    /// <summary>Gets or sets the number of open connections (for leak checks).</summary>
    public int OpenConnections { get; set; }

    /// <summary>Gets a copy of every report received, in order.</summary>
    public IReadOnlyList<byte[]> Received
    {
        get
        {
            lock (_sync)
            {
                return [.. _received];
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether the button is pressed.</summary>
    public bool ButtonPressed
    {
        get => (Port0 & 1) == 0;
        set => Port0 = value ? (byte)(Port0 & ~1) : (byte)(Port0 | 1);
    }

    /// <summary>Forgets the received reports.</summary>
    public void ClearReceived()
    {
        lock (_sync)
        {
            _received.Clear();
        }
    }

    internal void Receive(ReadOnlySpan<byte> report)
    {
        ThrowIfUnplugged();
        lock (_sync)
        {
            _received.Add(report.ToArray());

            // Emulate minor 12: LSB pins are driven low (LED on), MSB pins high (LED off).
            if (report.Length >= 4 && report[0] == DelcomProtocol.WriteCommand8 && report[1] == DelcomProtocol.MinorSetResetPort1)
            {
                Port1 = (byte)((Port1 & ~report[2]) | report[3]);
            }
        }
    }

    internal int Answer(Span<byte> buffer)
    {
        ThrowIfUnplugged();
        byte reportId = buffer[0];
        buffer.Clear();
        switch (reportId)
        {
            case DelcomProtocol.ReadPortsReportId:
                buffer[0] = Port0;
                buffer[1] = Port1;
                return 8;
            case DelcomProtocol.ReadFirmwareReportId:
                BitConverter.TryWriteBytes(buffer, Serial);
                buffer[4] = 64;   // version
                buffer[5] = 22;   // day
                buffer[6] = 3;    // month
                buffer[7] = 21;   // year - 2000
                return 8;
            default:
                return 8;
        }
    }

    private void ThrowIfUnplugged()
    {
        if (IsUnplugged)
        {
            throw new DelcomException("The device was unplugged.");
        }
    }
}
