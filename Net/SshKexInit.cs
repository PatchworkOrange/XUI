namespace XUI.Net;

public sealed record SshKexInit(
    byte[] Cookie,
    string[] KexAlgorithms,
    string[] HostKeyAlgorithms,
    string[] EncryptionClientToServer,
    string[] EncryptionServerToClient,
    string[] MacClientToServer,
    string[] MacServerToClient,
    string[] CompressionClientToServer,
    string[] CompressionServerToClient,
    string[] LanguagesClientToServer,
    string[] LanguagesServerToClient,
    bool FirstKexPacketFollows);
