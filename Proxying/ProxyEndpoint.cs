using System.Net;

namespace XUI.Proxying;

/// <summary>
/// One proxy endpoint with optional embedded credentials.
/// </summary>
public sealed record ProxyEndpoint(
    string Scheme,
    string Host,
    int Port,
    string? Username = null,
    string? Password = null)
{
    public string Address => $"{Scheme}://{Host}:{Port}";

    /// <summary>
    /// Display form with the password masked.
    /// </summary>
    public string Display =>
        Username == null ? Address : $"{Scheme}://{Username}:••••••@{Host}:{Port}";

    /// <summary>
    /// Address without credentials (safe for logs/UI).
    /// </summary>
    public string HostPort => $"{Host}:{Port}";

    public WebProxy ToWebProxy()
    {
        var proxy = new WebProxy(Address) { BypassProxyOnLocal = false };
        if (Username != null)
        {
            proxy.Credentials = new NetworkCredential(Username, Password ?? "");
        }

        return proxy;
    }

    public ProxyEndpoint WithCredentials(string? username, string? password) =>
        this with
        {
            Username = username,
            Password = password
        };
}
