namespace XUI.Net;

public sealed record MailAttachment(string FileName, byte[] Content, string ContentType = "application/octet-stream");
