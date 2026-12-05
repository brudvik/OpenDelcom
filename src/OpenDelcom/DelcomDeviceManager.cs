using OpenDelcom.Events;
using OpenDelcom.Messaging;
using OpenDelcom.Transport;

namespace OpenDelcom;

/// <summary>
/// Follows every attached Delcom indicator: opens lights when they are plugged in, closes them when they
/// are unplugged, monitors them, and merges their events onto one event bus. Commands and queries are routed
/// to a device by its <see cref="DelcomLight.Id"/>.
/// </summary>
/// <remarks>
/// <para>
/// This is the entry point for event-driven applications. Subscribe to <see cref="Events"/>, call
/// <see cref="Start"/>, and react to <see cref="DeviceConnectedEvent"/>, <see cref="DeviceDisconnectedEvent"/>,
/// <see cref="ButtonPressedEvent"/>, <see cref="LightStateChangedEvent"/> and the command events of every light.
/// </para>
/// <para>
/// Hot-plugging is detected by polling, which works the same on every platform. The default scan interval of one
/// second costs one device enumeration per second.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using var manager = new DelcomDeviceManager();
/// manager.Events.On&lt;DeviceConnectedEvent&gt;(e => manager.Execute(e.DeviceId, new SetColorCommand(LightColors.Green)));
/// manager.Events.On&lt;ButtonPressedEvent&gt;(e => manager.Execute(e.DeviceId, new SetColorCommand(LightColors.Red)));
/// manager.Start();
/// </code>
/// </example>
public sealed class DelcomDeviceManager : IDisposable
{
    /// <summary>The default interval between scans for plugged and unplugged devices: 1 second.</summary>
    public static readonly TimeSpan DefaultScanInterval = TimeSpan.FromSeconds(1);

    private readonly DelcomOptions _options;
    private readonly DelcomEventBus _events = new();
    private readonly Lock _sync = new();
    private readonly Lock _scanLock = new();
    private readonly Dictionary<string, Entry> _byPath = new(StringComparer.OrdinalIgnoreCase);

    private TimeSpan _monitorInterval = DelcomLight.DefaultMonitorInterval;
    private CancellationTokenSource? _scanCts;
    private Task? _scanTask;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="DelcomDeviceManager"/> class. Call <see cref="Start"/> to begin.</summary>
    /// <param name="options">Options used for every light, or <see langword="null"/> for <see cref="DelcomOptions.Default"/>.</param>
    public DelcomDeviceManager(DelcomOptions? options = null)
    {
        _options = options ?? DelcomOptions.Default;
    }

    /// <summary>Gets the event bus that carries the events of every light, plus connect and disconnect events.</summary>
    public DelcomEventBus Events => _events;

    /// <summary>Gets a snapshot of the lights that are currently open.</summary>
    public IReadOnlyList<DelcomLight> Devices
    {
        get
        {
            lock (_sync)
            {
                return _byPath.Values.Select(e => e.Light).ToList();
            }
        }
    }

    /// <summary>Gets a value indicating whether the manager is scanning for devices.</summary>
    public bool IsRunning => Volatile.Read(ref _scanTask) is { IsCompleted: false };

