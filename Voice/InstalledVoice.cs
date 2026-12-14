namespace XUI.Voice;

/// <summary>
/// One installed SAPI speech voice.
/// </summary>
public sealed record InstalledVoice(string Name, string CultureName, string Gender);
