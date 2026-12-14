namespace XUI.Proxying;

/// <summary>
/// How credentials from the user list are paired with proxies.
/// </summary>
public enum CredentialMode
{
    /// <summary>
    /// No list credentials (only credentials embedded in each proxy line).
    /// </summary>
    None,

    /// <summary>
    /// Credential i pairs with proxy i (wrapping).
    /// </summary>
    Paired,

    /// <summary>
    /// Credentials advance round-robin on every rotation.
    /// </summary>
    RoundRobin,

    /// <summary>
    /// A random credential is chosen on every rotation.
    /// </summary>
    Random,
}
