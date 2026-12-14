namespace XUI.Net;

public sealed record XFtpReply(int Code, string Text)
{
    public bool IsPositive
    {
        get
        {
            int code = Code;
            return code >= 200 && code < 400;
        }
    }

    public bool IsIntermediate
    {
        get
        {
            int code = Code;
            return code >= 300 && code < 400;
        }
    }

    public bool IsError => Code >= 400;
}
