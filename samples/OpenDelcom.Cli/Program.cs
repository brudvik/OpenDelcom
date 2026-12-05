// OpenDelcom command-line tool.
//
// A small, dependency-free tool for controlling Delcom USB indicators from scripts and the terminal,
// and a worked example of the OpenDelcom API (simple, CQRS and event-driven styles).
//
// Usage: delcom <command> [arguments] [--device <id>]
// Run "delcom help" for the full list of commands.

using System.Globalization;
using OpenDelcom;
using OpenDelcom.Commands;
using OpenDelcom.Events;

namespace OpenDelcom.Cli;

/// <summary>Entry point and command dispatcher for the <c>delcom</c> tool.</summary>
internal static class Program
{
    /// <summary>Runs the tool.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>0 on success, 1 on a usage error, 2 when no device is found, 3 on a device error.</returns>
    public static async Task<int> Main(string[] args)
    {
        var options = Arguments.Parse(args);
        if (options.Command is null or "help" or "-h" or "--help")
        {
            PrintHelp();
            return options.Command is null ? 1 : 0;
        }

        try
        {
            return options.Command switch
            {
                "list" => List(),
                "watch" => await WatchAsync().ConfigureAwait(false),
                _ => await RunOnDeviceAsync(options).ConfigureAwait(false),
            };
        }
        catch (DelcomDeviceNotFoundException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
        catch (DelcomException ex)
        {
            Console.Error.WriteLine($"Device error: {ex.Message}");
            return 3;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"Invalid argument: {ex.Message}");
            return 1;
        }
    }

    /// <summary>Lists every attached indicator with its ID and firmware.</summary>
    private static int List()
    {
        IReadOnlyList<Transport.HidDeviceInfo> devices = DelcomLight.Enumerate();
        if (devices.Count == 0)
        {
            Console.WriteLine("No Delcom USB indicators found.");
            return 2;
        }

        foreach (Transport.HidDeviceInfo device in devices)
        {
            using DelcomLight light = DelcomLight.Open(device);
            Console.WriteLine($"{light.Id,-12} {device.Manufacturer} {device.Product}  {light.Firmware}");
            Console.WriteLine($"{string.Empty,-12} {device.Path}");
        }

        return 0;
    }

    /// <summary>Prints every event from every light until Ctrl+C. Demonstrates the event-driven API.</summary>
    private static async Task<int> WatchAsync()
    {
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        using var manager = new DelcomDeviceManager();
        Console.WriteLine("Watching Delcom indicators. Plug, unplug or press the button. Ctrl+C to stop.");

        // Start reading before Start() so the initial DeviceConnectedEvents are not missed.
        Task reader = Task.Run(async () =>
        {
            await foreach (DelcomEvent e in manager.Events.ReadAllAsync<DelcomEvent>(cts.Token))
            {
                Console.WriteLine($"{e.Timestamp:HH:mm:ss.fff}  [{e.DeviceId}]  {Describe(e)}");
            }
        });

        manager.Start();
        try
        {
            await reader.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }

        return 0;
    }

    /// <summary>Runs a command that targets one device.</summary>
    private static async Task<int> RunOnDeviceAsync(Arguments a)
    {
        using DelcomLight light = a.DeviceId is { } id
            ? DelcomLight.OpenBySerialNumber(uint.Parse(id, CultureInfo.InvariantCulture))
            : DelcomLight.OpenFirst();

        switch (a.Command)
        {
            case "info":
            case "status":
                Console.WriteLine($"Device:   {light.Device.Manufacturer} {light.Device.Product}");
                Console.WriteLine($"ID:       {light.Id}");
                Console.WriteLine($"Firmware: {light.Firmware}");
                Console.WriteLine($"Ports:    {light.ReadPorts()}");
                Console.WriteLine($"Light:    {light.State}");
                break;

            case "set":
                light.SetColor(ColorParser.Parse(a.Positional(0, "colors")));
                break;

            case "on":
                light.TurnOn(ColorParser.Parse(a.Positional(0, "colors")));
                break;

            case "off":
                if (a.Count == 0)
                {
                    light.TurnOffAll();
                }
                else
                {
                    light.TurnOff(ColorParser.Parse(a.Positional(0, "colors")));
                }

                break;

            case "flash":
                light.Execute(new FlashCommand(
                    ColorParser.Parse(a.Positional(0, "colors")),
                    a.Milliseconds("on", 250),
                    a.Milliseconds("off", (int)a.Milliseconds("on", 250).TotalMilliseconds)));
                break;

            case "cycle":
                light.CycleColors(a.Count > 0 ? ColorParser.Parse(a.Positional(0, "colors")) : LightColors.All, a.Milliseconds("step", 400));
                break;

            case "brightness":
                light.SetBrightness(ColorParser.Parse(a.Positional(0, "colors")), int.Parse(a.Positional(1, "percent"), CultureInfo.InvariantCulture));
                break;

            case "beep":
                if (a.Flag("stop"))
                {
                    light.StopBuzzer();
                }
                else
                {
                    light.Beep(a.Integer("freq", 2000), a.Milliseconds("on", 200), a.Milliseconds("off", 100), a.Integer("repeat", 1));
                }

                break;

            case "wait-button":
                Console.WriteLine("Waiting for the button...");
                using (var cts = new CancellationTokenSource(a.Has("timeout") ? TimeSpan.FromSeconds(a.Integer("timeout", 0)) : Timeout.InfiniteTimeSpan))
                {
                    try
                    {
                        await light.WaitForButtonPressAsync(cancellationToken: cts.Token).ConfigureAwait(false);
                        Console.WriteLine("Pressed.");
                    }
                    catch (OperationCanceledException)
                    {
                        Console.WriteLine("Timed out.");
                        return 4;
                    }
                }

                break;

            default:
                Console.Error.WriteLine($"Unknown command '{a.Command}'. Run 'delcom help'.");
                return 1;
        }

        return 0;
    }

