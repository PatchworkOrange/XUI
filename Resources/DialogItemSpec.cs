namespace XUI.Resources;

/// <summary>
/// One control on a dialog-designer surface (dialog units).
/// </summary>
public sealed record DialogItemSpec(
    string ClassName,
    int Id,
    string Caption,
    short X,
    short Y,
    short Cx,
    short Cy,
    uint Style = 0x50010000);
