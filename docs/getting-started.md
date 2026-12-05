# Getting started

This guide takes you from an unopened Delcom light to a program that reacts to its button.

## 1. Install

```sh
dotnet add package OpenDelcom
```

OpenDelcom targets .NET 10 and has no dependencies. On **Windows** it works out of the box: the light uses the
built-in HID driver. On **Linux**, install the udev rule once ([linux.md](linux.md)).

## 2. Find and open the light

```csharp
using OpenDelcom;

foreach (var device in DelcomLight.Enumerate())
{
    Console.WriteLine(device);   // Delcom Products Inc. USB FS IO (VID 0x0FC5, PID 0xB080, ...)
}

using var light = DelcomLight.OpenFirst();   // throws DelcomDeviceNotFoundException if none is attached
Console.WriteLine(light.Id);                 // the firmware serial number, e.g. "196314"
```

Several lights? Open a specific one with `DelcomLight.OpenBySerialNumber(196314)`, or use
[`DelcomDeviceManager`](architecture.md#the-device-manager).

> A Delcom light appears to the operating system as several HID devices (a keyboard, a mouse, a consumer control
> and a vendor-defined collection). `Enumerate` returns only the vendor-defined collection, which is the only one
> that controls the light.

## 3. Control it

```csharp
light.SetColor(LightColors.Green);                       // exactly green, steady
light.TurnOn(LightColors.Red);                           // add red, keep green
light.TurnOff(LightColors.Green);                        // remove green
light.Flash(LightColors.Red, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(800));
light.CycleColors(LightColors.All, TimeSpan.FromMilliseconds(300));
light.TurnOffAll();
```

| Method | What it does |
|---|---|
| `SetColor(colors)` | Shows exactly these colors, steady. Others go off and all flashing stops. |
| `TurnOn(colors)` / `TurnOff(colors)` | Changes only the given colors. |
| `Flash(colors, on, off)` | Flashes colors in sync. On and off times are 13 ms – 3.26 s. |
| `CycleColors(colors, step)` | Shows the colors one at a time in a loop. |
| `StopFlashing(colors)` | Stops flashing. |
| `SetBrightness(colors, percent)` | PWM brightness. Not supported by every firmware. |
| `Beep(...)` / `StopBuzzer()` | Buzzer, on models that have one. |
| `ReadPorts()` / `ReadFirmwareInfo()` | Reads the raw state and the firmware information. |

The light **keeps its state** when your program exits. Set `light.TurnOffOnDispose = true` if you want it to go
dark when the object is disposed.

## 4. React to the button

```csharp
using OpenDelcom.Events;

light.Events.On<ButtonPressedEvent>(_ => light.SetColor(LightColors.Red));
light.Events.On<ButtonReleasedEvent>(e => Console.WriteLine($"Held for {e.HeldFor?.TotalMilliseconds} ms"));
light.StartMonitoring();          // polls every 50 ms in the background

Console.ReadLine();
```

Or wait for a single press:

```csharp
await light.WaitForButtonPressAsync(cancellationToken: ct);
```

> Event callbacks run on a thread-pool thread. In a UI application, dispatch to the UI thread.

## 5. Handle errors

| Exception | When |
|---|---|
| `DelcomDeviceNotFoundException` | No light attached, or no light with the requested serial number. |
| `DelcomAccessDeniedException` | The OS refused access. On Linux, install the udev rule. |
| `DelcomException` | Any other device error, for example after unplugging. |
| `ArgumentOutOfRangeException` | A time, percentage or frequency is outside the range the device supports. |

All OpenDelcom exceptions derive from `DelcomException`.

## Next steps

- [Architecture](architecture.md): commands, queries, events and custom handlers
- [Protocol](protocol.md): what goes over the wire
- [CLI](cli.md) and [Studio](studio.md): ready-made tools built on the library
