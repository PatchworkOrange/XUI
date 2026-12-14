namespace XUI.Net;

public sealed record GopherItem(GopherItemType Type, string Display, string Selector, string Host, int Port)
{
    public bool IsInformational
    {
        get
        {
            GopherItemType type = Type;
            return type == GopherItemType.Error || type == GopherItemType.Info;
        }
    }

    public bool IsDownloadable
    {
        get
        {
            switch (Type)
            {
                case GopherItemType.Text:
                case GopherItemType.BinHex:
                case GopherItemType.Dos:
                case GopherItemType.Binary:
                case GopherItemType.Image:
                case GopherItemType.Doc:
                case GopherItemType.Gif:
                case GopherItemType.Sound:
                    return true;
                default:
                    return false;
            }
        }
    }

    public string Url => $"gopher://{Host}:{Port}/{(char)(ushort)Type}{Selector}";
}
