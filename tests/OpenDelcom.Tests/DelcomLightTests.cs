using OpenDelcom.Commands;
using OpenDelcom.Events;
using OpenDelcom.Messaging;
using OpenDelcom.Protocol;
using OpenDelcom.Queries;
using OpenDelcom.Tests.Fakes;

namespace OpenDelcom.Tests;

/// <summary>Tests of <see cref="DelcomLight"/> against a simulated device.</summary>
public class DelcomLightTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly FakeHidTransport _transport = new();
    private readonly DelcomOptions _options;

    public DelcomLightTests()
    {
        _options = new DelcomOptions { Transport = _transport };
    }

    [Fact]
    public void Enumerate_ReturnsOnlyTheVendorDefinedControlCollection()
    {
        _transport.AddDelcom();

        var devices = DelcomLight.Enumerate(_options);

        Assert.Single(devices);
        Assert.Equal(DelcomProtocol.ControlUsagePage, devices[0].UsagePage);
    }

    [Fact]
    public void OpenFirst_ThrowsWhenNoDeviceIsAttached()
    {
        Assert.Throws<DelcomDeviceNotFoundException>(() => DelcomLight.OpenFirst(_options));
    }

    [Fact]
    public void Open_UsesFirmwareSerialNumberAsId()
    {
        _transport.AddDelcom(serial: 4242);

        using var light = DelcomLight.OpenFirst(_options);

        Assert.Equal("4242", light.Id);
        Assert.Equal((byte)64, light.Firmware!.Value.Version);
    }

    [Fact]
    public void OpenBySerialNumber_SelectsTheMatchingDevice()
    {
        _transport.AddDelcom(serial: 1, path: "fake://a");
        _transport.AddDelcom(serial: 2, path: "fake://b");

        using var light = DelcomLight.OpenBySerialNumber(2, _options);

        Assert.Equal("fake://b", light.Device.Path);
    }

    [Fact]
    public void SetColor_DisablesFlashingThenSetsExactColors()
    {
        FakeDevice device = _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);

        light.SetColor(LightColors.Green);

        Assert.Equal(
            [DelcomProtocol.SetFlashing(LightColors.All, LightColors.None), DelcomProtocol.SetLeds(LightColors.Green, LightColors.Red | LightColors.Yellow)],
            device.Received);
        Assert.Equal(new LightState(LightColors.Green, LightColors.None), light.State);
    }

    [Fact]
    public void Execute_PublishesCommandExecutedAndLightStateChanged()
    {
        _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);
        var events = new List<DelcomEvent>();
        using var _ = light.Events.Subscribe(events.Add);

        light.Execute(new SetColorCommand(LightColors.Red));

        CommandExecutedEvent executed = Assert.IsType<CommandExecutedEvent>(events[0]);
        Assert.Equal(new SetColorCommand(LightColors.Red), executed.Command);
        LightStateChangedEvent changed = Assert.IsType<LightStateChangedEvent>(events[1]);
        Assert.Equal(LightColors.Red, changed.TurnedOn);
    }

    [Fact]
    public void Execute_PublishesCommandFailedAndRethrows()
    {
        _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);
        var failures = new List<CommandFailedEvent>();
        using var _ = light.Events.On<CommandFailedEvent>(failures.Add);

        Assert.Throws<ArgumentOutOfRangeException>(() => light.Flash(LightColors.Red, TimeSpan.FromSeconds(10)));

        Assert.Single(failures);
        Assert.IsType<FlashCommand>(failures[0].Command);
    }

    [Fact]
    public void Flash_IsTrackedAsFlashingInState()
    {
        _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);

        light.Flash(LightColors.Red, TimeSpan.FromMilliseconds(200));

        Assert.Equal(LightColors.Red, light.State?.Flashing);
        Assert.Equal(LightColors.None, light.State?.Steady);

        light.TurnOff(LightColors.Red);

        Assert.Equal(LightState.Off, light.State);
    }

    [Fact]
    public void CycleColors_StaggersPhaseDelaysByStep()
    {
        FakeDevice device = _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);
        device.ClearReceived();

        light.CycleColors(LightColors.Green | LightColors.Red, TimeSpan.FromMilliseconds(256));

        Assert.Contains(device.Received, r => r.SequenceEqual(DelcomProtocol.SetPhaseDelay(0, 0)));
        Assert.Contains(device.Received, r => r.SequenceEqual(DelcomProtocol.SetPhaseDelay(1, 20)));
        Assert.Contains(device.Received, r => r.SequenceEqual(DelcomProtocol.SetDutyCycle(0, 20, 20)));
    }

    [Fact]
    public void Query_ReturnsFirmwareInfo()
    {
        _transport.AddDelcom(serial: 7);
        using var light = DelcomLight.OpenFirst(_options);

        FirmwareInfo info = light.Query(GetFirmwareInfoQuery.Instance);

        Assert.Equal(7u, info.SerialNumber);
    }

    [Fact]
    public void CustomHandler_CanBeRegisteredAndExecuted()
    {
        FakeDevice device = _transport.AddDelcom();
        DelcomHandlerRegistry registry = DelcomHandlerRegistry.CreateDefault().Register(new AllOnHandler());
        using var light = DelcomLight.OpenFirst(_options with { Handlers = registry });

        light.Execute(new AllOnCommand());

        Assert.Equal(LightColors.All, light.State?.Steady);
        Assert.Equal(0xF8, device.Port1);
    }

    [Fact]
    public void Execute_ThrowsForCommandWithoutHandler()
    {
        _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options with { Handlers = DelcomHandlerRegistry.CreateEmpty() });

        Assert.Throws<InvalidOperationException>(() => light.Execute(new AllOnCommand()));
    }

    [Fact]
    public async Task Monitoring_PublishesButtonPressAndRelease()
    {
        FakeDevice device = _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);
        var pressed = new TaskCompletionSource();
        var released = new TaskCompletionSource<ButtonReleasedEvent>();
        using var a = light.Events.On<ButtonPressedEvent>(_ => pressed.TrySetResult());
        using var b = light.Events.On<ButtonReleasedEvent>(e => released.TrySetResult(e));

        light.StartMonitoring(TimeSpan.FromMilliseconds(10));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        device.ButtonPressed = true;
        await pressed.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        device.ButtonPressed = false;
        ButtonReleasedEvent e = await released.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.NotNull(e.HeldFor);
    }

    [Fact]
    public async Task Monitoring_PublishesDisconnectWhenDeviceFails()
    {
        FakeDevice device = _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);
        var disconnected = new TaskCompletionSource<DeviceDisconnectedEvent>();
        using var _ = light.Events.On<DeviceDisconnectedEvent>(e => disconnected.TrySetResult(e));

        light.StartMonitoring(TimeSpan.FromMilliseconds(10));
        _transport.Unplug(device);
        DeviceDisconnectedEvent e = await disconnected.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        Assert.IsType<DelcomException>(e.Reason);
        Assert.False(light.IsConnected);
    }

    [Fact]
    public async Task ReadAllAsync_DeliversTypedEvents()
    {
        _transport.AddDelcom();
        using var light = DelcomLight.OpenFirst(_options);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(Timeout);

        var reader = Task.Run(async () =>
        {
            await foreach (CommandExecutedEvent e in light.Events.ReadAllAsync<CommandExecutedEvent>(cts.Token))
            {
                return e.Command;
            }

            return null;
        });

        await Task.Delay(50, TestContext.Current.CancellationToken);
        light.TurnOn(LightColors.Yellow);

        Assert.Equal(new TurnOnCommand(LightColors.Yellow), await reader);
    }

    [Fact]
    public void Dispose_TurnsOffWhenRequestedAndCompletesEvents()
    {
        FakeDevice device = _transport.AddDelcom();
        var light = DelcomLight.OpenFirst(_options);
        light.SetColor(LightColors.Red);
        bool completed = false;
        using var _ = light.Events.Subscribe(new CompletionObserver(() => completed = true));

        light.TurnOffOnDispose = true;
        light.Dispose();

        Assert.Equal(0xFF, device.Port1 | 0xF8);
        Assert.True(completed);
        Assert.Throws<ObjectDisposedException>(() => light.SetColor(LightColors.Green));
    }

    private sealed record AllOnCommand : IDelcomCommand;

    private sealed class AllOnHandler : IDelcomCommandHandler<AllOnCommand>
    {
        public void Handle(AllOnCommand command, IDelcomDeviceContext device) =>
            device.SendReport(DelcomProtocol.SetLeds(LightColors.All, LightColors.None));
    }

    private sealed class CompletionObserver(Action onCompleted) : IObserver<DelcomEvent>
    {
        public void OnCompleted() => onCompleted();

        public void OnError(Exception error)
        {
        }

        public void OnNext(DelcomEvent value)
        {
        }
    }
}
