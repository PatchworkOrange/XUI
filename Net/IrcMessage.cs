namespace XUI.Net;

public sealed record IrcMessage(string? Prefix, string Command, IReadOnlyList<string> Parameters)
{
    public string? Nick
    {
        get
        {
            if (string.IsNullOrEmpty(Prefix))
            {
                return null;
            }

            int num = Prefix.IndexOf('!');
            return (num < 0) ? Prefix : Prefix.Substring(0, num);
        }
    }

    public string Trailing
    {
        get
        {
            string result;
            if (Parameters.Count <= 0)
            {
                result = "";
            }
            else
            {
                IReadOnlyList<string> parameters = Parameters;
                result = parameters[parameters.Count - 1];
            }

            return result;
        }
    }
}
