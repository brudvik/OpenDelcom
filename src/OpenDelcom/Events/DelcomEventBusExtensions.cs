namespace OpenDelcom.Events;

/// <summary>
/// Convenience methods for subscribing to a <see cref="DelcomEventBus"/> with delegates,
/// so you do not need Reactive Extensions.
/// </summary>
public static class DelcomEventBusExtensions
{
    /// <summary>Calls <paramref name="handler"/> for every event.</summary>
    /// <param name="stream">The event stream.</param>
    /// <param name="handler">The callback.</param>
    /// <returns>A handle that ends the subscription when disposed.</returns>
    public static IDisposable Subscribe(this DelcomEventBus stream, Action<DelcomEvent> handler)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(handler);
        return stream.Subscribe(new DelegateObserver<DelcomEvent>(handler));
    }

    /// <summary>Calls <paramref name="handler"/> for every event of type <typeparamref name="TEvent"/>.</summary>
    /// <typeparam name="TEvent">The event type to react to.</typeparam>
    /// <param name="stream">The event stream.</param>
    /// <param name="handler">The callback.</param>
    /// <returns>A handle that ends the subscription when disposed.</returns>
    /// <example>
    /// <code>
    /// using var sub = light.Events.On&lt;ButtonPressedEvent&gt;(_ => light.SetColor(LightColors.Red));
    /// </code>
    /// </example>
    public static IDisposable On<TEvent>(this DelcomEventBus stream, Action<TEvent> handler)
        where TEvent : DelcomEvent
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(handler);
        return stream.Subscribe(new DelegateObserver<TEvent>(handler));
    }

    private sealed class DelegateObserver<TEvent>(Action<TEvent> handler) : IObserver<DelcomEvent>
        where TEvent : DelcomEvent
    {
        public void OnNext(DelcomEvent value)
        {
            if (value is TEvent typed)
            {
                handler(typed);
            }
        }

        public void OnError(Exception error)
        {
        }

        public void OnCompleted()
        {
        }
    }
}
