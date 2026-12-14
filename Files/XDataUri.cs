using System.Text;

namespace XUI.Files;

/// <summary>
/// Build and parse RFC-2397 <c>data:</c> URIs (e.g. <c>data:image/png;base64,iVBOR…</c>). Pure and unit-testable.
/// </summary>
public static class XDataUri
{
    /// <summary>
    /// Build a data URI from bytes (base64 by default).
    /// </summary>
    public static string Build(byte[] data, string mime = "application/octet-stream", bool base64 = true)
    {
        ArgumentNullException.ThrowIfNull(data);
        return base64
            ? $"data:{mime};base64,{Convert.ToBase64String(data)}"
            : $"data:{mime},{Uri.EscapeDataString(Encoding.UTF8.GetString(data))}";
    }

    /// <summary>
    /// Build a data URI from text.
    /// </summary>
    public static string BuildText(string text, string mime = "text/plain", bool base64 = false)
        => Build(Encoding.UTF8.GetBytes(text), mime, base64);

    /// <summary>
    /// Build a data URI for an image file, choosing the MIME from its content.
    /// </summary>
    public static string BuildImageFile(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        return Build(bytes, XFileType.Mime(XFileType.Detect(bytes)), base64: true);
    }

    /// <summary>
    /// Parse a data: URI into its MIME type and bytes.
    /// </summary>
    public static XDataUriContent Parse(string uri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);
        if (!uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException("Not a data: URI.");
        }

        int comma = uri.IndexOf(',');
        if (comma < 0)
        {
            throw new FormatException("data: URI is missing the comma separator.");
        }

        string meta = uri[5..comma];
        string payload = uri[(comma + 1)..];
        bool base64 = meta.EndsWith(";base64", StringComparison.OrdinalIgnoreCase);
        if (base64)
        {
            meta = meta[..^7];
        }

        string mime = meta.Length == 0 ? "text/plain;charset=US-ASCII" : meta;

        byte[] data = base64 ? Convert.FromBase64String(payload) : Encoding.UTF8.GetBytes(Uri.UnescapeDataString(payload));
        return new XDataUriContent(mime, data, base64);
    }

    /// <summary>
    /// True if the string looks like a data: URI.
    /// </summary>
    public static bool IsDataUri(string s) => s is not null && s.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && s.Contains(',');
}
