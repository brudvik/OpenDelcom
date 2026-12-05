using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace OpenDelcom.Events;

/// <summary>
/// A thread-safe event bus that carries <see cref="DelcomEvent"/>s. You can subscribe as an <see cref="IObservable{T}"/>
/// (works with Reactive Extensions, but does not need them) or read events with <c>await foreach</c>.
/// </summary>
/// <remarks>
/// <para>
/// Observers are called synchronously on the thread that publishes the event, usually a thread-pool
/// thread. UI applications must dispatch to their UI thread. Exceptions thrown by an observer are caught
/// so that one faulty subscriber cannot stop the device or the other subscribers.
/// </para>
/// <para>
/// Each <see cref="ReadAllAsync{TEvent}"/> reader gets its own unbounded buffer, so a slow reader never blocks the device.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using var subscription = light.Events.On&lt;ButtonPressedEvent&gt;(e => Console.WriteLine("Pressed!"));
///
/// await foreach (var e in light.Events.ReadAllAsync&lt;LightStateChangedEvent&gt;(cancellationToken))
/// {
///     Console.WriteLine($"Now lit: {e.Current.LitColors}");
/// }
/// </code>
/// </example>
public sealed class DelcomEventBus : IObservable<DelcomEvent>
{
    private readonly Lock _sync = new();
    private IObserver<DelcomEvent>[] _observers = [];
    private bool _completed;

    /// <summary>Subscribes an observer to all future events.</summary>
    /// <param name="observer">The observer.</param>
    /// <returns>A handle that ends the subscription when disposed.</returns>
    public IDisposable Subscribe(IObserver<DelcomEvent> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_sync)
        {
            if (_completed)
            {
                observer.OnCompleted();
                return EmptyDisposable.Instance;
            }

            _observers = [.. _observers, observer];
        }

        return new Subscription(this, observer);
    }

    /// <summary>
    /// Reads all future events of the given type until the stream completes or the token is cancelled.
    /// </summary>
    /// <typeparam name="TEvent">The event type to read. Use <see cref="DelcomEvent"/> to read everything.</typeparam>
    /// <param name="cancellationToken">A token that stops the reading.</param>
    /// <returns>An asynchronous sequence of events.</returns>
    public async IAsyncEnumerable<TEvent> ReadAllAsync<TEvent>([EnumeratorCancellation] CancellationToken cancellationToken = default)
        where TEvent : DelcomEvent
    {
        var channel = Channel.CreateUnbounded<TEvent>(new UnboundedChannelOptions { SingleReader = true });
        using IDisposable subscription = Subscribe(new ChannelObserver<TEvent>(channel.Writer));

        while (await channel.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            while (channel.Reader.TryRead(out TEvent? item))
            {
                yield return item;
            }
        }
    }

    /// <summary>Publishes an event to every current subscriber.</summary>
    /// <param name="event">The event.</param>
    internal void Publish(DelcomEvent @event)
    {
        IObserver<DelcomEvent>[] observers;
        lock (_sync)
        {
            if (_completed)
            {
                return;
            }

            observers = _observers;
        }

        foreach (IObserver<DelcomEvent> observer in observers)
        {
            try
            {
                observer.OnNext(@event);
            }
#pragma warning disable CA1031 // A faulty subscriber must not break the device or other subscribers.
            catch (Exception)
#pragma warning restore CA1031
            {
            }
        }
    }

    /// <summary>Ends the stream. Subscribers receive <see cref="IObserver{T}.OnCompleted"/>.</summary>
    internal void Complete()
    {
        IObserver<DelcomEvent>[] observers;
        lock (_sync)
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            observers = _observers;
            _observers = [];
        }

        foreach (IObserver<DelcomEvent> observer in observers)
        {
            try
            {
                observer.OnCompleted();
            }
#pragma warning disable CA1031 // See Publish.
            catch (Exception)
#pragma warning restore CA1031
            {
            }
        }
    }

    private void Unsubscribe(IObserver<DelcomEvent> observer)
    {
        lock (_sync)
        {
            _observers = Array.FindAll(_observers, o => !ReferenceEquals(o, observer));
        }
    }

    private sealed class Subscription(DelcomEventBus stream, IObserver<DelcomEvent> observer) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                stream.Unsubscribe(observer);
            }
        }
    }

    private sealed class ChannelObserver<TEvent>(ChannelWriter<TEvent> writer) : IObserver<DelcomEvent>
        where TEvent : DelcomEvent
    {
        public void OnNext(DelcomEvent value)
        {
            if (value is TEvent typed)
            {
                writer.TryWrite(typed);
            }
        }

        public void OnError(Exception error) => writer.TryComplete(error);

        public void OnCompleted() => writer.TryComplete();
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static readonly EmptyDisposable Instance = new();

        public void Dispose()
        {
        }
    }
}
