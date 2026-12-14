namespace XUI.Net;

public static class SnmpTag
{
    public const byte GetRequest = 160;

    public const byte GetNextRequest = 161;

    public const byte GetResponse = 162;

    public const byte SetRequest = 163;

    public const byte Trap = 164;

    public const byte GetBulkRequest = 165;

    public const byte InformRequest = 166;

    public const byte TrapV2 = 167;

    public const byte IpAddress = 64;

    public const byte Counter32 = 65;

    public const byte Gauge32 = 66;

    public const byte TimeTicks = 67;

    public const byte Opaque = 68;

    public const byte Counter64 = 70;

    public const byte NoSuchObject = 128;

    public const byte NoSuchInstance = 129;

    public const byte EndOfMibView = 130;
}
