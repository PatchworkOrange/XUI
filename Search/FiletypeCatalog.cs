namespace XUI.Search;

/// <summary>
/// Common file extensions offered by the filetype/documents search modes.
/// </summary>
public static class FiletypeCatalog
{
    public static IReadOnlyList<string> Extensions
 { get; } =
    [
        // documents & ebooks
        "pdf", "doc", "docx", "xls", "xlsx", "ppt", "pptx", "txt", "rtf", "odt", "ods", "odp",
        "epub", "mobi", "csv", "json", "xml", "md",
        // audio
        "mp3", "wav", "flac", "ogg", "m4a", "aac",
        // video
        "mp4", "mkv", "avi", "mov", "webm", "wmv",
        // archives & disk images
        "zip", "rar", "7z", "tar", "gz", "iso", "dmg", "img",
        // images
        "jpg", "png", "gif", "webp", "svg", "tif",
        // code & web
        "html", "css", "js", "py", "java", "cpp", "cs", "sql",
        // fonts & vector
        "ttf", "otf", "woff2", "psd", "ai", "eps",
    ];
}
