using System.Text;

namespace XUI.Files;

/// <summary>
/// A parsed data: URI — its MIME type and decoded bytes.
/// </summary>
public sealed record XDataUriContent(string Mime, byte[] Data, bool WasBase64)
{
    /// <summary>
    /// The payload decoded as UTF-8 text.
    /// </summary>
    public string Text => Encoding.UTF8.GetString(Data);
}
