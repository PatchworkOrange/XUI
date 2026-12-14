namespace XUI.Proxying;

/// <summary>
/// One username/password pair from a credentials list.
/// </summary>
public sealed record ProxyCredential(string Username, string Password)
{
    public string Display => $"{Username}:••••••";
}
