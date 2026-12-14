namespace XUI.MediaMetadata;

/// <summary>
/// One metadata field found in a media file (grouped, e.g. EXIF/GPS/ID3v2/PNG).
/// </summary>
public sealed record MediaTag(string Group, string Name, string Value);
