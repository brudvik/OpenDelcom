using Avalonia.Media;

namespace OpenDelcom.Studio.ViewModels;

/// <summary>One row in the live event log.</summary>
/// <param name="Time">The time of the event, formatted for display.</param>
/// <param name="Kind">The localized event type, such as "Button pressed".</param>
/// <param name="Detail">Extra information about the event.</param>
/// <param name="Accent">The color of the event type marker.</param>
public sealed record EventLogEntry(string Time, string Kind, string Detail, IBrush Accent);
