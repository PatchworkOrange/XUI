using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace XUI.Net;

public static class XSsh
{
    public const string DefaultBanner = "SSH-2.0-XSSH_1.0";

    public static readonly string[] DefaultKex = new string[4] {
        "curve25519-sha256",
        "curve25519-sha256@libssh.org",
        "ecdh-sha2-nistp256",
        "diffie-hellman-group14-sha256" };

    public static readonly string[] DefaultHostKeys = new string[3] { "ssh-ed25519", "rsa-sha2-256", "ecdsa-sha2-nistp256" };

    public static readonly string[] DefaultCiphers = new string[5] {
        "chacha20-poly1305@openssh.com",
        "aes256-gcm@openssh.com",
        "aes128-gcm@openssh.com",
        "aes256-ctr",
        "aes128-ctr" };

    public static readonly string[] DefaultMacs = new string[2] { "hmac-sha2-256", "hmac-sha2-512" };

    public static readonly string[] NoneList = new string[1] { "none" };

    public static SshBanner ParseBanner(string line)
    {
        string text = line.TrimEnd(new char[2] { '\r', '\n' });
        if (!text.StartsWith("SSH-", StringComparison.Ordinal))
        {
            throw new FormatException("Not an SSH banner.");
        }

        int num = text.IndexOf('-', 4);
        if (num < 0)
        {
            throw new FormatException("Malformed SSH banner.");
        }

        string protocolVersion = text.Substring(4, num - 4);
        string text2 = text.Substring(num + 1);
        int num2 = text2.IndexOf(' ');
        string softwareVersion = ((num2 < 0) ? text2 : text2.Substring(0, num2));
        string comments = ((num2 < 0) ? null : text2.Substring(num2 + 1));
        return new SshBanner(protocolVersion, softwareVersion, comments);
    }

    public static byte[] BuildPacket(ReadOnlySpan<byte> payload, int blockSize = 8)
    {
        int num = Math.Max(8, blockSize);
        int num2 = 1 + payload.Length;
        int num3 = num - (4 + num2) % num;
        if (num3 < 4)
        {
            num3 += num;
        }

        int num4 = num2 + num3;
        byte[] array = new byte[4 + num4];
        array[0] = (byte)(num4 >> 24);
        array[1] = (byte)(num4 >> 16);
        array[2] = (byte)(num4 >> 8);
        array[3] = (byte)num4;
        array[4] = (byte)num3;
        payload.CopyTo(array.AsSpan(5));
        RandomNumberGenerator.Fill(array.AsSpan(5 + payload.Length, num3));
        return array;
    }

    public static byte[] ParsePacketPayload(byte[] packet)
    {
        int num = (packet[0] << 24) | (packet[1] << 16) | (packet[2] << 8) | packet[3];
        int num2 = packet[4];
        int num3 = num - num2 - 1;
        return packet[5..(5 + num3)];
    }

