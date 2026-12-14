using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XSyslog
{
    public static int Priority(SyslogFacility f, SyslogSeverity s)
    {
        return (int)((int)f * 8 + s);
    }

    public static string BuildRfc3164(SyslogFacility f, SyslogSeverity s, string host, string tag, string message, DateTime? when = null)
    {
        DateTime dateTime = when ?? DateTime.Now;
        string value = dateTime.ToString(
            "MMM ",
            CultureInfo.InvariantCulture) + dateTime.Day.ToString().PadLeft(2) + dateTime.ToString(" HH:mm:ss");
        return $"<{Priority(f, s)}>{value} {host} {tag}: {message}";
    }

    public static async Task SendAsync(
        string server,
        SyslogFacility f,
        SyslogSeverity s,
        string tag,
        string message,
        string? host = null,
        int port = 514,
        CancellationToken ct = default(CancellationToken))
    {
        string line = BuildRfc3164(f, s, host ?? Dns.GetHostName(), tag, message);
        using UdpClient udp = new UdpClient();
        await udp
            .SendAsync(
                endPoint: new IPEndPoint(
                    (await Dns.GetHostAddressesAsync(server, ct).ConfigureAwait(continueOnCapturedContext: false))[0],
                    port),
                datagram: Encoding.UTF8.GetBytes(line),
                cancellationToken: ct)
            .ConfigureAwait(continueOnCapturedContext: false);
    }
}
