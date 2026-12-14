namespace XUI.Net;

public sealed record TftpPacket(TftpOpcode Opcode, int Block = 0, byte[]? Data = null, int ErrorCode = 0, string? Message = null);
