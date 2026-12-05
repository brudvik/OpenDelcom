# Linux setup

OpenDelcom talks to the kernel's `hidraw` driver directly. No libusb, hidapi or other native libraries are needed.

## Permissions

By default only root may open `/dev/hidraw*`. Install the udev rule from the repository once:

```sh
sudo cp udev/99-opendelcom.rules /etc/udev/rules.d/
sudo udevadm control --reload-rules
sudo udevadm trigger
```

Then unplug the light and plug it in again. The rule gives the logged-in desktop user (`uaccess`) and members of
the `plugdev` group read/write access:

```
SUBSYSTEM=="hidraw", ATTRS{idVendor}=="0fc5", ATTRS{idProduct}=="b080", MODE="0660", GROUP="plugdev", TAG+="uaccess"
```

For headless servers or services, add the service user to `plugdev`:

```sh
sudo usermod -aG plugdev $USER   # log out and in again
```

Without the rule, opening the light throws `DelcomAccessDeniedException`.

## Check that it works

```sh
ls -l /dev/hidraw*                               # one of these is the light
grep -l 0FC5 /sys/class/hidraw/*/device/uevent   # which one
delcom list
delcom set green
```

## How it works

| Step | Mechanism |
|---|---|
| Find devices | Read `/sys/class/hidraw/hidrawN/device/uevent` (`HID_ID=0003:00000FC5:0000B080`) |
| Pick the control interface | Parse `report_descriptor` and look for usage page `0xFF00` |
| USB strings | `manufacturer`, `product`, `serial`, `bcdDevice` from the parent USB device in sysfs |
| Send commands | `ioctl(fd, HIDIOCSFEATURE(len), buf)` |
| Read state | `ioctl(fd, HIDIOCGFEATURE(len), buf)` |

The ioctl numbers are encoded for x86, x86-64, ARM and ARM64 (including the Raspberry Pi). Other architectures
use a different `_IOC` layout.

## Status

The Linux transport is covered by unit tests (sysfs and report descriptor parsing), and the protocol is the same
as on Windows, where it is verified on hardware. Hardware reports from Linux users are very welcome.
