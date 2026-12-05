---
_layout: landing
---

<p align="center"><img src="images/opendelcom-light.svg" alt="OpenDelcom" width="420"></p>

# OpenDelcom

A dependency-free .NET 10 library for Delcom USB HID visual signal indicators, on Windows and Linux,
with CQRS commands and queries and an event bus.

```csharp
using var light = DelcomLight.OpenFirst();
light.SetColor(LightColors.Green);
```

![OpenDelcom Studio](images/studio-overview.png)

## Guides

- [Getting started](getting-started.md)
- [Architecture: CQRS and events](architecture.md)
- [Protocol reference](protocol.md)
- [Linux setup](linux.md)
- [Command-line tool](cli.md)
- [OpenDelcom Studio](studio.md)
- [API reference](api/OpenDelcom.html)

---

Created by **Kjell Arne Brudvik**, [kjell.arne@brudvik.org](mailto:kjell.arne@brudvik.org),
[github.com/brudvik](https://github.com/brudvik). [MIT license](https://github.com/brudvik/OpenDelcom/blob/main/LICENSE).
Not affiliated with Delcom Products Inc.
