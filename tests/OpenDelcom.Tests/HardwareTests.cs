using OpenDelcom.Transport;

namespace OpenDelcom.Tests;

/// <summary>
/// Tests against a real, attached indicator. They are skipped when no device is present (for example in CI).
/// Run only these with: <c>dotnet test --filter-trait "Category=Hardware"</c>.
/// </summary>
/// <remarks>The tests briefly change the light and turn it off afterwards.</remarks>
[Trait("Category", "Hardware")]
public class HardwareTests
{
    private static DelcomLight OpenOrSkip()
    {
        Assert.SkipUnless(HidTransport.IsSupported, "No built-in transport for this OS.");
        DelcomLight? light = null;
        try
        {
            light = DelcomLight.TryOpenFirst();
        }
        catch (DelcomAccessDeniedException ex)
        {
            Assert.Skip($"Device present but not accessible: {ex.Message}");
        }

        Assert.SkipWhen(light is null, "No Delcom indicator attached.");
        return light!;
    }

    [Fact]
    public void ReadsFirmwareInfo()
    {
        using DelcomLight light = OpenOrSkip();

        FirmwareInfo info = light.ReadFirmwareInfo();

        Assert.NotEqual(0u, info.SerialNumber);
        Assert.Equal(info.SerialNumber.ToString(System.Globalization.CultureInfo.InvariantCulture), light.Id);
    }

    [Fact]
    public void SetColorIsReadBackFromPorts()
    {
        using DelcomLight light = OpenOrSkip();
        light.TurnOffOnDispose = true;

        foreach (LightColors color in new[] { LightColors.Green, LightColors.Red, LightColors.Yellow, LightColors.Green | LightColors.Red })
        {
            light.SetColor(color);
            Assert.Equal(color, light.ReadPorts().LitColors);
        }

        light.TurnOffAll();
        Assert.Equal(LightColors.None, light.ReadPorts().LitColors);
    }
}
