using OpenDelcom.Commands;
using OpenDelcom.Events;
using OpenDelcom.Tests.Fakes;

namespace OpenDelcom.Tests;

/// <summary>Tests of hot-plug detection and routing in <see cref="DelcomDeviceManager"/>.</summary>
public class DelcomDeviceManagerTests
{
    private readonly FakeHidTransport _transport = new();

    [Fact]
    public void Start_OpensAttachedDevicesAndPublishesConnected()
    {
        _transport.AddDelcom(serial: 11);
        using var manager = new DelcomDeviceManager(new DelcomOptions { Transport = _transport });
        var connected = new List<DeviceConnectedEvent>();
        using var _ = manager.Events.On<DeviceConnectedEvent>(connected.Add);

        manager.Start(scanInterval: TimeSpan.FromHours(1));

        Assert.Single(manager.Devices);
        Assert.Equal("11", Assert.Single(connected).DeviceId);
        Assert.True(manager.Devices[0].IsMonitoring);
    }

    [Fact]
    public void Rescan_DetectsPlugAndUnplug()
    {
        using var manager = new DelcomDeviceManager(new DelcomOptions { Transport = _transport });
        var events = new List<DelcomEvent>();
        using var _ = manager.Events.Subscribe(e =>
        {
            lock (events)
            {
                events.Add(e);
            }
        });
        manager.Start(scanInterval: TimeSpan.FromHours(1));
        Assert.Empty(manager.Devices);

        FakeDevice device = _transport.AddDelcom(serial: 5);
        manager.Rescan();
        Assert.Single(manager.Devices);

        _transport.Unplug(device);
        manager.Rescan();

        Assert.Empty(manager.Devices);
        lock (events)
        {
            Assert.Contains(events, e => e is DeviceConnectedEvent { DeviceId: "5" });
            Assert.Single(events.OfType<DeviceDisconnectedEvent>());
        }
    }

    [Fact]
    public void Execute_RoutesCommandToDeviceById()
    {
        FakeDevice a = _transport.AddDelcom(serial: 1, path: "fake://a");
        FakeDevice b = _transport.AddDelcom(serial: 2, path: "fake://b");
        using var manager = new DelcomDeviceManager(new DelcomOptions { Transport = _transport });
        manager.Start(scanInterval: TimeSpan.FromHours(1));

        manager.Execute("2", new SetColorCommand(LightColors.Red));

        Assert.Equal(0xFF, a.Port1);
        Assert.Equal(0xFD, b.Port1);
    }

    [Fact]
    public void ExecuteAll_SendsCommandToEveryDevice()
    {
        FakeDevice a = _transport.AddDelcom(serial: 1, path: "fake://a");
        FakeDevice b = _transport.AddDelcom(serial: 2, path: "fake://b");
        using var manager = new DelcomDeviceManager(new DelcomOptions { Transport = _transport });
        manager.Start(scanInterval: TimeSpan.FromHours(1));

        manager.ExecuteAll(new SetColorCommand(LightColors.Green));

        Assert.Equal(0xFE, a.Port1);
        Assert.Equal(0xFE, b.Port1);
    }

    [Fact]
    public void Execute_ThrowsForUnknownDevice()
    {
        using var manager = new DelcomDeviceManager(new DelcomOptions { Transport = _transport });

        Assert.Throws<DelcomDeviceNotFoundException>(() => manager.Execute("nope", TurnOffAllCommand.Instance));
    }
}
