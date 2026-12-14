namespace XUI.Net;

public sealed record SnmpMessage(
    int Version,
    string Community,
    int RequestId,
    int ErrorStatus,
    int ErrorIndex,
    IReadOnlyList<SnmpVarBind> VarBinds)
{
    public string ErrorText
    {
        get
        {
            int errorStatus = ErrorStatus;
            if (1 == 0)
            {
            }

            string result = errorStatus switch
            {
                0 => "noError",
                1 => "tooBig",
                2 => "noSuchName",
                3 => "badValue",
                4 => "readOnly",
                5 => "genErr",
                _ => $"error{ErrorStatus}",
            };
            if (1 == 0)
            {
            }

            return result;
        }
    }
}
