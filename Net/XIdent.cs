namespace XUI.Net;

public static class XIdent
{
    public static string BuildQuery(int serverPort, int clientPort)
    {
        return $"{serverPort}, {clientPort}\r\n";
    }

    public static (bool Ok, string? UserId, string? OsType, string? Error) ParseResponse(string line)
    {
        string[] array = line.Split(':');
        if (array.Length >= 2 && array[1].Trim().Equals("USERID", StringComparison.OrdinalIgnoreCase))
        {
            return (Ok: true, UserId: (array.Length >= 4) ? array[3].Trim() : null, OsType: array[2].Trim(), Error: null);
        }

        if (array.Length >= 3 && array[1].Trim().Equals("ERROR", StringComparison.OrdinalIgnoreCase))
        {
            return (Ok: false, UserId: null, OsType: null, Error: array[2].Trim());
        }

        return (Ok: false, UserId: null, OsType: null, Error: "malformed");
    }
}
