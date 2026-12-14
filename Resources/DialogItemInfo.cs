namespace XUI.Resources;

/// <summary>
/// One DLGITEMTEMPLATE control from a dialog template.
/// </summary>
public sealed record DialogItemInfo(
    uint Style,
    short X,
    short Y,
    short Cx,
    short Cy,
    int Id,
    string ClassName,
    string Title);
