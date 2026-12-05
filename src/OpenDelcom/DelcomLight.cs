using System.Globalization;
using System.Runtime.ExceptionServices;
using OpenDelcom.Commands;
using OpenDelcom.Events;
using OpenDelcom.Messaging;
using OpenDelcom.Protocol;
using OpenDelcom.Queries;
using OpenDelcom.Transport;

namespace OpenDelcom;

/// <summary>
/// One Delcom USB HID visual signal indicator. It executes <see cref="IDelcomCommand"/>s, answers
/// <see cref="IDelcomQuery{TResult}"/>s and publishes <see cref="DelcomEvent"/>s on <see cref="Events"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Simple use:</b> call the convenience methods such as <see cref="SetColor"/>, <see cref="Flash"/> and
/// <see cref="ReadFirmwareInfo"/>. <b>Message-based (CQRS) use:</b> call <see cref="Execute"/> /
/// <see cref="ExecuteAsync"/> with a command record and <see cref="Query{TResult}"/> /
/// <see cref="QueryAsync{TResult}"/> with a query record. The convenience methods are thin wrappers
/// that send the same commands, so every change is announced on <see cref="Events"/> however it was made.
/// </para>
/// <para>
/// <b>Events:</b> <see cref="CommandExecutedEvent"/> or <see cref="CommandFailedEvent"/> follows every command, and
/// <see cref="LightStateChangedEvent"/> follows every change of the LEDs. Call <see cref="StartMonitoring"/> to
/// also get <see cref="ButtonPressedEvent"/>, <see cref="ButtonReleasedEvent"/>, <see cref="DeviceDisconnectedEvent"/>
/// and changes made by other programs. To follow several lights and hot-plugging, use <see cref="DelcomDeviceManager"/>.
/// </para>
/// <para>
/// All members are thread-safe; commands and queries for one device run one at a time, in arrival order.
/// The light keeps its last state after the object is disposed and after your program exits, unless
/// <see cref="TurnOffOnDispose"/> is set.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using var light = DelcomLight.OpenFirst();
///
/// // Simple API
/// light.SetColor(LightColors.Green);
///
/// // CQRS API
/// light.Execute(new FlashCommand(LightColors.Red, TimeSpan.FromMilliseconds(250)));
/// PortState state = light.Query(GetPortStateQuery.Instance);
///
/// // Event-driven
/// light.Events.On&lt;ButtonPressedEvent&gt;(_ => light.SetColor(LightColors.Yellow));
/// light.StartMonitoring();
/// </code>
/// </example>
public sealed class DelcomLight : IDisposable
{
    /// <summary>The default interval used by <see cref="StartMonitoring"/>: 50 ms.</summary>
    public static readonly TimeSpan DefaultMonitorInterval = TimeSpan.FromMilliseconds(50);

    private static readonly ushort[] s_supportedProductIds = [DelcomProtocol.ProductIdVisualIndicator];

    private readonly IHidConnection _connection;
    private readonly DelcomHandlerRegistry _handlers;
    private readonly bool _trackState;
    private readonly DeviceContext _context;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Lock _stateLock = new();
    private readonly DelcomEventBus _events = new();

    private PortState? _lastPorts;
    private LightState? _lastLight;
    private LightColors _flashing;
    private readonly FlashDetector _flashDetector = new();
    private DateTimeOffset? _pressedAt;
    private CancellationTokenSource? _monitorCts;
    private Task? _monitorTask;
    private volatile bool _connected = true;
    private int _disposed;

    private DelcomLight(HidDeviceInfo device, IHidConnection connection, DelcomOptions options)
    {
        Device = device;
        _connection = connection;
        _handlers = options.ResolveHandlers();
        _trackState = options.TrackStateAfterCommands;
        _context = new DeviceContext(this);

        // Identify the device by its firmware serial number, which survives re-plugging and port changes.
        try
        {
            Firmware = _handlers.Ask(GetFirmwareInfoQuery.Instance, _context);
            Id = Firmware.Value.SerialNumber.ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is DelcomException or InvalidOperationException)
        {
            Id = device.Path;
        }
    }

    /// <summary>Gets the USB product IDs that OpenDelcom recognizes as Delcom indicators.</summary>
    public static IReadOnlyList<ushort> SupportedProductIds => s_supportedProductIds;

    /// <summary>
    /// Gets the stable ID of this light: its firmware serial number as text, or the device path when the
    /// serial number cannot be read. Used as <see cref="DelcomEvent.DeviceId"/>.
    /// </summary>
    public string Id { get; }

