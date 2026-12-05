# Delcom USB HID indicator protocol

This page describes how the generation 2 Delcom visual signal indicator (VID `0x0FC5`, PID `0xB080`) is
controlled. The encoder and decoder live in `OpenDelcom.Protocol.DelcomProtocol`.

Each fact is marked with where it comes from:

- ✅ **Verified** on hardware (firmware v64, serial 196314, red/green/yellow model with a button and no buzzer)
- 📄 **Documented** by the open-source [delcom904x](https://github.com/linville/delcom904x) project (ISC license)
  or by Delcom's own material
- ❔ **Unverified**: implemented as documented, but it had no visible effect on the test device

## USB and HID

| | |
|---|---|
| Vendor / product | `0x0FC5` (Delcom Products Inc.) / `0xB080`, product string "USB FS IO" ✅ |
| Driver | Standard HID class driver. No vendor driver needed ✅ |
| Collections | One USB interface with **six** top-level collections: vendor-defined (`0xFF00`), game controller, keyboard, mouse, system control, consumer control ✅ |
| Control collection | Usage page `0xFF00`: no input or output reports, only **feature reports**, 16 bytes ✅ |
| USB serial string | Empty. The real serial number is in feature report 10 ✅ |

The keyboard and mouse collections are for the device's optional "button sends a keystroke" mode. Windows opens
them exclusively. OpenDelcom only uses the vendor-defined collection.

## Write commands (SET_REPORT, feature)

| Byte | Meaning |
|---|---|
| 0 | Major command: **101** = 8-byte report, **102** = 16-byte report. Also the HID report ID |
| 1 | Minor command |
| 2 | Data LSB |
| 3 | Data MSB |
| 4–7 | Data HID (extra parameters) |
| 8–15 | Data external (only in 16-byte reports) |

On Windows the buffer is always padded to the collection's feature length (16). On Linux, 101 reports are sent as
8 bytes and 102 reports as 16 bytes.

### Minor commands

| Minor | Major | Name | LSB | MSB | Extra | Source |
|---|---|---|---|---|---|---|
| 12 | 101 | Set/reset port 1 pins | Pins to drive **low** (LED **on**) | Pins to drive **high** (LED **off**) | | ✅ |
| 20 | 101 | Flash enable/disable | Pins to disable | Pins to enable | | ✅ |
| 21, 22, 23 | 101 | Flash duty cycle, pin 0/1/2 | **Off** time (pin high) | **On** time (pin low) | | ✅ |
| 25 | 101 | Synchronize flash timers | Pins to restart | 0 | | ✅ 📄 |
| 26, 27, 28 | 101 | Phase delay, pin 0/1/2 | Delay | 0 | | 📄 |
| 34 | 101 | LED power (PWM) | Pin mask | 0–100 % | | ❔ no effect on firmware v64 |
| 70 | 102 | Buzzer | 1 = on, 0 = off | Tone period (256 µs units) | byte 8 repeat (0 = forever), 9 on time, 10 off time (50 ms units) | ❔ test unit has no buzzer |

**Port 1 pin mapping** ✅: pin 0 = green, pin 1 = red, pin 2 = yellow (blue on RGB models).
All pins are **active-low**: a cleared bit means on.

### Flash timing ✅

One duty-cycle unit is **about 12.8 ms** with the default prescaler:

| LSB (off) | MSB (on) | Measured on | Measured off |
|---|---|---|---|
| 25 | 25 | 333 ms | 333 ms |
| 100 | 100 | 1292 ms | 1292 ms |
| 150 | 50 | 652 ms | 1931 ms |

So the on and off times range from about 13 ms to 3.26 s (255 units).
This measurement also shows that the LSB is the **off** time and the MSB the **on** time.

### Example: steady green

```
65 0C 01 06 00 00 00 00      major 101, minor 12, on = green (0x01), off = red|yellow (0x06)
```

## Read commands (GET_REPORT, feature)

The report ID selects what to read. The device returns raw data from byte 0 and **does not echo the report ID**.

### Report 100: ports ✅

| Byte | Meaning |
|---|---|
| 0 | Port 0. Pin 0 = push button (active-low). Reads `0x7F`/`0xFF` when released |
| 1 | Port 1. LED pins (active-low). **Toggles while a color flashes** |
| 2 | Called "port 1 clock enable" by other implementations. **Always 0 on firmware v64**, even while flashing |
| 3 | Port 2 |

Because byte 1 toggles and byte 2 does not report flash mode, OpenDelcom tracks flash mode itself.
See [architecture.md](architecture.md#flash-tracking).

### Report 10: firmware ✅

| Byte | Meaning | Example |
|---|---|---|
| 0–3 | Serial number, little-endian | `DA FE 02 00` → 196314 |
| 4 | Firmware version | `40` → 64 |
| 5 | Day | `16` → 22 |
| 6 | Month | `03` → 3 |
| 7 | Year − 2000 | `15` → 2021 |

### Other reports

Reports 11–20 echo their ID in byte 0 and are otherwise zero on firmware v64. Report 103 and 104 return
undocumented data; 104 contains the firmware block at offset 4 and the serial at offset 8. They are not used by
OpenDelcom, but `ReadReportQuery` lets you explore them.

## Not covered

- Delcom's generation 1 devices (different PID, non-HID protocol)
- The prescaler command, which changes the flash time unit
- Configuring the button's keyboard emulation
- Event counter reports

Contributions with captures from other models and firmware versions are welcome. See
[CONTRIBUTING.md](../CONTRIBUTING.md).
