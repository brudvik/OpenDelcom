<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/brudvik/OpenDelcom/main/assets/logos/opendelcom-dark.svg">
    <img alt="OpenDelcom" src="https://raw.githubusercontent.com/brudvik/OpenDelcom/main/assets/logos/opendelcom-light.svg" width="420">
  </picture>
</p>

<p align="center">
  <a href="https://github.com/brudvik/OpenDelcom/actions/workflows/ci.yml"><img alt="CI" src="https://github.com/brudvik/OpenDelcom/actions/workflows/ci.yml/badge.svg"></a>
  <a href="https://www.nuget.org/packages/OpenDelcom"><img alt="NuGet" src="https://img.shields.io/nuget/v/OpenDelcom.svg?label=OpenDelcom"></a>
  <a href="https://www.nuget.org/packages/OpenDelcom.Cli"><img alt="NuGet CLI" src="https://img.shields.io/nuget/v/OpenDelcom.Cli.svg?label=OpenDelcom.Cli"></a>
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4.svg">
  <img alt="Platforms" src="https://img.shields.io/badge/platform-Windows%20%7C%20Linux-informational.svg">
  <a href="LICENSE"><img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-blue.svg"></a>
</p>

<p align="center">
  <img alt="OpenDelcom Studio" src="https://raw.githubusercontent.com/brudvik/OpenDelcom/main/docs/images/studio-overview.png" width="900">
</p>

**OpenDelcom** is an open-source .NET 10 library for controlling Delcom USB status lights ("busy lights") from C#.
It can turn colors on, flash and cycle them, read the push button, and publish every change as an event. It uses
the operating system's own HID stack, so it needs **no drivers and no native libraries**, and it runs on **Windows
and Linux**.

## Install

```sh
dotnet add package OpenDelcom
```

On Linux you must install a udev rule once before you can use the light without root. See [Linux setup](docs/linux.md).

**Prefer ready-made apps?** The [latest release](https://github.com/brudvik/OpenDelcom/releases/latest) has
self-contained downloads of **OpenDelcom Studio** and the **`delcom` CLI** for Windows and Linux (x64 and ARM64).
You do not need to install .NET to run them.

## Using the library

```csharp
using OpenDelcom;

using var light = DelcomLight.OpenFirst();                           // the first attached light

light.SetColor(LightColors.Green);                                   // steady green, everything else off
light.TurnOn(LightColors.Yellow);                                    // add yellow, keep green
light.Flash(LightColors.Red, TimeSpan.FromMilliseconds(250));        // flash red
light.CycleColors(LightColors.All, TimeSpan.FromMilliseconds(300));  // green → red → yellow → ...
light.TurnOffAll();

Console.WriteLine(light.ReadFirmwareInfo());                         // Serial 196314, firmware v64 (2021-03-22)
```

React to the push button:

```csharp
using OpenDelcom.Events;

light.Events.On<ButtonPressedEvent>(_ => light.SetColor(LightColors.Red));
light.StartMonitoring();
```

Errors, several lights, all methods and timing limits: see **[Getting started →](docs/getting-started.md)**

## Key features

| | |
|---|---|
| **Simple API** | One line per action: `SetColor`, `TurnOn`, `TurnOff`, `Flash`, `CycleColors`, `Beep`. [Getting started →](docs/getting-started.md) |
| **CQRS** | Every action is a command record and every read is a query record (`SetColorCommand`, `GetPortStateQuery`). You can add your own commands and handlers or replace the built-in ones. [Commands and queries →](docs/architecture.md#cqrs-commands-and-queries) |
| **Event-driven** | Events for commands, light state, button presses, connections and disconnections, as `IObservable<T>` or `IAsyncEnumerable<T>`. [Events →](docs/architecture.md#events) |
| **Hot-plug and many lights** | `DelcomDeviceManager` finds, opens and monitors lights as they are plugged in and unplugged. [Device manager →](docs/architecture.md#the-device-manager) |
| **Windows and Linux** | `hid.dll` on Windows, `hidraw` on Linux. No dependencies, and the library supports trimming and Native AOT. [Transport →](docs/architecture.md#transport) · [Linux setup →](docs/linux.md) |
| **Documented protocol** | The byte-level protocol, with notes on what was verified on real hardware. [Protocol →](docs/protocol.md) |
| **Command-line tool** | `delcom set green`, `delcom flash red`, `delcom watch`. Useful in scripts and build pipelines. [CLI →](docs/cli.md) |
| **Desktop app** | OpenDelcom Studio: a cross-platform Avalonia app in English and Norwegian that shows the library in use. [Studio →](docs/studio.md) |

## Documentation

- [Getting started](docs/getting-started.md): install, open a light, control it, react to the button, handle errors
- [Architecture](docs/architecture.md): commands, queries, handlers, events, monitoring, the device manager
- [Protocol reference](docs/protocol.md): USB reports and commands
- [Linux setup](docs/linux.md): the udev rule and troubleshooting
- [Command-line tool](docs/cli.md) · [OpenDelcom Studio](docs/studio.md)
- API reference: generated from the XML comments with DocFX (`docfx docs/docfx.json --serve`)
- [Changelog](CHANGELOG.md): what changed in each release
- [Third-party notices](THIRD-PARTY-NOTICES.md): licenses of the components used by Studio and the downloads

## Supported hardware

Delcom USB HID visual signal indicators, generation 2 (VID `0x0FC5`, PID `0xB080`): red/green/yellow or
red/green/blue, with or without a button and buzzer. Tested on firmware v64.

## Contributing

Bug reports, hardware reports and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) to build and test.

## Author and license

Created by **Kjell Arne Brudvik**, [kjell.arne@brudvik.org](mailto:kjell.arne@brudvik.org),
[github.com/brudvik](https://github.com/brudvik). Released under the [MIT license](LICENSE).

"Delcom" is a trademark of Delcom Products Inc. OpenDelcom is an independent project and is not affiliated with,
endorsed by or sponsored by Delcom Products Inc.
