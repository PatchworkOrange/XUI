using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static partial class XSnmp
{
    public const int Version1 = 0;

    public const int Version2c = 1;

    public static byte[] BuildGet(string community, IEnumerable<string> oids, int requestId, int version = 1, bool next = false)
    {
        List<byte> list = new List<byte>();
        foreach (string oid in oids)
        {
            List<byte> list2 = new List<byte>();
            list2.AddRange(Ber.EncodeOid(oid));
            list2.AddRange(Ber.EncodeNull());
            list.AddRange(Ber.EncodeSequence(list2.ToArray()));
        }

        byte[] collection = Ber.EncodeSequence(list.ToArray());
        List<byte> list3 = new List<byte>();
        list3.AddRange(Ber.EncodeInteger(requestId));
        list3.AddRange(Ber.EncodeInteger(0L));
        list3.AddRange(Ber.EncodeInteger(0L));
        list3.AddRange(collection);
        byte[] collection2 = Ber.Tlv((byte)(next ? 161 : 160), list3.ToArray());
        List<byte> list4 = new List<byte>();
        list4.AddRange(Ber.EncodeInteger(version));
        list4.AddRange(Ber.EncodeOctetString(community));
        list4.AddRange(collection2);
        return Ber.EncodeSequence(list4.ToArray());
    }

    public static byte[] BuildGetBulk(
        string community,
        IEnumerable<string> oids,
        int requestId,
        int nonRepeaters = 0,
        int maxRepetitions = 10)
    {
        List<byte> list = new List<byte>();
        foreach (string oid in oids)
        {
            List<byte> list2 = new List<byte>();
            list2.AddRange(Ber.EncodeOid(oid));
            list2.AddRange(Ber.EncodeNull());
            list.AddRange(Ber.EncodeSequence(list2.ToArray()));
        }

        List<byte> list3 = new List<byte>();
        list3.AddRange(Ber.EncodeInteger(requestId));
        list3.AddRange(Ber.EncodeInteger(nonRepeaters));
        list3.AddRange(Ber.EncodeInteger(maxRepetitions));
        list3.AddRange(Ber.EncodeSequence(list.ToArray()));
        byte[] collection = Ber.Tlv(165, list3.ToArray());
        List<byte> list4 = new List<byte>();
        list4.AddRange(Ber.EncodeInteger(1L));
        list4.AddRange(Ber.EncodeOctetString(community));
        list4.AddRange(collection);
        return Ber.EncodeSequence(list4.ToArray());
    }

    public static SnmpMessage Parse(byte[] buf)
    {
        int off = 0;
        byte item = Ber.ReadHeader(buf, ref off).Tag;
        if (item != 48)
        {
            throw new FormatException("SNMP: expected SEQUENCE.");
        }

        (byte Tag, int ContentStart, int Length) tuple = Ber.ReadHeader(buf, ref off);
        int item2 = tuple.ContentStart;
        int item3 = tuple.Length;
        int version = (int)Ber.DecodeInteger(buf, item2, item3);
        off = item2 + item3;
        (byte Tag, int ContentStart, int Length) tuple2 = Ber.ReadHeader(buf, ref off);
        int item4 = tuple2.ContentStart;
        int item5 = tuple2.Length;
        string community = Encoding.ASCII.GetString(buf, item4, item5);
        off = item4 + item5;
        Ber.ReadHeader(buf, ref off);
        (byte Tag, int ContentStart, int Length) tuple3 = Ber.ReadHeader(buf, ref off);
        int item6 = tuple3.ContentStart;
        int item7 = tuple3.Length;
        int requestId = (int)Ber.DecodeInteger(buf, item6, item7);
        off = item6 + item7;
        (byte Tag, int ContentStart, int Length) tuple4 = Ber.ReadHeader(buf, ref off);
        int item8 = tuple4.ContentStart;
        int item9 = tuple4.Length;
        int errorStatus = (int)Ber.DecodeInteger(buf, item8, item9);
        off = item8 + item9;
        (byte Tag, int ContentStart, int Length) tuple5 = Ber.ReadHeader(buf, ref off);
        int item10 = tuple5.ContentStart;
        int item11 = tuple5.Length;
        int errorIndex = (int)Ber.DecodeInteger(buf, item10, item11);
        off = item10 + item11;
        (byte Tag, int ContentStart, int Length) tuple6 = Ber.ReadHeader(buf, ref off);
        int item12 = tuple6.ContentStart;
        int item13 = tuple6.Length;
        int num = item12 + item13;
        int off2 = item12;
        List<SnmpVarBind> list = new List<SnmpVarBind>();
        while (off2 < num)
        {
            (byte Tag, int ContentStart, int Length) tuple7 = Ber.ReadHeader(buf, ref off2);
            int item14 = tuple7.ContentStart;
            int item15 = tuple7.Length;
            int num2 = item14 + item15;
            int off3 = item14;
            (byte Tag, int ContentStart, int Length) tuple8 = Ber.ReadHeader(buf, ref off3);
            int item16 = tuple8.ContentStart;
            int item17 = tuple8.Length;
            string oid = Ber.DecodeOid(buf.AsSpan(item16, item17));
            off3 = item16 + item17;
            var (b, start, len) = Ber.ReadHeader(buf, ref off3);
            list.Add(new SnmpVarBind(oid, b, DecodeValue(b, buf, start, len)));
            off2 = num2;
        }

        return new SnmpMessage(version, community, requestId, errorStatus, errorIndex, list);
    }

    private static object? DecodeValue(byte tag, byte[] buf, int start, int len)
    {
        if (1 == 0)
        {
        }

        object result;
        switch (tag)
        {
            case 2:
            case 65:
            case 66:
            case 67:
            case 70:
                result = Ber.DecodeInteger(buf, start, len);
                break;
            case 4:
            case 68:
                result = Encoding.UTF8.GetString(buf, start, len);
                break;
            case 6:
                result = Ber.DecodeOid(buf.AsSpan(start, len));
                break;
            case 64:
                result = ((len == 4) ? new IPAddress(buf[start..(start + 4)]).ToString() : "");
                break;
            case 5:
                result = null;
                break;
            case 128:
                result = "noSuchObject";
                break;
            case 129:
                result = "noSuchInstance";
                break;
            case 130:
                result = "endOfMibView";
                break;
            default:
                result = Convert.ToHexString(buf, start, len);
                break;
        }

        if (1 == 0)
        {
        }

        return result;
    }

    public static async Task<SnmpMessage> GetAsync(
        string host,
        string community,
        string oid,
        int version = 1,
        int port = 161,
        int timeoutMs = 5000,
        CancellationToken ct = default(CancellationToken))
    {
        return await GetAsync(
            host,
            community,
            (new string[] { oid }),
            version,
            port,
            timeoutMs,
            ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<SnmpMessage> GetAsync(
        string host,
        string community,
        IEnumerable<string> oids,
        int version = 1,
        int port = 161,
        int timeoutMs = 5000,
        CancellationToken ct = default(CancellationToken))
    {
        int reqId = Random.Shared.Next(1, int.MaxValue);
        byte[] packet = BuildGet(community, oids, reqId, version);
        using UdpClient udp = new UdpClient();
        await udp
            .SendAsync(
                endPoint: new IPEndPoint(
                    (await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false))[0],
                    port),
                datagram: packet,
                cancellationToken: ct)
            .ConfigureAwait(continueOnCapturedContext: false);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        return Parse((await udp.ReceiveAsync(linked.Token).ConfigureAwait(continueOnCapturedContext: false)).Buffer);
    }
}
