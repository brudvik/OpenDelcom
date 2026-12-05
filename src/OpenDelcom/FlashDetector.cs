namespace OpenDelcom;

/// <summary>
/// Recognizes flashing colors from a series of port readings.
/// </summary>
/// <remarks>
/// The device does not report which colors are in flash mode, and a flashing pin toggles between on and off.
/// A color that toggles at least <see cref="MinToggles"/> times within <see cref="Window"/> is therefore
/// treated as flashing. This catches flash mode started by another program or another process. A color stops
/// counting as flashing once it has been still for 1.5 × its longest observed gap (plus <see cref="StopMargin"/>),
/// or has not toggled for <see cref="Window"/>.
/// </remarks>
internal sealed class FlashDetector
{
    /// <summary>
    /// How far back toggles are counted: 7 s, a little longer than the longest possible flash cycle
    /// (2 × 255 × 12.8 ms ≈ 6.5 s).
    /// </summary>
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(7);

    /// <summary>The number of toggles within <see cref="Window"/> that marks a color as flashing (on → off → on).</summary>
    public const int MinToggles = 3;

    /// <summary>Extra slack added to the stop test, to absorb polling jitter.</summary>
    public static readonly TimeSpan StopMargin = TimeSpan.FromMilliseconds(100);

    private readonly Queue<DateTimeOffset>[] _toggles =
        Enumerable.Range(0, Protocol.DelcomProtocol.LedPinCount).Select(_ => new Queue<DateTimeOffset>()).ToArray();

    /// <summary>Forgets all toggle history, for example after a local command changed the light on purpose.</summary>
    public void Reset()
    {
        foreach (Queue<DateTimeOffset> queue in _toggles)
        {
            queue.Clear();
        }
    }

    /// <summary>Records a reading and returns the colors that currently count as flashing.</summary>
    /// <param name="previous">The lit colors of the previous reading, or <see langword="null"/> for the first reading.</param>
    /// <param name="current">The lit colors of this reading.</param>
    /// <param name="now">The time of this reading.</param>
    /// <returns>The colors detected as flashing.</returns>
    public LightColors Observe(LightColors? previous, LightColors current, DateTimeOffset now)
    {
        LightColors changed = previous is { } p ? p ^ current : LightColors.None;
        LightColors flashing = LightColors.None;

        for (int pin = 0; pin < _toggles.Length; pin++)
        {
            var color = (LightColors)(1 << pin);
            Queue<DateTimeOffset> queue = _toggles[pin];

            if ((changed & color) != 0)
            {
                queue.Enqueue(now);
            }

            while (queue.Count > 0 && now - queue.Peek() > Window)
            {
                queue.Dequeue();
            }

            if (queue.Count >= MinToggles)
            {
                // Flashing stopped if the pin has been still for clearly longer than its longest gap so far.
                TimeSpan longestGap = TimeSpan.Zero;
                DateTimeOffset? last = null;
                foreach (DateTimeOffset t in queue)
                {
                    if (last is { } l && t - l > longestGap)
                    {
                        longestGap = t - l;
                    }

                    last = t;
                }

                if (now - last!.Value > (longestGap * 1.5) + StopMargin)
                {
                    queue.Clear();
                }
                else
                {
                    flashing |= color;
                }
            }
        }

        return flashing;
    }
}
