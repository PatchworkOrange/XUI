namespace XUI.Net;

public sealed record XDnsMessage(
    ushort Id,
    bool IsResponse,
    bool Truncated,
    int ResponseCode,
    IReadOnlyList<(string Name, XDnsType Type)> Questions,
    IReadOnlyList<XDnsRecord> Answers,
    IReadOnlyList<XDnsRecord> Authorities,
    IReadOnlyList<XDnsRecord> Additionals)
{
    public string ResponseCodeText
    {
        get
        {
            int responseCode = ResponseCode;
            if (1 == 0)
            {
            }

            string result = responseCode switch
            {
                0 => "NOERROR",
                1 => "FORMERR",
                2 => "SERVFAIL",
                3 => "NXDOMAIN",
                4 => "NOTIMP",
                5 => "REFUSED",
                _ => $"RCODE{ResponseCode}",
            };
            if (1 == 0)
            {
            }

            return result;
        }
    }
}
