# Contributing to OpenDelcom

Thank you for helping! Bug reports, hardware captures from other models, documentation fixes and code are all
welcome.

## Repository layout

```
src/OpenDelcom/          the library (NuGet package OpenDelcom)
  Protocol/              byte-level encoder/decoder
  Transport/             IHidTransport + Windows and Linux implementations
  Messaging/ Commands/ Queries/ Handlers/   CQRS
  Events/                event records and the event bus
samples/OpenDelcom.Cli/     the 'delcom' tool (NuGet package OpenDelcom.Cli)
samples/OpenDelcom.Studio/  Avalonia desktop app
tests/OpenDelcom.Tests/     xUnit v3 tests, with a simulated device in Fakes/
docs/                    guides + DocFX configuration
assets/                  logos and icons
udev/                    Linux udev rule
```

## Build and test

You need the .NET 10 SDK.

```sh
dotnet build OpenDelcom.slnx
dotnet test --solution OpenDelcom.slnx
```

Tests run against `FakeHidTransport`, so they need no hardware. Tests with `[Trait("Category", "Hardware")]` use
a real light when one is attached and are skipped otherwise. They change the light briefly and then turn it off.

```sh
dotnet test --project tests/OpenDelcom.Tests -- --filter-trait "Category=Hardware"
```

Build the documentation site locally:

```sh
dotnet tool install -g docfx
docfx docs/docfx.json --serve
```

## Code standards

- **Everything public is documented** with XML comments. The build treats missing docs (CS1591) and analyzer
  warnings as errors.
- Comment the *why* in non-obvious code, especially protocol details. Cite the source of every protocol fact in
  `docs/protocol.md`, and say whether it was verified on hardware.
- Keep the library **dependency-free** and **AOT-compatible**: no reflection, use `[LibraryImport]` for native calls.
- New device features become a **command or query record plus a handler**, not just a new method.
- Add or update tests with every change.

## Hardware captures

Different models and firmware versions may behave differently. To contribute a capture:

1. Run `delcom info` and include the output (firmware version, raw ports).
2. Describe the model (colors, button, buzzer).
3. If something behaves unexpectedly, include the command you sent and what the light did.

## Pull requests

1. Fork and create a branch.
2. Make the change with tests and docs.
3. Make sure `dotnet build` and `dotnet test` pass with no warnings.
4. Open a pull request that describes what and why.

By contributing you agree that your contribution is licensed under the [MIT license](LICENSE).

## Contact

Kjell Arne Brudvik, [kjell.arne@brudvik.org](mailto:kjell.arne@brudvik.org), [github.com/brudvik](https://github.com/brudvik)
