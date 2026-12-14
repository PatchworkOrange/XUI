namespace XUI.Net;

public sealed record SmtpReply(int Code, string Text)
{
    public bool Ok
    {
        get
        {
            int code = Code;
            return code >= 200 && code < 400;
        }
    }
}
