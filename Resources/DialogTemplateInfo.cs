namespace XUI.Resources;

/// <summary>
/// Parsed DLGTEMPLATE header + items.
/// </summary>
public sealed class DialogTemplateInfo
{
    public uint Style
 { get; init; }

    public uint ExStyle
 { get; init; }

    public short X
 { get; init; }

    public short Y
 { get; init; }

    public short Cx
 { get; init; }

    public short Cy
 { get; init; }

    public string Caption { get; init; } = "";

    public string? MenuName
 { get; init; }

    public string? ClassName
 { get; init; }

    public List<DialogItemInfo> Items { get; init; } = [];
}
