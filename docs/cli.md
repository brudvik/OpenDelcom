# delcom: command-line tool

`delcom` controls Delcom lights from the terminal and from scripts. It is built on OpenDelcom, and its source
(`samples/OpenDelcom.Cli/Program.cs`) doubles as an example of the library's simple, CQRS and event-driven APIs.

## Install

```sh
dotnet tool install -g OpenDelcom.Cli
```

Or download the self-contained `OpenDelcom-Cli-<version>-<platform>` from the
[latest release](https://github.com/brudvik/OpenDelcom/releases/latest). You do not need to install .NET.

Or run it from the repository: `dotnet run --project samples/OpenDelcom.Cli -- <command>`.

## Commands

| Command | Description |
|---|---|
| `delcom list` | List attached lights with ID (serial number), firmware and path |
| `delcom info` | Firmware, raw ports and visible state of a light |
| `delcom set <colors>` | Show exactly these colors, steady. Others go off |
| `delcom on <colors>` | Turn colors on, keep the others |
| `delcom off [colors]` | Turn colors off. With no colors: everything off, including the buzzer |
| `delcom flash <colors> [--on ms] [--off ms]` | Flash colors (default 250/250 ms) |
| `delcom cycle [colors] [--step ms]` | Cycle colors one at a time (default all, 400 ms) |
| `delcom brightness <colors> <percent>` | PWM brightness 0–100. Firmware dependent |
| `delcom beep [--freq hz] [--on ms] [--off ms] [--repeat n]` | Sound the buzzer. `--stop` stops it |
| `delcom wait-button [--timeout s]` | Wait until the button is pressed (exit code 4 on timeout) |
| `delcom watch` | Print every event from every light until Ctrl+C |

**Colors:** `green`, `red`, `yellow`, `blue`, `all`, `none` or their initials. Combine them with `+` or `,`
(for example `red+green`).

**Several lights:** add `--device <serial>` (see `delcom list`).

## Exit codes

| Code | Meaning |
|---|---|
| 0 | Success |
| 1 | Usage error or invalid argument |
| 2 | No light found |
| 3 | Device error |
| 4 | `wait-button` timed out |

## Scripting examples

```sh
# Red while the build runs, green or flashing red afterwards
delcom set red
if dotnet build; then delcom set green; else delcom flash red --on 150 --off 150; fi
```

```powershell
# Wait for a button press before deploying
delcom set yellow
delcom wait-button --timeout 60
if ($LASTEXITCODE -eq 0) { ./deploy.ps1; delcom set green }
```

## Example: `watch`

```text
$ delcom watch
Watching Delcom indicators. Plug, unplug or press the button. Ctrl+C to stop.
21:32:35.086  [196314]  Connected: USB FS IO Serial 196314, firmware v64 (2021-03-22)
21:32:35.091  [196314]  Light: Off
21:32:37.495  [196314]  Light: Steady: None, flashing: Red
21:32:40.104  [196314]  Light: Steady: Green, flashing: Red
21:32:40.399  [196314]  Light: Steady: Green, flashing: None
21:32:42.196  [196314]  Light: Off
```
