namespace XUI.Net;

public sealed record XPortResult(int Port, bool Open, string? Service)
{
    public override string ToString()
    {
        return $"{Port,-6} {(Open ? "open" : "closed"),-7} {Service}".TrimEnd();
    }
}
