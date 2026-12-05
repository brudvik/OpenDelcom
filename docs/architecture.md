# Architecture

OpenDelcom is layered so that each part can be used, tested and replaced on its own.

```
┌──────────────────────────────────────────────────────────────┐
│  Your application                                            │
├──────────────────────────────────────────────────────────────┤
│  DelcomDeviceManager   hot-plug, many lights, routing by ID  │
│  DelcomLight           one light: Execute / Query / Events   │
├──────────────────────────────────────────────────────────────┤
│  Messaging             IDelcomCommand, IDelcomQuery<T>,      │
│                        handlers, DelcomHandlerRegistry       │
│  Events                DelcomEvent records, DelcomEventBus   │
├──────────────────────────────────────────────────────────────┤
│  Protocol              DelcomProtocol: bytes in, bytes out   │
├──────────────────────────────────────────────────────────────┤
│  Transport             IHidTransport / IHidConnection        │
│                        Windows (hid.dll) · Linux (hidraw)    │
└──────────────────────────────────────────────────────────────┘
```

## CQRS: commands and queries

OpenDelcom follows **Command Query Responsibility Segregation**:

- A **command** is an immutable record that asks for a change and returns nothing:
  `SetColorCommand`, `TurnOnCommand`, `TurnOffCommand`, `TurnOffAllCommand`, `FlashCommand`,
  `CycleColorsCommand`, `StopFlashingCommand`, `SetBrightnessCommand`, `BeepCommand`, `StopBuzzerCommand`,
  `SendReportCommand`.
- A **query** is an immutable record that reads and changes nothing:
  `GetPortStateQuery`, `GetFirmwareInfoQuery`, `ReadReportQuery`.

```csharp
light.Execute(new SetColorCommand(LightColors.Green));
await light.ExecuteAsync(new FlashCommand(LightColors.Red, TimeSpan.FromMilliseconds(250)));
FirmwareInfo info = light.Query(GetFirmwareInfoQuery.Instance);
```

The convenience methods (`SetColor`, `Flash`, ...) are one-line wrappers that send these same commands.
Whichever style you use, the same events are published.

Because commands are plain records, they are easy to log, serialize, queue, send over a network or replay.

### Ordering and threading

Commands and queries for one light run **one at a time, in arrival order** (a `SemaphoreSlim` guards the device).
`ExecuteAsync` and `QueryAsync` wait asynchronously for their turn. A single command takes about a millisecond of
USB time, so the handlers themselves are synchronous.

### Handlers and the registry

Each message type has a handler:

```csharp
public interface IDelcomCommandHandler<in TCommand> where TCommand : IDelcomCommand
{
    void Handle(TCommand command, IDelcomDeviceContext device);
}
```

`IDelcomDeviceContext` gives raw access to the device (`SendReport`, `ReadReport`). Handlers are registered in a
`DelcomHandlerRegistry`. `DelcomHandlerRegistry.Default` contains all built-in handlers.

**Add a command:**

```csharp
public sealed record AlertCommand(int Times) : IDelcomCommand;

public sealed class AlertHandler : IDelcomCommandHandler<AlertCommand>
{
    public void Handle(AlertCommand command, IDelcomDeviceContext device)
    {
        device.SendReport(DelcomProtocol.SetLeds(LightColors.Red, LightColors.Green | LightColors.Yellow));
        device.SendReport(DelcomProtocol.SetBuzzer(true, DelcomProtocol.FrequencyToBuzzerPeriod(2500),
            (byte)command.Times, onUnits: 4, offUnits: 2));
    }
}

DelcomHandlerRegistry.Default.Register(new AlertHandler());
light.Execute(new AlertCommand(3));
```

**Override a built-in command:** register another handler for the same type. **Isolate registrations:** pass your
own registry with `new DelcomOptions { Handlers = DelcomHandlerRegistry.CreateDefault().Register(...) }`.

The registry uses no reflection, so it works with trimming and Native AOT.

