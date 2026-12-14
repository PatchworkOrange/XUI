using System.Net;
using System.Net.NetworkInformation;

namespace XUI.Net;

public sealed record XTraceHop(int Hop, IPAddress? Address, string? HostName, long RoundtripMs, IPStatus Status)
{
    public bool Reached => Status == IPStatus.Success;

    public override string ToString()
    {
        object obj;
        if (Address != null)
        {
            string hostName = HostName;
            obj = ((hostName != null && hostName.Length > 0) ? $"{hostName} [{Address}]" : Address.ToString());
        }
        else
        {
            obj = "*";
        }

        string value = (string)obj;
        return $"{Hop,2}  {((Address == null) ? "*" : (RoundtripMs + " ms")),-8}  {value}";
    }
}
