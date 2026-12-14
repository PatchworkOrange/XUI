using System.Net;

namespace XUI.Net;

public sealed record XNetConnection(
    string Protocol,
    IPEndPoint Local,
    IPEndPoint? Remote,
    string State,
    int Pid = 0,
    string? Process = null)
{
    public override string ToString()
    {
        string value = ((Remote == null) ? "*:*" : $"{Remote.Address}:{Remote.Port}");
        string value2 = ((Pid > 0) ? $"  {Pid}{((Process == null) ? "" : ("/" + Process))}" : "");
        return $"{Protocol,-5} {Local.Address}:{Local.Port,-6} {value,-22} {State}{value2}";
    }
}
