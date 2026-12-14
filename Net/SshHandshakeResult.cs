namespace XUI.Net;

public sealed record SshHandshakeResult(
    SshBanner ServerBanner,
    SshKexInit ServerKexInit,
    string? NegotiatedKex,
    string? NegotiatedHostKey,
    string? CipherClientToServer,
    string? CipherServerToClient,
    string? MacClientToServer,
    string? MacServerToClient);
