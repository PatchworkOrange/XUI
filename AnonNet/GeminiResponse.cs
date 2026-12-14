namespace XUI.AnonNet;

/// <summary>
/// A Gemini response: status code, MIME/meta string, and body (text and/or bytes).
/// </summary>
public sealed record GeminiResponse(
    string Url,
    int Status,
    string Meta,
    string BodyText,
    byte[] BodyBytes)
{
    public bool IsSuccess => Status is >= 20 and <= 29;
    public bool IsInput => Status is 10 or 11;
    public bool IsRedirect => Status is >= 30 and <= 33;
}
