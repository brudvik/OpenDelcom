using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenDelcom.Commands;
using OpenDelcom.Events;
using OpenDelcom.Messaging;
using OpenDelcom.Studio.Localization;

namespace OpenDelcom.Studio.ViewModels;

/// <summary>
/// The main window's view model. It shows how an application uses OpenDelcom in an event-driven way:
/// </summary>
/// <remarks>
/// <list type="bullet">
///   <item><see cref="DelcomDeviceManager"/> finds the light, follows plugging and unplugging, and monitors it.</item>
///   <item>User actions send <em>commands</em> (<see cref="SetColorCommand"/>, <see cref="FlashCommand"/>, ...).</item>
///   <item>The view never reads the device directly: it reacts to <em>events</em> on the event bus
///         (<see cref="LightStateChangedEvent"/>, <see cref="ButtonPressedEvent"/>, ...). Changes made by other programs
///         therefore appear here too.</item>
/// </list>
/// Events arrive on background threads and are marshalled to the UI thread with <see cref="Dispatcher.UIThread"/>.
/// </remarks>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private const int MaxLogEntries = 250;

    private static readonly Color GreenColor = Color.Parse("#19ED71");
    private static readonly Color RedColor = Color.Parse("#FF1649");
    private static readonly Color YellowColor = Color.Parse("#FFC23A");
    private static readonly IBrush GreenBrush = new SolidColorBrush(GreenColor);
    private static readonly IBrush RedBrush = new SolidColorBrush(RedColor);
    private static readonly IBrush YellowBrush = new SolidColorBrush(YellowColor);
    private static readonly IBrush BlueBrush = new SolidColorBrush(Color.Parse("#0A8CF2"));
    private static readonly IBrush GrayBrush = new SolidColorBrush(Color.Parse("#7D8799"));

    private readonly DelcomDeviceManager _manager = new();
    private IDisposable? _subscription;
    private string? _deviceId;
    private LightState _state = LightState.Off;

    /// <summary>Initializes a new instance of the <see cref="MainViewModel"/> class.</summary>
    public MainViewModel()
    {
        L = new Localizer(Localizer.SystemLanguage);
        UpdateLightProperties();
    }

    /// <summary>Gets the localized user interface strings. Replaced when the language changes.</summary>
    [ObservableProperty]
    public partial Localizer L { get; private set; }

    /// <summary>Gets a value indicating whether a light is connected.</summary>
    [ObservableProperty]
    public partial bool IsConnected { get; private set; }

    /// <summary>Gets the connection status text.</summary>
    [ObservableProperty]
    public partial string StatusText { get; private set; } = string.Empty;

    /// <summary>Gets the product name of the connected light.</summary>
    [ObservableProperty]
    public partial string ProductText { get; private set; } = "–";

    /// <summary>Gets the serial number of the connected light.</summary>
    [ObservableProperty]
    public partial string SerialText { get; private set; } = "–";

    /// <summary>Gets the firmware version of the connected light.</summary>
    [ObservableProperty]
    public partial string FirmwareText { get; private set; } = "–";

    /// <summary>Gets the firmware date of the connected light.</summary>
    [ObservableProperty]
    public partial string FirmwareDateText { get; private set; } = "–";

    /// <summary>Gets the localized description of the light state.</summary>
    [ObservableProperty]
    public partial string StateText { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether the green LED is steadily on.</summary>
    [ObservableProperty]
    public partial bool GreenOn { get; private set; }

    /// <summary>Gets a value indicating whether the green LED flashes.</summary>
    [ObservableProperty]
    public partial bool GreenFlashing { get; private set; }

    /// <summary>Gets a value indicating whether the red LED is steadily on.</summary>
    [ObservableProperty]
    public partial bool RedOn { get; private set; }

    /// <summary>Gets a value indicating whether the red LED flashes.</summary>
    [ObservableProperty]
    public partial bool RedFlashing { get; private set; }

    /// <summary>Gets a value indicating whether the yellow LED is steadily on.</summary>
    [ObservableProperty]
    public partial bool YellowOn { get; private set; }

    /// <summary>Gets a value indicating whether the yellow LED flashes.</summary>
    [ObservableProperty]
    public partial bool YellowFlashing { get; private set; }

    /// <summary>Gets a value indicating whether green is visible (steady or flashing).</summary>
    public bool GreenActive => GreenOn || GreenFlashing;

    /// <summary>Gets a value indicating whether red is visible (steady or flashing).</summary>
    public bool RedActive => RedOn || RedFlashing;

    /// <summary>Gets a value indicating whether yellow is visible (steady or flashing).</summary>
    public bool YellowActive => YellowOn || YellowFlashing;

    /// <summary>Gets the soft background glow, tinted with the visible colors.</summary>
    [ObservableProperty]
    public partial IBrush AmbientBrush { get; private set; } = Brushes.Transparent;

    /// <summary>Gets a value indicating whether the push button is pressed.</summary>
    [ObservableProperty]
    public partial bool IsButtonPressed { get; private set; }

    /// <summary>Gets or sets a value indicating whether green takes part in effects.</summary>
    [ObservableProperty]
    public partial bool EffectGreen { get; set; }

    /// <summary>Gets or sets a value indicating whether red takes part in effects.</summary>
    [ObservableProperty]
    public partial bool EffectRed { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether yellow takes part in effects.</summary>
    [ObservableProperty]
    public partial bool EffectYellow { get; set; }

    /// <summary>Gets or sets the flash on time in milliseconds.</summary>
    [ObservableProperty]
    public partial double OnTimeMs { get; set; } = 250;

    /// <summary>Gets or sets the flash off time in milliseconds.</summary>
    [ObservableProperty]
    public partial double OffTimeMs { get; set; } = 250;

    /// <summary>Gets or sets the cycle step time in milliseconds.</summary>
    [ObservableProperty]
    public partial double StepMs { get; set; } = 400;

    /// <summary>Gets or sets the brightness in percent.</summary>
    [ObservableProperty]
    public partial double Brightness { get; set; } = 100;

    /// <summary>Gets the last error message, or <see langword="null"/>.</summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>Gets a value indicating whether the UI language is English.</summary>
    public bool IsEnglish => L.Language == AppLanguage.English;

    /// <summary>Gets a value indicating whether the UI language is Norwegian.</summary>
    public bool IsNorwegian => L.Language == AppLanguage.Norwegian;

    /// <summary>Gets the author's name, shown in the About card.</summary>
    public string AuthorName => "Kjell Arne Brudvik";

    /// <summary>Gets the author's contact e-mail address.</summary>
    public string AuthorEmail => "kjell.arne@brudvik.org";

    /// <summary>Gets the author's e-mail address as a link.</summary>
    public Uri AuthorEmailUri => new("mailto:kjell.arne@brudvik.org");

    /// <summary>Gets the author's GitHub profile.</summary>
    public Uri AuthorGitHubUri => new("https://github.com/brudvik/");

    /// <summary>Gets the project's source repository.</summary>
    public Uri RepositoryUri => new("https://github.com/brudvik/OpenDelcom");

    /// <summary>Gets the application version.</summary>
    public string Version => typeof(DelcomLight).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

    /// <summary>Gets the live event log, newest first.</summary>
    public ObservableCollection<EventLogEntry> Events { get; } = [];

    /// <summary>Subscribes to the event bus and starts looking for lights. Call once the window is shown.</summary>
    public void Start()
    {
        // Subscribe before starting so the initial DeviceConnectedEvent is not missed.
        _subscription = _manager.Events.Subscribe(e => Dispatcher.UIThread.Post(() => OnEvent(e)));
        _manager.Start();
        UpdateConnection();
    }

    /// <summary>Stops the device manager. The light keeps its current state.</summary>
    public void Dispose()
    {
        _subscription?.Dispose();
        _manager.Dispose();
    }

    // ------------------------------------------------------------------
    // Commands bound to the view
    // ------------------------------------------------------------------

    [RelayCommand]
    private void SetLanguage(string code)
    {
        L = new Localizer(code == "no" ? AppLanguage.Norwegian : AppLanguage.English);
        OnPropertyChanged(nameof(IsEnglish));
        OnPropertyChanged(nameof(IsNorwegian));
        UpdateConnection();
        UpdateLightProperties();
    }

    [RelayCommand]
    private void ToggleColor(string name)
    {
        LightColors color = ParseColor(name);
        bool isActive = (_state.Active & color) != 0;
        Send(isActive ? new TurnOffCommand(color) : new TurnOnCommand(color));
    }

    [RelayCommand]
    private void AllOff() => Send(TurnOffAllCommand.Instance);

    [RelayCommand]
    private void Preset(string name) => Send(name switch
    {
        "available" => new SetColorCommand(LightColors.Green),
        "busy" => new SetColorCommand(LightColors.Red),
        "away" => new SetColorCommand(LightColors.Yellow),
        "dnd" => new FlashCommand(LightColors.Red, TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(700)),
        _ => new CycleColorsCommand(LightColors.All, TimeSpan.FromMilliseconds(180)),
    });

    [RelayCommand]
    private void Flash() => Send(new FlashCommand(EffectColors, TimeSpan.FromMilliseconds(OnTimeMs), TimeSpan.FromMilliseconds(OffTimeMs)));

    [RelayCommand]
    private void Cycle() => Send(new CycleColorsCommand(EffectColors, TimeSpan.FromMilliseconds(StepMs)));

    [RelayCommand]
    private void StopEffects() => Send(new StopFlashingCommand(LightColors.All));

    [RelayCommand]
    private void Beep() => Send(new BeepCommand(FrequencyHz: 2400, OnTime: TimeSpan.FromMilliseconds(150), OffTime: TimeSpan.FromMilliseconds(100), Repeat: 2));

    [RelayCommand]
    private void ClearLog() => Events.Clear();

    [RelayCommand]
    private void DismissError() => ErrorMessage = null;

    partial void OnBrightnessChanged(double value)
    {
        if (IsConnected)
        {
            Send(new SetBrightnessCommand(LightColors.All, (int)Math.Round(value)));
        }
    }

    private LightColors EffectColors =>
        (EffectGreen ? LightColors.Green : LightColors.None)
        | (EffectRed ? LightColors.Red : LightColors.None)
        | (EffectYellow ? LightColors.Yellow : LightColors.None);

    /// <summary>Sends a command to the connected light and shows any error in the UI.</summary>
    private void Send(IDelcomCommand command)
    {
        if (_deviceId is null)
        {
            ErrorMessage = L.NoDevice;
            return;
        }

        try
        {
            ErrorMessage = null;
            _manager.Execute(_deviceId, command);
        }
        catch (Exception ex) when (ex is DelcomException or ArgumentException or InvalidOperationException)
        {
            ErrorMessage = ex.Message;
        }
    }

    // ------------------------------------------------------------------
    // Event handling (always on the UI thread)
    // ------------------------------------------------------------------

    private void OnEvent(DelcomEvent e)
    {
        switch (e)
        {
            case DeviceConnectedEvent c:
                _deviceId = c.DeviceId;
                UpdateConnection();
                Log(e, L.EventConnected, $"{c.Device.Product} · {c.DeviceId}", BlueBrush);
                break;

            case DeviceDisconnectedEvent:
                _deviceId = null;
                _state = LightState.Off;
                IsButtonPressed = false;
                UpdateConnection();
                UpdateLightProperties();
                Log(e, L.EventDisconnected, e.DeviceId, GrayBrush);
                break;

            case LightStateChangedEvent s:
                _state = s.Current;
                UpdateLightProperties();
                Log(e, L.EventLightChanged, L.Describe(s.Current), AccentFor(s.Current.Active));
                break;

            case ButtonPressedEvent:
                IsButtonPressed = true;
                Log(e, L.EventButtonPressed, string.Empty, BlueBrush);
                break;

            case ButtonReleasedEvent r:
                IsButtonPressed = false;
                string held = r.HeldFor is { } h ? $"{L.HeldFor} {h.TotalMilliseconds.ToString("0", CultureInfo.CurrentCulture)} {L.Ms}" : string.Empty;
                Log(e, L.EventButtonReleased, held, BlueBrush);
                break;

            case CommandExecutedEvent x:
                Log(e, L.EventCommand, Describe(x.Command), GrayBrush);
                break;

            case CommandFailedEvent f:
                Log(e, L.EventCommandFailed, $"{Describe(f.Command)} — {f.Error.Message}", RedBrush);
                break;
        }
    }

    private void Log(DelcomEvent e, string kind, string detail, IBrush accent)
    {
        Events.Insert(0, new EventLogEntry(e.Timestamp.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture), kind, detail, accent));
        while (Events.Count > MaxLogEntries)
        {
            Events.RemoveAt(Events.Count - 1);
        }
    }

    private void UpdateConnection()
    {
        DelcomLight? light = _deviceId is null ? null : _manager.Find(_deviceId);
        IsConnected = light is not null;
        StatusText = light is null ? L.NoDevice : $"{L.Connected} · {light.Id}";
        ProductText = light is null ? "–" : $"{light.Device.Manufacturer} {light.Device.Product}".Trim();
        SerialText = light?.Firmware?.SerialNumber.ToString(CultureInfo.InvariantCulture) ?? "–";
        FirmwareText = light?.Firmware is { } fw ? $"v{fw.Version}" : "–";
        FirmwareDateText = light?.Firmware?.Date?.ToString("d", CultureInfo.CurrentCulture) ?? "–";
    }

    private void UpdateLightProperties()
    {
        GreenOn = (_state.Steady & LightColors.Green) != 0;
        RedOn = (_state.Steady & LightColors.Red) != 0;
        YellowOn = (_state.Steady & LightColors.Yellow) != 0;
        GreenFlashing = (_state.Flashing & LightColors.Green) != 0;
        RedFlashing = (_state.Flashing & LightColors.Red) != 0;
        YellowFlashing = (_state.Flashing & LightColors.Yellow) != 0;
        OnPropertyChanged(nameof(GreenActive));
        OnPropertyChanged(nameof(RedActive));
        OnPropertyChanged(nameof(YellowActive));
        StateText = L.Describe(_state);
        AmbientBrush = CreateAmbientBrush(_state.Active);
    }

    /// <summary>Creates a soft radial glow whose color is the average of the visible LED colors.</summary>
    private static IBrush CreateAmbientBrush(LightColors active)
    {
        var colors = new List<Color>(3);
        if ((active & LightColors.Green) != 0)
        {
            colors.Add(GreenColor);
        }

        if ((active & LightColors.Red) != 0)
        {
            colors.Add(RedColor);
        }

        if ((active & LightColors.Yellow) != 0)
        {
            colors.Add(YellowColor);
        }

        if (colors.Count == 0)
        {
            return Brushes.Transparent;
        }

        var mix = Color.FromRgb(
            (byte)colors.Average(c => c.R),
            (byte)colors.Average(c => c.G),
            (byte)colors.Average(c => c.B));

        return new RadialGradientBrush
        {
            Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(150, mix.R, mix.G, mix.B), 0),
                new GradientStop(Color.FromArgb(40, mix.R, mix.G, mix.B), 0.55),
                new GradientStop(Color.FromArgb(0, mix.R, mix.G, mix.B), 1),
            },
        };
    }

    private static IBrush AccentFor(LightColors colors) =>
        (colors & LightColors.Red) != 0 ? RedBrush
        : (colors & LightColors.Yellow) != 0 ? YellowBrush
        : (colors & LightColors.Green) != 0 ? GreenBrush
        : GrayBrush;

    /// <summary>Describes a command in the current language.</summary>
    private string Describe(IDelcomCommand command) => command switch
    {
        SetColorCommand c => $"SetColor({L.ColorNames(c.Colors)})",
        TurnOnCommand c => $"TurnOn({L.ColorNames(c.Colors)})",
        TurnOffCommand c => $"TurnOff({L.ColorNames(c.Colors)})",
        FlashCommand c => $"Flash({L.ColorNames(c.Colors)}, {c.OnTime.TotalMilliseconds:0}/{(c.OffTime ?? c.OnTime).TotalMilliseconds:0} {L.Ms})",
        CycleColorsCommand c => $"CycleColors({L.ColorNames(c.Colors)}, {c.StepTime.TotalMilliseconds:0} {L.Ms})",
        StopFlashingCommand => "StopFlashing",
        TurnOffAllCommand => "TurnOffAll",
        SetBrightnessCommand c => $"SetBrightness({c.Percent} %)",
        BeepCommand c => $"Beep({c.FrequencyHz} Hz × {c.Repeat})",
        _ => command.GetType().Name,
    };

    private static LightColors ParseColor(string name) => name switch
    {
        "green" => LightColors.Green,
        "red" => LightColors.Red,
        _ => LightColors.Yellow,
    };
}