    private static void WriteString(List<byte> b, string s)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(s);
        b.AddRange(new byte[4]
        {
            (byte)(bytes.Length >> 24),
            (byte)(bytes.Length >> 16),
            (byte)(bytes.Length >> 8),
            (byte)bytes.Length
        });
        b.AddRange(bytes);
    }

    private static void WriteNameList(List<byte> b, string[] names)
    {
        WriteString(b, string.Join(',', names));
    }

    private static string ReadString(byte[] b, ref int off)
    {
        int num = (b[off] << 24) | (b[off + 1] << 16) | (b[off + 2] << 8) | b[off + 3];
        off += 4;
        string result = Encoding.ASCII.GetString(b, off, num);
        off += num;
        return result;
    }

    private static string[] ReadNameList(byte[] b, ref int off)
    {
        string text = ReadString(b, ref off);
        return (text.Length == 0) ? Array.Empty<string>() : text.Split(',');
    }

    public static byte[] BuildKexInit(SshKexInit k)
    {
        List<byte> list = new List<byte> { 20 };
        list.AddRange((k.Cookie.Length == 16) ? k.Cookie : RandomNumberGenerator.GetBytes(16));
        WriteNameList(list, k.KexAlgorithms);
        WriteNameList(list, k.HostKeyAlgorithms);
        WriteNameList(list, k.EncryptionClientToServer);
        WriteNameList(list, k.EncryptionServerToClient);
        WriteNameList(list, k.MacClientToServer);
        WriteNameList(list, k.MacServerToClient);
        WriteNameList(list, k.CompressionClientToServer);
        WriteNameList(list, k.CompressionServerToClient);
        WriteNameList(list, k.LanguagesClientToServer);
        WriteNameList(list, k.LanguagesServerToClient);
        list.Add((byte)(k.FirstKexPacketFollows ? 1u : 0u));
        list.AddRange(new byte[4]);
        return list.ToArray();
    }

    public static SshKexInit DefaultClientKexInit()
    {
        return new SshKexInit(
            RandomNumberGenerator.GetBytes(16),
            DefaultKex,
            DefaultHostKeys,
            DefaultCiphers,
            DefaultCiphers,
            DefaultMacs,
            DefaultMacs,
            NoneList,
            NoneList,
            Array.Empty<string>(),
            Array.Empty<string>(),
            FirstKexPacketFollows: false);
    }

    public static SshKexInit ParseKexInit(byte[] payload)
    {
        if (payload.Length < 17 || payload[0] != 20)
        {
            throw new FormatException("Not a KEXINIT payload.");
        }

        int num = 1;
        byte[] subArray = payload[num..(num + 16)];
        num += 16;
        string[] kexAlgorithms = ReadNameList(payload, ref num);
        string[] hostKeyAlgorithms = ReadNameList(payload, ref num);
        string[] encryptionClientToServer = ReadNameList(payload, ref num);
        string[] encryptionServerToClient = ReadNameList(payload, ref num);
        string[] macClientToServer = ReadNameList(payload, ref num);
        string[] macServerToClient = ReadNameList(payload, ref num);
        string[] compressionClientToServer = ReadNameList(payload, ref num);
        string[] compressionServerToClient = ReadNameList(payload, ref num);
        string[] languagesClientToServer = ReadNameList(payload, ref num);
        string[] languagesServerToClient = ReadNameList(payload, ref num);
        bool firstKexPacketFollows = payload[num] != 0;
        return new SshKexInit(
            subArray,
            kexAlgorithms,
            hostKeyAlgorithms,
            encryptionClientToServer,
            encryptionServerToClient,
            macClientToServer,
            macServerToClient,
            compressionClientToServer,
            compressionServerToClient,
            languagesClientToServer,
            languagesServerToClient,
            firstKexPacketFollows);
    }

    public static string? Negotiate(string[] clientPreference, string[] serverSupported)
    {
        foreach (string text in clientPreference)
        {
            if (Array.IndexOf(serverSupported, text) >= 0)
            {
                return text;
            }
        }

        return null;
    }

    public static (string? Kex, string? HostKey, string? CipherC2S, string? CipherS2C, string? MacC2S, string? MacS2C) NegotiateAll(
        SshKexInit client,
        SshKexInit server)
    {
        return (Kex: Negotiate(client.KexAlgorithms, server.KexAlgorithms), HostKey: Negotiate(
            client.HostKeyAlgorithms,
            server.HostKeyAlgorithms), CipherC2S: Negotiate(
            client.EncryptionClientToServer,
            server.EncryptionClientToServer), CipherS2C: Negotiate(
                client.EncryptionServerToClient,
                server.EncryptionServerToClient), MacC2S: Negotiate(
                    client.MacClientToServer,
                    server.MacClientToServer), MacS2C: Negotiate(client.MacServerToClient, server.MacServerToClient));
    }

    public static (uint ReasonCode, string Description) ParseDisconnect(byte[] payload)
    {
        int num = 1;
        uint item = (uint)((payload[num] << 24) | (payload[num + 1] << 16) | (payload[num + 2] << 8) | payload[num + 3]);
        num += 4;
        string item2 = ReadString(payload, ref num);
        return (ReasonCode: item, Description: item2);
    }

    public static async Task<SshHandshakeResult> HandshakeAsync(
        string host,
        int port = 22,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        using TcpClient client = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        NetworkStream s = client.GetStream();
        await s.WriteAsync(Encoding.ASCII.GetBytes("SSH-2.0-XSSH_1.0\r\n"), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        SshBanner serverBanner = ParseBanner(await ReadLineAsync(s, linked.Token).ConfigureAwait(continueOnCapturedContext: false));
        SshKexInit clientKex = DefaultClientKexInit();
        await s.WriteAsync(BuildPacket(BuildKexInit(clientKex)), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        SshKexInit serverKex = ParseKexInit(await ReadPacketAsync(s, linked.Token).ConfigureAwait(continueOnCapturedContext: false));
        (string? Kex, string? HostKey, string? CipherC2S, string? CipherS2C, string? MacC2S, string? MacS2C) neg = NegotiateAll(
            clientKex,
            serverKex);
        return new SshHandshakeResult(serverBanner, serverKex, neg.Kex, neg.HostKey, neg.CipherC2S, neg.CipherS2C, neg.MacC2S, neg.MacS2C);
    }

    private static async Task<string> ReadLineAsync(NetworkStream s, CancellationToken ct)
    {
        StringBuilder sb = new StringBuilder();
        byte[] one = new byte[1];
        while (await s.ReadAsync(one, ct).ConfigureAwait(continueOnCapturedContext: false) != 0 && one[0] != 10)
        {
            if (one[0] != 13)
            {
                sb.Append((char)one[0]);
            }

            if (sb.Length > 4096)
            {
                break;
            }
        }

        return sb.ToString();
    }

    private static async Task<byte[]> ReadPacketAsync(NetworkStream s, CancellationToken ct)
    {
        byte[] lenBuf = new byte[4];
        await ReadExact(s, lenBuf, ct).ConfigureAwait(continueOnCapturedContext: false);
        int packetLength = (lenBuf[0] << 24) | (lenBuf[1] << 16) | (lenBuf[2] << 8) | lenBuf[3];
        byte[] rest = new byte[packetLength];
        await ReadExact(s, rest, ct).ConfigureAwait(continueOnCapturedContext: false);
        byte[] full = new byte[4 + packetLength];
        lenBuf.CopyTo(full, 0);
        rest.CopyTo(full, 4);
        return ParsePacketPayload(full);
    }

    private static async Task ReadExact(NetworkStream s, byte[] buf, CancellationToken ct)
    {
        int n;
        for (int off = 0; off < buf.Length; off += n)
        {
            n = await s.ReadAsync(buf.AsMemory(off), ct).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                throw new IOException("SSH stream closed.");
            }
        }
    }
}
