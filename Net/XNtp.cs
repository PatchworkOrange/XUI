using System.Buffers.Binary;
using System.Net.Sockets;

namespace XUI.Net;

public static class XNtp
{
    private static readonly DateTimeOffset NtpEpoch = new DateTimeOffset(1900, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static async Task<DateTimeOffset> GetTimeAsync(
        string server = "pool.ntp.org",
        int timeoutMs = 3000,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(server, "server");
        byte[] request = new byte[48];
        request[0] = 27;
        using UdpClient udp = new UdpClient();
        udp.Connect(server, 123);
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(timeoutMs);
        await udp.SendAsync(request, request.Length).WaitAsync(timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
        return ParseTransmitTimestamp((await udp.ReceiveAsync(timeout.Token).ConfigureAwait(continueOnCapturedContext: false)).Buffer);
    }

    public static DateTimeOffset ParseTransmitTimestamp(byte[] packet)
    {
        ArgumentNullException.ThrowIfNull(packet, "packet");
        if (packet.Length < 48)
        {
            throw new FormatException("NTP reply must be at least 48 bytes.");
        }

        uint num = BinaryPrimitives.ReadUInt32BigEndian(packet.AsSpan(40, 4));
        uint num2 = BinaryPrimitives.ReadUInt32BigEndian(packet.AsSpan(44, 4));
        double milliseconds = (double)num * 1000.0 + (double)num2 * 1000.0 / 4294967296.0;
        return NtpEpoch.AddMilliseconds(milliseconds);
    }

    public static byte[] BuildRequest()
    {
        byte[] array = new byte[48];
        array[0] = 27;
        return array;
    }
}
