namespace XUI.Files;

/// <summary>
/// Maps between file extensions and MIME types (a broad, offline table). Pure and testable.
/// </summary>
public static class XMime
{
    private static readonly Dictionary<string, string> ExtToMime = new(StringComparer.OrdinalIgnoreCase)
    {
        ["txt"] = "text/plain",
        ["md"] = "text/markdown",
        ["csv"] = "text/csv",
        ["tsv"] = "text/tab-separated-values",
        ["html"] = "text/html",
        ["htm"] = "text/html",
        ["css"] = "text/css",
        ["js"] = "text/javascript",
        ["json"] = "application/json",
        ["xml"] = "application/xml",
        ["yaml"] = "application/yaml",
        ["yml"] = "application/yaml",
        ["pdf"] = "application/pdf",
        ["rtf"] = "application/rtf",
        ["ini"] = "text/plain",
        ["log"] = "text/plain",
        ["png"] = "image/png",
        ["jpg"] = "image/jpeg",
        ["jpeg"] = "image/jpeg",
        ["gif"] = "image/gif",
        ["bmp"] = "image/bmp",
        ["webp"] = "image/webp",
        ["tif"] = "image/tiff",
        ["tiff"] = "image/tiff",
        ["ico"] = "image/x-icon",
        ["svg"] = "image/svg+xml",
        ["heic"] = "image/heic",
        ["avif"] = "image/avif",
        ["mp3"] = "audio/mpeg",
        ["wav"] = "audio/wav",
        ["flac"] = "audio/flac",
        ["ogg"] = "audio/ogg",
        ["m4a"] = "audio/mp4",
        ["aac"] = "audio/aac",
        ["opus"] = "audio/opus",
        ["mid"] = "audio/midi",
        ["mp4"] = "video/mp4",
        ["mkv"] = "video/x-matroska",
        ["avi"] = "video/x-msvideo",
        ["mov"] = "video/quicktime",
        ["webm"] = "video/webm",
        ["wmv"] = "video/x-ms-wmv",
        ["flv"] = "video/x-flv",
        ["m4v"] = "video/mp4",
        ["zip"] = "application/zip",
        ["gz"] = "application/gzip",
        ["tar"] = "application/x-tar",
        ["bz2"] = "application/x-bzip2",
        ["7z"] = "application/x-7z-compressed",
        ["rar"] = "application/vnd.rar",
        ["xz"] = "application/x-xz",
        ["zst"] = "application/zstd",
        ["doc"] = "application/msword",
        ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ["xls"] = "application/vnd.ms-excel",
        ["xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ["ppt"] = "application/vnd.ms-powerpoint",
        ["pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ["exe"] = "application/vnd.microsoft.portable-executable",
        ["dll"] = "application/x-msdownload",
        ["wasm"] = "application/wasm",
        ["sqlite"] = "application/vnd.sqlite3",
        ["db"] = "application/vnd.sqlite3",
        ["ttf"] = "font/ttf",
        ["otf"] = "font/otf",
        ["woff"] = "font/woff",
        ["woff2"] = "font/woff2",
        ["cs"] = "text/plain",
        ["py"] = "text/x-python",
        ["c"] = "text/x-c",
        ["cpp"] = "text/x-c",
        ["h"] = "text/x-c",
    };

    private static readonly Dictionary<string, string> MimeToExt = Build();

    /// <summary>
    /// MIME type for a file name or extension (with or without a leading dot). Defaults to octet-stream.
    /// </summary>
    public static string ForFile(string fileNameOrExt)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrExt))
        {
            return "application/octet-stream";
        }

        string ext = fileNameOrExt.Contains('.') ? Path.GetExtension(fileNameOrExt).TrimStart('.') : fileNameOrExt.TrimStart('.');
        return ExtToMime.TryGetValue(ext, out var m) ? m : "application/octet-stream";
    }

    /// <summary>
    /// A typical extension (no dot) for a MIME type, or null.
    /// </summary>
    public static string? ExtensionFor(string mime)
    {
        if (string.IsNullOrWhiteSpace(mime))
        {
            return null;
        }

        int semi = mime.IndexOf(';');
        if (semi >= 0)
        {
            mime = mime[..semi];
        }

        return MimeToExt.TryGetValue(mime.Trim(), out var e) ? e : null;
    }

    /// <summary>
    /// True if the MIME type denotes text.
    /// </summary>
    public static bool IsText(string mime) =>
        mime.StartsWith("text/", StringComparison.OrdinalIgnoreCase) ||
        mime is "application/json" or "application/xml" or "application/yaml" or "image/svg+xml";

    private static Dictionary<string, string> Build()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (ext, mime) in ExtToMime)
        {
            d.TryAdd(mime, ext);
        }

        return d;
    }
}
