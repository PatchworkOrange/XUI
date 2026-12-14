namespace XUI.Resources;

/// <summary>
/// A designed dialog resource (name, caption, size in dialog units, controls).
/// </summary>
public sealed record DialogSpec(
    string Name,
    string Caption,
    short Width,
    short Height,
    List<DialogItemSpec> Items);