## Events

Every light publishes immutable event records on its `Events` bus (`DelcomEventBus`):

| Event | Published when |
|---|---|
| `CommandExecutedEvent` | A command succeeded. |
| `CommandFailedEvent` | A command failed. The exception is also thrown to the caller. |
| `LightStateChangedEvent` | The visible state changed (steady or flashing colors), after a command or while monitoring. |
| `ButtonPressedEvent` / `ButtonReleasedEvent` | The push button changed (needs monitoring). The release event includes how long the button was held. |
| `DeviceConnectedEvent` | `DelcomDeviceManager` found and opened a light. |
| `DeviceDisconnectedEvent` | A light was unplugged or stopped responding. |

Subscribe however you like:

```csharp
// Delegates (no Rx needed)
using var a = light.Events.On<ButtonPressedEvent>(e => ...);
using var b = light.Events.Subscribe(e => ...);

// IObservable<DelcomEvent> (works with System.Reactive)
using var c = light.Events.Subscribe(myObserver);

// IAsyncEnumerable
await foreach (var e in light.Events.ReadAllAsync<LightStateChangedEvent>(ct)) { ... }
```

Observers are called on the publishing thread, usually a thread-pool thread. An exception in one observer never
reaches the device or the other observers. Each `ReadAllAsync` reader has its own unbounded buffer, so a slow
reader never blocks the light.

### Monitoring

`light.StartMonitoring(interval)` polls the port state (default every 50 ms). This produces button events,
`LightStateChangedEvent` for changes made by **other programs**, and `DeviceDisconnectedEvent` when the device
disappears.

### Flash tracking

The device reports only the instantaneous level of each LED, which toggles while a color flashes, and it does not
report which colors are in flash mode. OpenDelcom therefore builds a stable `LightState(Steady, Flashing)` from
two sources:

1. **Its own commands.** `FlashCommand`, `CycleColorsCommand`, `StopFlashingCommand` and so on update a tracked
   flash mask.
2. **Observation.** While monitoring, a color that toggles at least three times within 7 s, with no local command
   explaining it, counts as flashing. It stops counting once it has been still for 1.5 × its longest gap.

So `LightStateChangedEvent` fires when something meaningful changes, not on every blink.

## The device manager

`DelcomDeviceManager` is the entry point for event-driven applications with one or more lights:

```csharp
using var manager = new DelcomDeviceManager();
manager.Events.On<DeviceConnectedEvent>(e => manager.Execute(e.DeviceId, new SetColorCommand(LightColors.Green)));
manager.Events.On<DeviceDisconnectedEvent>(e => Console.WriteLine($"{e.DeviceId} is gone"));
manager.Start(scanInterval: TimeSpan.FromSeconds(1));

manager.ExecuteAll(new FlashCommand(LightColors.Red, TimeSpan.FromMilliseconds(300)));  // every light
```

It scans for lights (once per second by default), opens and monitors new ones, closes removed ones, and forwards
all their events to its own bus. Lights are addressed by `DeviceId`, which is the firmware serial number. The ID
stays the same when a light is re-plugged into another port.

## Transport

`IHidTransport` finds HID collections and opens them. `IHidConnection` exchanges feature reports. Built in:

| Platform | Class | Mechanism |
|---|---|---|
| Windows | `WindowsHidTransport` | `CfgMgr32` enumeration, `hid.dll` `HidD_SetFeature` / `HidD_GetFeature` |
| Linux | `LinuxHidTransport` | `/sys/class/hidraw` enumeration, `HIDIOCSFEATURE` / `HIDIOCGFEATURE` ioctls on `/dev/hidrawN` |

`HidTransport.Default` picks the right one. Supply your own through `DelcomOptions.Transport`, for example for
macOS or for unit tests. The test project's `FakeHidTransport` is a complete simulated device you can copy.

All native calls use `[LibraryImport]` (source-generated marshalling), so the library is trimming- and
Native AOT-compatible.