    /// <summary>
    /// Scans for devices immediately (so <see cref="Devices"/> is filled when this method returns) and then keeps
    /// scanning in the background. Every light found is opened and monitored.
    /// </summary>
    /// <param name="scanInterval">How often to look for plugged and unplugged devices. <see langword="null"/> uses <see cref="DefaultScanInterval"/>.</param>
    /// <param name="monitorInterval">How often each light is polled. <see langword="null"/> uses <see cref="DelcomLight.DefaultMonitorInterval"/>.</param>
    public void Start(TimeSpan? scanInterval = null, TimeSpan? monitorInterval = null)
    {
        TimeSpan scan = scanInterval ?? DefaultScanInterval;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(scan, TimeSpan.Zero, nameof(scanInterval));
        _monitorInterval = monitorInterval ?? DelcomLight.DefaultMonitorInterval;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(_monitorInterval, TimeSpan.Zero, nameof(monitorInterval));

        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_scanTask is { IsCompleted: false })
            {
                return;
            }
        }

        Rescan();

        lock (_sync)
        {
            _scanCts = new CancellationTokenSource();
            CancellationToken token = _scanCts.Token;
            _scanTask = Task.Run(() => ScanLoopAsync(scan, token), CancellationToken.None);
        }
    }

    /// <summary>Stops scanning. Lights that are open stay open and monitored.</summary>
    public void Stop()
    {
        Task? task;
        lock (_sync)
        {
            _scanCts?.Cancel();
            task = _scanTask;
        }

        try
        {
            task?.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
            // Scan errors are not fatal and are not reported here.
        }

        lock (_sync)
        {
            _scanCts?.Dispose();
            _scanCts = null;
            _scanTask = null;
        }
    }

    /// <summary>
    /// Looks for plugged and unplugged devices now. Publishes <see cref="DeviceConnectedEvent"/> and
    /// <see cref="DeviceDisconnectedEvent"/> for the changes. Called automatically while the manager runs.
    /// </summary>
    public void Rescan()
    {
        lock (_scanLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            IReadOnlyList<HidDeviceInfo> present = DelcomLight.Enumerate(_options);
            var presentPaths = new HashSet<string>(present.Select(d => d.Path), StringComparer.OrdinalIgnoreCase);

            // Remove lights that were unplugged or stopped responding.
            List<Entry> removed;
            lock (_sync)
            {
                removed = _byPath.Values.Where(e => !presentPaths.Contains(e.Light.Device.Path) || !e.Light.IsConnected).ToList();
                foreach (Entry entry in removed)
                {
                    _byPath.Remove(entry.Light.Device.Path);
                }
            }

            foreach (Entry entry in removed)
            {
                entry.Light.MarkDisconnected(null);   // No-op when monitoring already reported it.
                entry.Forwarding.Dispose();
                entry.Light.Dispose();
            }

            // Open lights that were plugged in.
            foreach (HidDeviceInfo device in present)
            {
                lock (_sync)
                {
                    if (_byPath.ContainsKey(device.Path))
                    {
                        continue;
                    }
                }

                DelcomLight light;
                try
                {
                    light = DelcomLight.Open(device, _options);
                }
                catch (DelcomException)
                {
                    // Not accessible right now (permissions, or the device is still initializing). Retry on the next scan.
                    continue;
                }

                IDisposable forwarding = light.Events.Subscribe(_events.Publish);
                lock (_sync)
                {
                    _byPath[device.Path] = new Entry(light, forwarding);
                }

                _events.Publish(new DeviceConnectedEvent(light.Id, DateTimeOffset.Now, device, light.Firmware));
                light.StartMonitoring(_monitorInterval);
            }
        }
    }

    /// <summary>Finds an open light by its ID.</summary>
    /// <param name="deviceId">The light's <see cref="DelcomLight.Id"/>.</param>
    /// <returns>The light, or <see langword="null"/> when no open light has that ID.</returns>
    public DelcomLight? Find(string deviceId)
    {
        lock (_sync)
        {
            return _byPath.Values.Select(e => e.Light).FirstOrDefault(l => l.Id == deviceId);
        }
    }

    /// <summary>Executes a command on one light.</summary>
    /// <param name="deviceId">The light's <see cref="DelcomLight.Id"/>.</param>
    /// <param name="command">The command.</param>
    /// <exception cref="DelcomDeviceNotFoundException">No open light has that ID.</exception>
    public void Execute(string deviceId, IDelcomCommand command) => GetRequired(deviceId).Execute(command);

    /// <summary>Executes a command on one light, waiting asynchronously for the device.</summary>
    /// <param name="deviceId">The light's <see cref="DelcomLight.Id"/>.</param>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token that cancels the wait for the device.</param>
    /// <returns>A task that completes when the command has been executed.</returns>
    /// <exception cref="DelcomDeviceNotFoundException">No open light has that ID.</exception>
    public Task ExecuteAsync(string deviceId, IDelcomCommand command, CancellationToken cancellationToken = default) =>
        GetRequired(deviceId).ExecuteAsync(command, cancellationToken);

    /// <summary>
    /// Executes a command on every open light. Every light is tried even if some fail.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <exception cref="AggregateException">One or more lights failed. The inner exceptions describe each failure.</exception>
    public void ExecuteAll(IDelcomCommand command)
    {
        var errors = new List<Exception>();
        foreach (DelcomLight light in Devices)
        {
            try
            {
                light.Execute(command);
            }
            catch (Exception ex) when (ex is DelcomException or ObjectDisposedException)
            {
                errors.Add(ex);
            }
        }

        if (errors.Count > 0)
        {
            throw new AggregateException("The command failed on one or more lights.", errors);
        }
    }

    /// <summary>Answers a query on one light.</summary>
    /// <typeparam name="TResult">The type of the answer.</typeparam>
    /// <param name="deviceId">The light's <see cref="DelcomLight.Id"/>.</param>
    /// <param name="query">The query.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="DelcomDeviceNotFoundException">No open light has that ID.</exception>
    public TResult Query<TResult>(string deviceId, IDelcomQuery<TResult> query) => GetRequired(deviceId).Query(query);

    /// <summary>Stops scanning, closes every light and completes <see cref="Events"/>.</summary>
    public void Dispose()
    {
        Stop();
        List<Entry> entries;
        lock (_scanLock)
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                entries = _byPath.Values.ToList();
                _byPath.Clear();
            }
        }

        foreach (Entry entry in entries)
        {
            entry.Forwarding.Dispose();
            entry.Light.Dispose();
        }

        _events.Complete();
    }

    private DelcomLight GetRequired(string deviceId) =>
        Find(deviceId) ?? throw new DelcomDeviceNotFoundException($"No open Delcom USB indicator has the ID '{deviceId}'.");

    private async Task ScanLoopAsync(TimeSpan interval, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(interval);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    Rescan();
                }
                catch (DelcomException)
                {
                    // Enumeration can fail transiently while devices are being plugged; try again next tick.
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private sealed record Entry(DelcomLight Light, IDisposable Forwarding);
}
