namespace XUI.Net;

public sealed partial class IacParser
{
    public readonly record struct Reply(byte PeerCommand, byte Option, byte ResponseCommand);
}
