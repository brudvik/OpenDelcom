namespace OpenDelcom.Tests;

/// <summary>Tests of the flash recognition used while monitoring.</summary>
public class FlashDetectorTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Observe_DetectsColorAfterThreeToggles()
    {
        var detector = new FlashDetector();
        LightColors? previous = null;
        LightColors result = LightColors.None;
        LightColors[] readings = [LightColors.None, LightColors.Red, LightColors.None, LightColors.Red];

        for (int i = 0; i < readings.Length; i++)
        {
            result = detector.Observe(previous, readings[i], T0.AddMilliseconds(200 * i));
            previous = readings[i];
            if (i < 3)
            {
                Assert.Equal(LightColors.None, result);
            }
        }

        Assert.Equal(LightColors.Red, result);
    }

    [Fact]
    public void Observe_StopsDetectingWhenColorStaysStill()
    {
        var detector = new FlashDetector();
        LightColors? previous = null;
        LightColors[] readings = [LightColors.None, LightColors.Red, LightColors.None, LightColors.Red];
        for (int i = 0; i < readings.Length; i++)
        {
            detector.Observe(previous, readings[i], T0.AddMilliseconds(200 * i));
            previous = readings[i];
        }

        // 200 ms gaps; after 1.5 × 200 ms + margin without a toggle it counts as stopped.
        Assert.Equal(LightColors.Red, detector.Observe(LightColors.Red, LightColors.Red, T0.AddMilliseconds(800)));
        Assert.Equal(LightColors.None, detector.Observe(LightColors.Red, LightColors.Red, T0.AddMilliseconds(1100)));
    }

    [Fact]
    public void Reset_ForgetsHistory()
    {
        var detector = new FlashDetector();
        detector.Observe(null, LightColors.None, T0);
        detector.Observe(LightColors.None, LightColors.Red, T0.AddMilliseconds(100));
        detector.Observe(LightColors.Red, LightColors.None, T0.AddMilliseconds(200));

        detector.Reset();

        Assert.Equal(LightColors.None, detector.Observe(LightColors.None, LightColors.Red, T0.AddMilliseconds(300)));
    }
}
