# Changelog

All notable changes are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.0] - 2026-12-05

### Added

- `DelcomLight`: open, control and read Delcom USB HID visual signal indicators (VID `0x0FC5`, PID `0xB080`).
- CQRS: command records (`SetColorCommand`, `TurnOnCommand`, `TurnOffCommand`, `TurnOffAllCommand`, `FlashCommand`,
  `CycleColorsCommand`, `StopFlashingCommand`, `SetBrightnessCommand`, `BeepCommand`, `StopBuzzerCommand`,
  `SendReportCommand`), query records (`GetPortStateQuery`, `GetFirmwareInfoQuery`, `ReadReportQuery`), and an
  extensible `DelcomHandlerRegistry`.
- Event bus (`DelcomEventBus`) with `IObservable<T>` and `IAsyncEnumerable<T>` support. Events for commands, light
  state, button presses, connections and disconnections.
- Background monitoring with button events and recognition of flash mode started by other programs.
- `DelcomDeviceManager` for hot-plugging and several lights.
- Windows transport (`hid.dll`, `CfgMgr32`) and Linux transport (`hidraw`), with no dependencies.
- `delcom` command-line tool.
- OpenDelcom Studio, a cross-platform Avalonia desktop app in English and Norwegian.
- Documentation: getting started, architecture, protocol reference (with hardware-verified details), Linux setup,
  CLI and Studio guides. DocFX API reference.
- Release downloads on GitHub: self-contained OpenDelcom Studio and `delcom` CLI for Windows (x64, ARM64) and
  Linux (x64, ARM64), plus a library zip. Each includes README, LICENSE, CHANGELOG and THIRD-PARTY-NOTICES.
- `THIRD-PARTY-NOTICES.md` listing the components and licenses used by Studio and the self-contained downloads.

[Unreleased]: https://github.com/brudvik/OpenDelcom/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/brudvik/OpenDelcom/releases/tag/v0.1.0
