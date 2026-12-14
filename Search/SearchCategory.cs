namespace XUI.Search;

/// <summary>
/// One metasearch category (Web, Images, Source Code, ...).
/// </summary>
public sealed record SearchCategory(string Id, string Name, string Description)
{
    public const string Web = "web";
    public const string Ai = "ai";
    public const string Images = "images";
    public const string Videos = "videos";
    public const string News = "news";
    public const string Forums = "forums";
    public const string Books = "books";
    public const string Documents = "documents";
    public const string Academic = "academic";
    public const string SourceCode = "sourcecode";
    public const string Files = "files";
    public const string Maps = "maps";
    public const string Torrents = "torrents";
    public const string Domain = "domain";
    public const string Filetypes = "filetypes";
    public const string Jobs = "jobs";
}
