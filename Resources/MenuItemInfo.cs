namespace XUI.Resources;

/// <summary>
/// One MENUITEMTEMPLATE entry.
/// </summary>
public sealed record MenuItemInfo(ushort Flags, ushort Id, string Text)
{
    public bool IsPopup => (Flags & 0x0010) != 0;
    public bool IsEnd => (Flags & 0x0080) != 0;
}
