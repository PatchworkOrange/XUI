using System.Text;

namespace XUI.Net;

public static class XMime
{
    public static string Build(
        string from,
        IEnumerable<string> to,
        string subject,
        string body,
        bool html = false,
        IEnumerable<MailAttachment>? attachments = null,
        IEnumerable<string>? cc = null)
    {
        StringBuilder stringBuilder = new StringBuilder();
        List<string> values = to.ToList();
        stringBuilder.Append("From: ").Append(from).Append("\r\n");
        stringBuilder.Append("To: ").Append(string.Join(", ", values)).Append("\r\n");
        if (cc != null)
        {
            List<string> list = cc.ToList();
            if (list.Count > 0)
            {
                stringBuilder.Append("Cc: ").Append(string.Join(", ", list)).Append("\r\n");
            }
        }

        stringBuilder.Append("Subject: ").Append(subject).Append("\r\n");
        stringBuilder.Append("Date: ").Append(DateTime.UtcNow.ToString("r")).Append("\r\n");
        stringBuilder.Append("MIME-Version: 1.0\r\n");
        List<MailAttachment> list2 = attachments?.ToList();
        string value = (html ? "text/html" : "text/plain");
        if (list2 == null || list2.Count == 0)
        {
            stringBuilder.Append("Content-Type: ").Append(value).Append("; charset=utf-8\r\n\r\n");
            stringBuilder.Append(body);
        }
        else
        {
            string value2 = "X_" + Guid.NewGuid().ToString("N");
            stringBuilder.Append("Content-Type: multipart/mixed; boundary=\"").Append(value2).Append("\"\r\n\r\n");
            stringBuilder.Append("--").Append(value2).Append("\r\n");
            stringBuilder.Append("Content-Type: ").Append(value).Append("; charset=utf-8\r\n\r\n");
            stringBuilder.Append(body).Append("\r\n");
            foreach (MailAttachment item in list2)
            {
                stringBuilder.Append("--").Append(value2).Append("\r\n");
                stringBuilder.Append("Content-Type: ").Append(item.ContentType).Append("; name=\"")
                    .Append(item.FileName)
                    .Append("\"\r\n");
                stringBuilder.Append("Content-Transfer-Encoding: base64\r\n");
                stringBuilder.Append("Content-Disposition: attachment; filename=\"").Append(item.FileName).Append("\"\r\n\r\n");
                stringBuilder.Append(Convert.ToBase64String(item.Content, Base64FormattingOptions.InsertLineBreaks)).Append("\r\n");
            }

            stringBuilder.Append("--").Append(value2).Append("--\r\n");
        }

        return stringBuilder.ToString();
    }

    public static string DotStuff(string message)
    {
        StringBuilder stringBuilder = new StringBuilder(message.Length + 16);
        string[] array = message.Split("\r\n");
        foreach (string text in array)
        {
            if (text.StartsWith('.'))
            {
                stringBuilder.Append('.');
            }

            stringBuilder.Append(text).Append("\r\n");
        }

        return stringBuilder.ToString();
    }
}
