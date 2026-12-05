namespace OpenDelcom;

/// <summary>Helper methods for <see cref="LightColors"/>.</summary>
public static class LightColorsExtensions
{
    /// <summary>
    /// Formats colors as readable text, such as <c>"Green, Yellow"</c> or <c>"None"</c>.
    /// </summary>
    /// <remarks>
    /// Unlike <see cref="Enum.ToString()"/>, which may print either name for pin 2 because
    /// <see cref="LightColors.Yellow"/> and <see cref="LightColors.Blue"/> share a value,
    /// this method always uses the name you choose.
    /// </remarks>
    /// <param name="colors">The colors.</param>
    /// <param name="thirdColorIsBlue"><see langword="true"/> to name pin 2 "Blue" instead of "Yellow".</param>
    /// <returns>The text.</returns>
    public static string ToDisplayString(this LightColors colors, bool thirdColorIsBlue = false)
    {
        var names = new List<string>(3);
        if ((colors & LightColors.Green) != 0)
        {
            names.Add("Green");
        }

        if ((colors & LightColors.Red) != 0)
        {
            names.Add("Red");
        }

        if ((colors & LightColors.Yellow) != 0)
        {
            names.Add(thirdColorIsBlue ? "Blue" : "Yellow");
        }

        return names.Count == 0 ? "None" : string.Join(", ", names);
    }
}
