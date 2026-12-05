# OpenDelcom Studio

OpenDelcom Studio is a desktop app that shows the library in use. It is built with
[Avalonia UI](https://avaloniaui.net/) and runs on **Windows, Linux and macOS**. You can switch between
**English and Norwegian** while it runs.

![OpenDelcom Studio](images/studio-overview.png)

## Download or run

Download `OpenDelcom-Studio-<version>-<platform>` from the
[latest release](https://github.com/brudvik/OpenDelcom/releases/latest) (Windows and Linux, x64 and ARM64).
It is a single self-contained file, so you do not need to install .NET. On Linux, unpack it and run `./OpenDelcomStudio`.

Or run it from source:

```sh
dotnet run --project samples/OpenDelcom.Studio
```

On Linux, install the [udev rule](linux.md) first. The app starts in Norwegian when the operating system's
language is Norwegian (Bokmål or Nynorsk), and in English otherwise.

## What it shows

| Area | What it does | Library feature |
|---|---|---|
| Light model | Glows with the light's real state, including flashing | `LightStateChangedEvent`, `LightState` |
| Colors | Turn each color on or off | `TurnOnCommand`, `TurnOffCommand`, `TurnOffAllCommand` |
| Status | Available, Busy, Away, Do not disturb, Party | `SetColorCommand`, `FlashCommand`, `CycleColorsCommand` |
| Effects | Flash or cycle the chosen colors with adjustable timing | `FlashCommand`, `CycleColorsCommand`, `StopFlashingCommand` |
| Brightness and Beep | PWM and buzzer, on hardware that supports them | `SetBrightnessCommand`, `BeepCommand` |
| Button | Lights up while the physical button is held | `ButtonPressedEvent`, `ButtonReleasedEvent` |
| Live events | Everything published on the event bus | `DelcomDeviceManager.Events` |
| Connection | Follows plugging and unplugging | `DeviceConnectedEvent`, `DeviceDisconnectedEvent` |

| Party mode | Norwegian |
|---|---|
| ![Party](images/studio-party.png) | ![Norwegian](images/studio-norwegian.png) |

## How it is built

- **MVVM** with [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet). All logic is in
  `ViewModels/MainViewModel.cs`.
- **Event-driven UI.** User actions only *send commands*. The UI updates only from *events*, marshalled to the UI
  thread with `Dispatcher.UIThread.Post`. Changes from other programs (such as the CLI) therefore show up too.
- **Localization.** `Localization/Localizer.cs` exposes one strongly typed property per text. The view binds to
  `L.Name`, and switching language swaps the `Localizer` instance so every binding refreshes. The texts are in
  `Localization/Strings.cs`. Adding a language takes one table.
- **Styling.** `Styles/Theme.axaml` layers a dark theme in the OpenDelcom brand colors over Avalonia's Fluent theme.
- **Brand assets** are linked from the repository's `assets/` folder, so nothing is duplicated.
