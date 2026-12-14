namespace XUI.Resources;

/// <summary>
/// Parsed MENURESOURCE template (flat item list).
/// </summary>
public sealed class MenuTemplateInfo
{
    public ushort Version
 { get; set; }

    public List<MenuItemInfo> Items { get; init; } = [];
}
