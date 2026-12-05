# delcom — command-line tool for Delcom USB indicators

`delcom` controls Delcom USB HID visual signal indicators from the terminal and from scripts.
It is built on the [OpenDelcom](https://github.com/brudvik/OpenDelcom) library.

```sh
dotnet tool install -g OpenDelcom.Cli

delcom list                         # attached indicators and their IDs
delcom set green                    # steady green, everything else off
delcom flash red --on 100 --off 400 # flash red
delcom cycle --step 300             # green → red → yellow
delcom off                          # all off
delcom watch                        # print button, state and plug events
```

Run `delcom help` for every command. Use `--device <serial>` to select a light when several are attached.

Exit codes: `0` success, `1` usage error, `2` no device, `3` device error, `4` timeout.

On Linux, install the udev rule first; see [docs/linux.md](https://github.com/brudvik/OpenDelcom/blob/main/docs/linux.md).
