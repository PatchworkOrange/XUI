namespace XUI.Resources;

/// <summary>
/// Standard PE resource type identifiers (RT_*) and their names.
/// </summary>
public static class ResourceTypeIds
{
    public const int Cursor = 1;
    public const int Bitmap = 2;
    public const int Icon = 3;
    public const int Menu = 4;
    public const int Dialog = 5;
    public const int String = 6;
    public const int FontDir = 7;
    public const int Font = 8;
    public const int Accelerator = 9;
    public const int RcData = 10;
    public const int MessageTable = 11;
    public const int GroupCursor = 12;
    public const int GroupIcon = 14;
    public const int Version = 16;
    public const int DlgInclude = 17;
    public const int PlugPlay = 19;
    public const int Vxd = 20;
    public const int AniCursor = 21;
    public const int AniIcon = 22;
    public const int Html = 23;
    public const int Manifest = 24;

    private static readonly Dictionary<int, string> Names = new()
    {
        [Cursor] = "RT_CURSOR",
        [Bitmap] = "RT_BITMAP",
        [Icon] = "RT_ICON",
        [Menu] = "RT_MENU",
        [Dialog] = "RT_DIALOG",
        [String] = "RT_STRING",
        [FontDir] = "RT_FONTDIR",
        [Font] = "RT_FONT",
        [Accelerator] = "RT_ACCELERATOR",
        [RcData] = "RCDATA",
        [MessageTable] = "RT_MESSAGETABLE",
        [GroupCursor] = "RT_GROUP_CURSOR",
        [GroupIcon] = "RT_GROUP_ICON",
        [Version] = "RT_VERSION",
        [DlgInclude] = "RT_DLGINCLUDE",
        [PlugPlay] = "RT_PLUGPLAY",
        [Vxd] = "RT_VXD",
        [AniCursor] = "RT_ANICURSOR",
        [AniIcon] = "RT_ANIICON",
        [Html] = "RT_HTML",
        [Manifest] = "RT_MANIFEST",
    };

    public static string NameFor(int typeId) =>
        Names.TryGetValue(typeId, out string? name) ? name : $"TYPE_{typeId}";

    public static int? IdForName(string name)
    {
        foreach (var (id, candidate) in Names)
        {
            if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase))
            {
                return id;
            }
        }

        return null;
    }
}
