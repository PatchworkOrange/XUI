namespace XUI.Net;

public sealed record TorrentFileEntry(string Path, long Length)
{
    public override string ToString()
    {
        return Path + " (" + XTorrent.HumanSize(Length) + ")";
    }
}
