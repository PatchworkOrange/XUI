namespace XUI.Media;

/// <summary>
/// One subtitle cue: a time range and its text.
/// </summary>
public sealed record SubtitleCue(TimeSpan Start, TimeSpan End, string Text)
{
    public TimeSpan Duration => End - Start;

    public override string ToString() => $"{Start:hh\\:mm\\:ss} → {End:hh\\:mm\\:ss}  {Text.Replace('\n', ' ')}";
}
