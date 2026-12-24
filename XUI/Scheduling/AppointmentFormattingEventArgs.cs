using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// Lets the app color or decorate an occurrence (e.g. by data in Tag).
/// </summary>
public class AppointmentFormattingEventArgs(AppointmentOccurrence occurrence, Color color) : EventArgs
{
    public AppointmentOccurrence Occurrence { get; } = occurrence;

    /// <summary>
    /// The stripe / fill color (defaults to the label color).
    /// </summary>
    public Color Color { get; set; } = color;

    /// <summary>
    /// An extra Segoe Fluent glyph drawn before the subject.
    /// </summary>
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph { get; set; } = "";
}
