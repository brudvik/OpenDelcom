using System.Globalization;
using System.Runtime.CompilerServices;

namespace OpenDelcom.Studio.Localization;

/// <summary>The user interface languages.</summary>
public enum AppLanguage
{
    /// <summary>English.</summary>
    English,

    /// <summary>Norwegian (Bokmål).</summary>
    Norwegian,
}

/// <summary>
/// Strongly typed, immutable set of user interface strings for one language.
/// </summary>
/// <remarks>
/// Each property looks up its own name in the language table (<see cref="Strings"/>). The view binds to
/// <c>L.PropertyName</c>; switching language replaces the whole <see cref="Localizer"/> instance, which makes every
/// binding refresh at once. Strongly typed properties give compile-time checked bindings and work with trimming.
/// </remarks>
public sealed class Localizer
{
    private readonly IReadOnlyDictionary<string, string> _table;

    /// <summary>Initializes a new instance of the <see cref="Localizer"/> class.</summary>
    /// <param name="language">The language.</param>
    public Localizer(AppLanguage language)
    {
        Language = language;
        _table = language == AppLanguage.Norwegian ? Strings.Norwegian : Strings.English;
    }

    /// <summary>Gets the language of this string set.</summary>
    public AppLanguage Language { get; }

    /// <summary>Gets the language that matches the operating system's UI culture.</summary>
    public static AppLanguage SystemLanguage =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "nb" or "nn" or "no" ? AppLanguage.Norwegian : AppLanguage.English;

#pragma warning disable CS1591 // The properties are self-describing UI string keys; see Strings.cs for the texts.
    public string AppTitle => Get();
    public string AppSubtitle => Get();
    public string Connected => Get();
    public string NoDevice => Get();
    public string Serial => Get();
    public string Firmware => Get();
    public string FirmwareDate => Get();
    public string Product => Get();
    public string Colors => Get();
    public string ColorsHint => Get();
    public string Green => Get();
    public string Red => Get();
    public string Yellow => Get();
    public string AllOff => Get();
    public string Presets => Get();
    public string PresetsHint => Get();
    public string PresetAvailable => Get();
    public string PresetBusy => Get();
    public string PresetAway => Get();
    public string PresetDnd => Get();
    public string PresetParty => Get();
    public string Effects => Get();
    public string EffectsHint => Get();
    public string OnTime => Get();
    public string OffTime => Get();
    public string StepTime => Get();
    public string Flash => Get();
    public string Cycle => Get();
    public string StopEffects => Get();
    public string Extras => Get();
    public string Brightness => Get();
    public string BrightnessHint => Get();
    public string Beep => Get();
    public string BeepHint => Get();
    public string Button => Get();
    public string Pressed => Get();
    public string Released => Get();
    public string EventLog => Get();
    public string EventLogHint => Get();
    public string Clear => Get();
    public string Steady => Get();
    public string Flashing => Get();
    public string Off => Get();
    public string None => Get();
    public string Footer => Get();
    public string EventConnected => Get();
    public string EventDisconnected => Get();
    public string EventButtonPressed => Get();
    public string EventButtonReleased => Get();
    public string EventLightChanged => Get();
    public string EventCommand => Get();
    public string EventCommandFailed => Get();
    public string HeldFor => Get();
    public string Dismiss => Get();
    public string Ms => Get();
    public string About => Get();
    public string CreatedBy => Get();
    public string Contact => Get();
    public string SourceCode => Get();
    public string License => Get();
#pragma warning restore CS1591

    /// <summary>Formats a list of colors with localized names, for example "Green + Yellow".</summary>
    /// <param name="colors">The colors.</param>
    /// <returns>The localized text.</returns>
    public string ColorNames(LightColors colors)
    {
        var names = new List<string>(3);
        if ((colors & LightColors.Green) != 0)
        {
            names.Add(Green);
        }

        if ((colors & LightColors.Red) != 0)
        {
            names.Add(Red);
        }

        if ((colors & LightColors.Yellow) != 0)
        {
            names.Add(Yellow);
        }

        return names.Count == 0 ? None : string.Join(" + ", names);
    }

    /// <summary>Describes a light state, for example "Steady: Green · Flashing: Red".</summary>
    /// <param name="state">The state.</param>
    /// <returns>The localized text.</returns>
    public string Describe(LightState state)
    {
        if (state.IsOff)
        {
            return Off;
        }

        var parts = new List<string>(2);
        if (state.Steady != LightColors.None)
        {
            parts.Add($"{Steady}: {ColorNames(state.Steady)}");
        }

        if (state.Flashing != LightColors.None)
        {
            parts.Add($"{Flashing}: {ColorNames(state.Flashing)}");
        }

        return string.Join("  ·  ", parts);
    }

    private string Get([CallerMemberName] string key = "") => _table.TryGetValue(key, out string? value) ? value : key;
}
