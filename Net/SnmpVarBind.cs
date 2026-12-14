namespace XUI.Net;

public sealed record SnmpVarBind(string Oid, byte Type, object? Value)
{
    public override string ToString()
    {
        return $"{Oid} = {Value}";
    }
}
