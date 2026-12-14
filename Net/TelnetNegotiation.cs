namespace XUI.Net;

public sealed record TelnetNegotiation(byte Command, byte Option, byte Response);