    /// <summary>Formats an event as one readable line.</summary>
    private static string Describe(DelcomEvent e) => e switch
    {
        DeviceConnectedEvent c => $"Connected: {c.Device.Product} {c.Firmware}",
        DeviceDisconnectedEvent d => "Disconnected" + (d.Reason is null ? string.Empty : $" ({d.Reason.Message})"),
        ButtonPressedEvent => "Button pressed",
        ButtonReleasedEvent r => $"Button released after {r.HeldFor?.TotalMilliseconds:0} ms",
        LightStateChangedEvent s => $"Light: {s.Current}",
        CommandExecutedEvent x => $"Executed {x.Command}",
        CommandFailedEvent f => $"FAILED {f.Command}: {f.Error.Message}",
        _ => e.ToString(),
    };

    private static void PrintHelp()
    {
        Console.WriteLine("""
            delcom - control Delcom USB HID visual signal indicators

            Usage: delcom <command> [arguments] [--device <serial>]

            Commands:
              list                              List attached indicators with their IDs
              info                              Show firmware and current state
              set <colors>                      Show exactly these colors, steady (others off)
              on <colors>                       Turn colors on, keep the others
              off [colors]                      Turn colors off (all when omitted, also stops buzzer)
              flash <colors> [--on ms] [--off ms]   Flash colors (default 250/250 ms)
              cycle [colors] [--step ms]        Cycle colors one at a time (default all, 400 ms)
              brightness <colors> <percent>     Set brightness 0-100 (firmware dependent)
              beep [--freq hz] [--on ms] [--off ms] [--repeat n] | --stop
              wait-button [--timeout s]         Wait until the button is pressed
              watch                             Print events from all indicators (Ctrl+C to stop)

            Colors: green, red, yellow, blue, all, none - combine with ',' or '+' (e.g. red+green),
                    or use initials (g, r, y, b).

            Examples:
              delcom set green
              delcom flash red --on 100 --off 400
              delcom cycle --step 300

            OpenDelcom - MIT license - https://github.com/brudvik/OpenDelcom
            Kjell Arne Brudvik <kjell.arne@brudvik.org> - https://github.com/brudvik
            """);
    }
}

/// <summary>A minimal parser for "command positional... --name value --flag" style arguments.</summary>
internal sealed class Arguments
{
    private readonly List<string> _positional = [];
    private readonly Dictionary<string, string?> _named = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the command (the first argument), or <see langword="null"/>.</summary>
    public string? Command { get; private set; }

    /// <summary>Gets the value of <c>--device</c>, if given.</summary>
    public string? DeviceId => _named.GetValueOrDefault("device");

    /// <summary>Gets the number of positional arguments after the command.</summary>
    public int Count => _positional.Count;

    /// <summary>Parses the arguments.</summary>
    public static Arguments Parse(string[] args)
    {
        var result = new Arguments();
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            if (arg.StartsWith("--", StringComparison.Ordinal) && arg.Length > 2)
            {
                string name = arg[2..];
                string? value = i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal) ? args[++i] : null;
                result._named[name] = value;
            }
            else if (result.Command is null)
            {
                result.Command = arg.ToLowerInvariant();
            }
            else
            {
                result._positional.Add(arg);
            }
        }

        return result;
    }

    /// <summary>Gets a required positional argument.</summary>
    public string Positional(int index, string name) =>
        index < _positional.Count ? _positional[index] : throw new ArgumentException($"Missing <{name}>.");

    /// <summary>Gets a value indicating whether a named option was given.</summary>
    public bool Has(string name) => _named.ContainsKey(name);

    /// <summary>Gets a value indicating whether a flag (option without value) was given.</summary>
    public bool Flag(string name) => _named.ContainsKey(name);

    /// <summary>Gets an integer option, or the default.</summary>
    public int Integer(string name, int defaultValue) =>
        _named.TryGetValue(name, out string? v) && v is not null ? int.Parse(v, CultureInfo.InvariantCulture) : defaultValue;

    /// <summary>Gets a millisecond option as a <see cref="TimeSpan"/>, or the default.</summary>
    public TimeSpan Milliseconds(string name, int defaultValue) => TimeSpan.FromMilliseconds(Integer(name, defaultValue));
}

/// <summary>Parses color lists such as "red+green", "g,y" or "all".</summary>
internal static class ColorParser
{
    /// <summary>Parses a color list.</summary>
    /// <exception cref="ArgumentException">A color name is not recognized.</exception>
    public static LightColors Parse(string text)
    {
        LightColors result = LightColors.None;
        foreach (string part in text.Split([',', '+', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            result |= part.ToLowerInvariant() switch
            {
                "g" or "green" => LightColors.Green,
                "r" or "red" => LightColors.Red,
                "y" or "yellow" => LightColors.Yellow,
                "b" or "blue" => LightColors.Blue,
                "a" or "all" => LightColors.All,
                "n" or "none" => LightColors.None,
                _ => throw new ArgumentException($"Unknown color '{part}'. Use green, red, yellow, blue, all or none."),
            };
        }

        return result;
    }
}
