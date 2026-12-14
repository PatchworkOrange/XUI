namespace XUI.Net;

public static class Telnet
{
    public const byte SE = 240;

    public const byte SB = 250;

    public const byte WILL = 251;

    public const byte WONT = 252;

    public const byte DO = 253;

    public const byte DONT = 254;

    public const byte IAC = byte.MaxValue;

    public const byte OPT_BINARY = 0;

    public const byte OPT_ECHO = 1;

    public const byte OPT_SGA = 3;

    public const byte OPT_STATUS = 5;

    public const byte OPT_TTYPE = 24;

    public const byte OPT_NAWS = 31;

    public const byte OPT_TSPEED = 32;

    public const byte OPT_LINEMODE = 34;

    public const byte OPT_ENVIRON = 39;
}