    /// <summary>Gets the HID collection this light is connected to.</summary>
    public HidDeviceInfo Device { get; }

    /// <summary>Gets the firmware information read when the light was opened, or <see langword="null"/> when it could not be read.</summary>
    public FirmwareInfo? Firmware { get; }

    /// <summary>Gets the event bus on which this light publishes its events.</summary>
    public DelcomEventBus Events => _events;

    /// <summary>
    /// Gets a value indicating whether the light is believed to be connected. It becomes <see langword="false"/>
    /// when monitoring detects that the device is gone; a <see cref="DeviceDisconnectedEvent"/> is published then.
    /// </summary>
    public bool IsConnected => _connected;

    /// <summary>Gets the most recently read raw port state, or <see langword="null"/> when none has been read yet.</summary>
    public PortState? LastKnownPorts
    {
        get
        {
            lock (_stateLock)
            {
                return _lastPorts;
            }
        }
    }

    /// <summary>
    /// Gets the most recently known visible state (steady and flashing colors), or <see langword="null"/>
    /// when no state has been read yet. See <see cref="LightState"/> for how flashing is tracked.
    /// </summary>
    public LightState? State
    {
        get
        {
            lock (_stateLock)
            {
                return _lastLight;
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Dispose"/> turns off all LEDs and the buzzer.
    /// The default is <see langword="false"/>, so the light keeps its state after your program exits.
    /// </summary>
    public bool TurnOffOnDispose { get; set; }

    /// <summary>Gets a value indicating whether background monitoring is running.</summary>
    public bool IsMonitoring => Volatile.Read(ref _monitorTask) is { IsCompleted: false };

    // ------------------------------------------------------------------
    // Discovery and opening
    // ------------------------------------------------------------------

    /// <summary>Lists the Delcom indicators that are attached.</summary>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DelcomOptions.Default"/>.</param>
    /// <returns>One entry per indicator (its vendor-defined control collection).</returns>
    public static IReadOnlyList<HidDeviceInfo> Enumerate(DelcomOptions? options = null)
    {
        IHidTransport transport = (options ?? DelcomOptions.Default).ResolveTransport();
        return transport.Enumerate(DelcomProtocol.VendorId)
            .Where(d => s_supportedProductIds.Contains(d.ProductId) && d.UsagePage == DelcomProtocol.ControlUsagePage)
            .ToList();
    }

    /// <summary>Opens the first attached Delcom indicator.</summary>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DelcomOptions.Default"/>.</param>
    /// <returns>The open light.</returns>
    /// <exception cref="DelcomDeviceNotFoundException">No indicator is attached.</exception>
    /// <exception cref="DelcomAccessDeniedException">The indicator could not be opened because of permissions.</exception>
    public static DelcomLight OpenFirst(DelcomOptions? options = null) =>
        TryOpenFirst(options) ?? throw new DelcomDeviceNotFoundException();

    /// <summary>Opens the first attached Delcom indicator, or returns <see langword="null"/> when none is attached.</summary>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DelcomOptions.Default"/>.</param>
    /// <returns>The open light, or <see langword="null"/>.</returns>
    /// <exception cref="DelcomAccessDeniedException">An indicator was found but could not be opened because of permissions.</exception>
    public static DelcomLight? TryOpenFirst(DelcomOptions? options = null)
    {
        IReadOnlyList<HidDeviceInfo> devices = Enumerate(options);
        return devices.Count == 0 ? null : Open(devices[0], options);
    }

    /// <summary>Opens a specific indicator returned by <see cref="Enumerate"/>.</summary>
    /// <param name="device">The indicator to open.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DelcomOptions.Default"/>.</param>
    /// <returns>The open light.</returns>
    /// <exception cref="DelcomAccessDeniedException">The indicator could not be opened because of permissions.</exception>
    /// <exception cref="DelcomException">The indicator could not be opened.</exception>
    public static DelcomLight Open(HidDeviceInfo device, DelcomOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(device);
        options ??= DelcomOptions.Default;
        return new DelcomLight(device, options.ResolveTransport().Open(device), options);
    }

    /// <summary>Opens the indicator with the given firmware serial number. Use this when several indicators are attached.</summary>
    /// <param name="serialNumber">The serial number, as reported by <see cref="ReadFirmwareInfo"/>.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DelcomOptions.Default"/>.</param>
    /// <returns>The open light.</returns>
    /// <exception cref="DelcomDeviceNotFoundException">No attached indicator has that serial number.</exception>
    public static DelcomLight OpenBySerialNumber(uint serialNumber, DelcomOptions? options = null)
    {
        foreach (HidDeviceInfo device in Enumerate(options))
        {
            DelcomLight light = Open(device, options);
            if (light.Firmware?.SerialNumber == serialNumber)
            {
                return light;
            }

            light.Dispose();
        }

        throw new DelcomDeviceNotFoundException($"No Delcom USB indicator with serial number {serialNumber} was found.");
    }

    // ------------------------------------------------------------------
    // CQRS: commands and queries
    // ------------------------------------------------------------------

    /// <summary>
    /// Executes a command. Publishes <see cref="CommandExecutedEvent"/> (and <see cref="LightStateChangedEvent"/>
    /// when the LEDs changed) or <see cref="CommandFailedEvent"/>.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <exception cref="InvalidOperationException">No handler is registered for the command type.</exception>
    /// <exception cref="ArgumentException">The command has an invalid parameter.</exception>
    /// <exception cref="DelcomException">The device rejected the command or was disconnected.</exception>
    /// <exception cref="ObjectDisposedException">The light has been disposed.</exception>
    public void Execute(IDelcomCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ThrowIfDisposed();
        _gate.Wait();
        (List<DelcomEvent> events, ExceptionDispatchInfo? error) result;
        try
        {
            result = ExecuteLocked(command);
        }
        finally
        {
            _gate.Release();
        }

        PublishAll(result.events);
        result.error?.Throw();
    }

    /// <summary>
    /// Executes a command, waiting asynchronously for earlier commands to finish. See <see cref="Execute"/>.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token that cancels the wait for the device. A command that has started always completes.</param>
    /// <returns>A task that completes when the command has been executed.</returns>
    public async Task ExecuteAsync(IDelcomCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ThrowIfDisposed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        (List<DelcomEvent> events, ExceptionDispatchInfo? error) result;
        try
        {
            result = ExecuteLocked(command);
        }
        finally
        {
            _gate.Release();
        }

        PublishAll(result.events);
        result.error?.Throw();
    }

    /// <summary>
    /// Answers a query. A <see cref="GetPortStateQuery"/> also updates <see cref="LastKnownPorts"/> and <see cref="State"/> and
    /// publishes events when the state changed.
    /// </summary>
    /// <typeparam name="TResult">The type of the answer.</typeparam>
    /// <param name="query">The query.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="InvalidOperationException">No handler is registered for the query type.</exception>
    /// <exception cref="DelcomException">The device did not answer or was disconnected.</exception>
    /// <exception cref="ObjectDisposedException">The light has been disposed.</exception>
    public TResult Query<TResult>(IDelcomQuery<TResult> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        ThrowIfDisposed();
        _gate.Wait();
        TResult answer;
        var events = new List<DelcomEvent>(2);
        try
        {
            answer = QueryLocked(query, events);
        }
        finally
        {
            _gate.Release();
        }

        PublishAll(events);
        return answer;
    }

    /// <summary>Answers a query, waiting asynchronously for earlier commands to finish. See <see cref="Query{TResult}"/>.</summary>
    /// <typeparam name="TResult">The type of the answer.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">A token that cancels the wait for the device.</param>
    /// <returns>The answer.</returns>
    public async Task<TResult> QueryAsync<TResult>(IDelcomQuery<TResult> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ThrowIfDisposed();
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        TResult answer;
        var events = new List<DelcomEvent>(2);
        try
        {
            answer = QueryLocked(query, events);
        }
        finally
        {
            _gate.Release();
        }

        PublishAll(events);
        return answer;
    }

    // ------------------------------------------------------------------
    // Convenience API (each method sends one command or query)
    // ------------------------------------------------------------------

    /// <summary>Shows exactly the given colors as steady light. Sends a <see cref="SetColorCommand"/>.</summary>
    /// <param name="colors">The colors to show. <see cref="LightColors.None"/> turns the light off.</param>
    public void SetColor(LightColors colors) => Execute(new SetColorCommand(colors));

    /// <summary>Turns the given colors on without changing the others. Sends a <see cref="TurnOnCommand"/>.</summary>
    /// <param name="colors">The colors to turn on.</param>
    public void TurnOn(LightColors colors) => Execute(new TurnOnCommand(colors));

    /// <summary>Turns the given colors off and stops their flashing. Sends a <see cref="TurnOffCommand"/>.</summary>
    /// <param name="colors">The colors to turn off.</param>
    public void TurnOff(LightColors colors) => Execute(new TurnOffCommand(colors));

    /// <summary>Turns every LED off, stops flashing and stops the buzzer. Sends a <see cref="TurnOffAllCommand"/>.</summary>
    public void TurnOffAll() => Execute(TurnOffAllCommand.Instance);

    /// <summary>Makes the given colors flash in sync. Sends a <see cref="FlashCommand"/>.</summary>
    /// <param name="colors">The colors to flash.</param>
    /// <param name="onTime">How long the LED is on in each cycle, 13 ms – 3.26 s.</param>
    /// <param name="offTime">How long the LED is off in each cycle. <see langword="null"/> uses <paramref name="onTime"/>.</param>
    /// <remarks>Timing is based on <see cref="DelcomProtocol.FlashTimeUnit"/> (about 12.8 ms) and is approximate.</remarks>
    public void Flash(LightColors colors, TimeSpan onTime, TimeSpan? offTime = null) =>
        Execute(new FlashCommand(colors, onTime, offTime));

    /// <summary>Shows the given colors one at a time in a repeating sequence. Sends a <see cref="CycleColorsCommand"/>.</summary>
    /// <param name="colors">The colors to cycle through.</param>
    /// <param name="stepTime">How long each color is shown.</param>
    public void CycleColors(LightColors colors, TimeSpan stepTime) => Execute(new CycleColorsCommand(colors, stepTime));

    /// <summary>Stops flashing or cycling on the given colors. Sends a <see cref="StopFlashingCommand"/>.</summary>
    /// <param name="colors">The colors to stop flashing.</param>
    public void StopFlashing(LightColors colors) => Execute(new StopFlashingCommand(colors));

    /// <summary>Sets the brightness of the given colors. Sends a <see cref="SetBrightnessCommand"/>. Not supported by every firmware.</summary>
    /// <param name="colors">The colors to change.</param>
    /// <param name="percent">The brightness, 0–100.</param>
    public void SetBrightness(LightColors colors, int percent) => Execute(new SetBrightnessCommand(colors, percent));

    /// <summary>Sounds the buzzer, on models that have one. Sends a <see cref="BeepCommand"/>.</summary>
    /// <param name="frequencyHz">The tone frequency, 16–3906 Hz.</param>
    /// <param name="onTime">The length of each beep. <see langword="null"/> means 200 ms.</param>
    /// <param name="offTime">The pause between beeps. <see langword="null"/> means 100 ms.</param>
    /// <param name="repeat">The number of beeps, 0–255. 0 beeps until <see cref="StopBuzzer"/>.</param>
    public void Beep(int frequencyHz = 2000, TimeSpan? onTime = null, TimeSpan? offTime = null, int repeat = 1) =>
        Execute(new BeepCommand(frequencyHz, onTime, offTime, repeat));

    /// <summary>Stops the buzzer. Sends a <see cref="StopBuzzerCommand"/>.</summary>
    public void StopBuzzer() => Execute(StopBuzzerCommand.Instance);

    /// <summary>Reads the current port state. Runs a <see cref="GetPortStateQuery"/>.</summary>
    /// <returns>The port state.</returns>
    public PortState ReadPorts() => Query(GetPortStateQuery.Instance);

    /// <summary>Gets the colors that are currently on.</summary>
    /// <returns>The lit colors.</returns>
    public LightColors GetLitColors() => ReadPorts().LitColors;

    /// <summary>Gets a value indicating whether the push button is pressed right now.</summary>
    /// <returns><see langword="true"/> when the button is pressed.</returns>
    public bool IsButtonPressed() => ReadPorts().IsButtonPressed;

    /// <summary>Reads the serial number, firmware version and firmware date. Runs a <see cref="GetFirmwareInfoQuery"/>.</summary>
    /// <returns>The firmware information.</returns>
    public FirmwareInfo ReadFirmwareInfo() => Query(GetFirmwareInfoQuery.Instance);

    // ------------------------------------------------------------------
    // Monitoring
    // ------------------------------------------------------------------

    /// <summary>
    /// Starts polling the device in the background. While it runs, the light publishes
    /// <see cref="ButtonPressedEvent"/>, <see cref="ButtonReleasedEvent"/>, <see cref="LightStateChangedEvent"/>
    /// (also for changes made by other programs) and, if the device disappears, <see cref="DeviceDisconnectedEvent"/>.
    /// Calling this while monitoring runs has no effect.
    /// </summary>
    /// <param name="interval">How often to poll. <see langword="null"/> uses <see cref="DefaultMonitorInterval"/>.</param>
    public void StartMonitoring(TimeSpan? interval = null)
    {
        TimeSpan period = interval ?? DefaultMonitorInterval;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(period, TimeSpan.Zero, nameof(interval));
        ThrowIfDisposed();

        lock (_stateLock)
        {
            if (_monitorTask is { IsCompleted: false })
            {
                return;
            }

            _monitorCts?.Dispose();
            _monitorCts = new CancellationTokenSource();
            CancellationToken token = _monitorCts.Token;
            _monitorTask = Task.Run(() => MonitorAsync(period, token), CancellationToken.None);
        }
    }

    /// <summary>Stops background monitoring and waits for the poller to finish.</summary>
    public void StopMonitoring()
    {
        Task? task;
        lock (_stateLock)
        {
            _monitorCts?.Cancel();
            task = _monitorTask;
        }

        try
        {
            task?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // The monitor reports its own errors as events.
        }

        lock (_stateLock)
        {
            _monitorCts?.Dispose();
            _monitorCts = null;
            _monitorTask = null;
        }
    }

    /// <summary>
    /// Waits until the push button is pressed (a released → pressed transition). Works with or without monitoring.
    /// </summary>
    /// <param name="pollInterval">How often to read the button. <see langword="null"/> uses <see cref="DefaultMonitorInterval"/>.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the button is pressed.</returns>
    /// <exception cref="OperationCanceledException">The wait was cancelled.</exception>
    public async Task WaitForButtonPressAsync(TimeSpan? pollInterval = null, CancellationToken cancellationToken = default)
    {
        using var timer = new PeriodicTimer(pollInterval ?? DefaultMonitorInterval);
        bool wasPressed = (await QueryAsync(GetPortStateQuery.Instance, cancellationToken).ConfigureAwait(false)).IsButtonPressed;
        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            bool pressed = (await QueryAsync(GetPortStateQuery.Instance, cancellationToken).ConfigureAwait(false)).IsButtonPressed;
            if (pressed && !wasPressed)
            {
                return;
            }

            wasPressed = pressed;
        }
    }

    /// <summary>
    /// Stops monitoring, turns the light off if <see cref="TurnOffOnDispose"/> is set, closes the device
    /// and completes <see cref="Events"/>.
    /// </summary>
    public void Dispose()
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        StopMonitoring();

        if (TurnOffOnDispose && _connected)
        {
            try
            {
                Execute(TurnOffAllCommand.Instance);
            }
            catch (DelcomException)
            {
                // The device may already be gone; closing must not fail.
            }
        }

        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _gate.Wait();
        try
        {
            _connection.Dispose();
        }
        finally
        {
            _gate.Release();
        }

        _events.Complete();
    }

    /// <summary>Marks the light as disconnected and publishes <see cref="DeviceDisconnectedEvent"/> once.</summary>
    /// <param name="reason">The error that revealed the loss, if any.</param>
    internal void MarkDisconnected(Exception? reason)
    {
        if (!_connected)
        {
            return;
        }

        _connected = false;
        _events.Publish(new DeviceDisconnectedEvent(Id, DateTimeOffset.Now, reason));
    }

    // ------------------------------------------------------------------
    // Internals
    // ------------------------------------------------------------------

    // Caller holds _gate.
#pragma warning disable CA1031 // The exception is captured and rethrown to the caller after the failure event is published.
    private (List<DelcomEvent> Events, ExceptionDispatchInfo? Error) ExecuteLocked(IDelcomCommand command)
    {
        ThrowIfDisposed();
        var events = new List<DelcomEvent>(2);
        try
        {
            _handlers.Dispatch(command, _context);
        }
        catch (Exception ex)
        {
            events.Add(new CommandFailedEvent(Id, DateTimeOffset.Now, command, ex));
            return (events, ExceptionDispatchInfo.Capture(ex));
        }

        lock (_stateLock)
        {
            _flashing = TrackFlashing(command, _flashing);
        }

        events.Add(new CommandExecutedEvent(Id, DateTimeOffset.Now, command));

        if (_trackState)
        {
            try
            {
                UpdateState(_handlers.Ask(GetPortStateQuery.Instance, _context), events, fromCommand: true);
            }
            catch (DelcomException)
            {
                // The command succeeded; a failed status read must not turn it into a failure.
            }
        }

        return (events, null);
    }
#pragma warning restore CA1031

    // Caller holds _gate.
    private TResult QueryLocked<TResult>(IDelcomQuery<TResult> query, List<DelcomEvent> events)
    {
        ThrowIfDisposed();
        TResult answer = _handlers.Ask(query, _context);
        if (answer is PortState state)
        {
            UpdateState(state, events, fromCommand: false);
        }

        return answer;
    }

    /// <summary>
    /// Updates the tracked flash mask after a built-in command. The device cannot report which colors
    /// flash, so this is derived from the commands themselves. Custom commands leave the mask unchanged.
    /// </summary>
    /// <param name="command">The command that just succeeded.</param>
    /// <param name="flashing">The flash mask before the command.</param>
    /// <returns>The flash mask after the command.</returns>
    internal static LightColors TrackFlashing(IDelcomCommand command, LightColors flashing) => command switch
    {
        SetColorCommand or TurnOffAllCommand => LightColors.None,
        TurnOffCommand c => flashing & ~c.Colors,
        StopFlashingCommand c => flashing & ~c.Colors,
        FlashCommand c => (flashing | c.Colors) & LightColors.All,
        CycleColorsCommand c => c.Colors & LightColors.All,
        _ => flashing,
    };

    /// <summary>Records a new port state and adds the events that describe the change.</summary>
    /// <param name="current">The port state just read.</param>
    /// <param name="events">Receives the events to publish.</param>
    /// <param name="fromCommand">
    /// <see langword="true"/> when the reading follows a local command. Changes caused by our own commands are
    /// intentional and must not be mistaken for flashing, so the flash detector is reset instead of fed.
    /// </param>
    private void UpdateState(PortState current, List<DelcomEvent> events, bool fromCommand)
    {
        DateTimeOffset now = DateTimeOffset.Now;
        lock (_stateLock)
        {
            PortState? previous = _lastPorts;
            _lastPorts = current;

            if (previous is { } prev)
            {
                if (current.IsButtonPressed && !prev.IsButtonPressed)
                {
                    _pressedAt = now;
                    events.Add(new ButtonPressedEvent(Id, now));
                }
                else if (!current.IsButtonPressed && prev.IsButtonPressed)
                {
                    events.Add(new ButtonReleasedEvent(Id, now, now - _pressedAt));
                    _pressedAt = null;
                }
            }
            else if (current.IsButtonPressed)
            {
                _pressedAt = now;
            }

            // Flashing pins toggle constantly, so they are excluded from the steady colors. Flash mode comes from
            // our own commands (_flashing) and from toggles seen while monitoring (flash started elsewhere).
            LightColors detected;
            if (fromCommand)
            {
                _flashDetector.Reset();
                detected = LightColors.None;
            }
            else
            {
                detected = _flashDetector.Observe(previous?.LitColors, current.LitColors, now);
            }

            LightColors flashing = _flashing | detected;
            var light = new LightState(current.LitColors & ~flashing, flashing);
            LightState? previousLight = _lastLight;
            _lastLight = light;
            if (previousLight != light)
            {
                events.Add(new LightStateChangedEvent(Id, now, previousLight, light, current));
            }
        }
    }

    private void PublishAll(List<DelcomEvent> events)
    {
        foreach (DelcomEvent e in events)
        {
            _events.Publish(e);
        }
    }

    private async Task MonitorAsync(TimeSpan interval, CancellationToken cancellationToken)
    {
        try
        {
            using var timer = new PeriodicTimer(interval);
            do
            {
                await QueryAsync(GetPortStateQuery.Instance, cancellationToken).ConfigureAwait(false);
            }
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        catch (ObjectDisposedException)
        {
            // The light was disposed while polling.
        }
        catch (DelcomException ex)
        {
            MarkDisconnected(ex);
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

    /// <summary>
    /// The raw device access handed to handlers. It is private so that the raw transport can only be
    /// reached through the serialized command pipeline (<see cref="SendReportCommand"/>, <see cref="ReadReportQuery"/>).
    /// </summary>
    private sealed class DeviceContext(DelcomLight owner) : IDelcomDeviceContext
    {
        public string DeviceId => owner.Id ?? owner.Device.Path;

        public HidDeviceInfo Device => owner.Device;

        public void SendReport(ReadOnlySpan<byte> report) => owner._connection.SetFeature(report);

        public int ReadReport(byte reportId, Span<byte> buffer)
        {
            buffer.Clear();
            buffer[0] = reportId;
            return owner._connection.GetFeature(buffer);
        }
    }
}
