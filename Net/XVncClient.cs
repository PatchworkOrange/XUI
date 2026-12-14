using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace XUI.Net;

public sealed class XVncClient : IDisposable
{
    private readonly TcpClient _client = new TcpClient();

    private NetworkStream? _stream;

    public RfbServerInit? Server
 { get; private set; }

    public uint[]? Framebuffer
 { get; private set; }

    public int Width => Server?.Width ?? 0;

    public int Height => Server?.Height ?? 0;

    public event EventHandler<RfbRectUpdate>? RegionUpdated;

    public async Task<RfbServerInit> ConnectAsync(
        string host,
        int port = 5900,
        string? password = null,
        bool shared = true,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await _client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        _stream = _client.GetStream();
        byte[] verBytes = await ReadExact(12, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        (int, int) tuple = ParseVersion(Encoding.ASCII.GetString(verBytes));
        int major = tuple.Item1;
        int minor = tuple.Item2;
        bool v37 = major > 3 || (major == 3 && minor >= 7);
        await _stream.WriteAsync(Encoding.ASCII.GetBytes("RFB 003.008\n"), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        int securityType = await NegotiateSecurityAsync(v37, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        if (securityType == 2)
        {
            byte[] response = EncryptChallenge(
                challenge: await ReadExact(16, linked.Token).ConfigureAwait(continueOnCapturedContext: false),
                password: password ?? "");
            await _stream.WriteAsync(response, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        }

        if ((major == 3 && minor >= 8) || securityType != 1)
        {
            byte[] sr = await ReadExact(4, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
            int result = (sr[0] << 24) | (sr[1] << 16) | (sr[2] << 8) | sr[3];
            if (result != 0)
            {
                throw new IOException("VNC authentication failed.");
            }
        }

        await _stream.WriteAsync(new byte[1] { (byte)(shared ? 1u : 0u) }, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        byte[] initHead = await ReadExact(24, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        int nameLen = (initHead[20] << 24) | (initHead[21] << 16) | (initHead[22] << 8) | initHead[23];
        byte[] nameBytes = await ReadExact(nameLen, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        Server = ParseServerInit(initHead, Encoding.UTF8.GetString(nameBytes));
        Framebuffer = new uint[Server.Width * Server.Height];
        await SetPixelFormatAsync(RfbPixelFormat.Bgra32, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        await SetEncodingsAsync(new int[3] { 1, 2, 0 }, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        return Server;
    }

    private async Task<int> NegotiateSecurityAsync(bool v37, CancellationToken ct)
    {
        if (v37)
        {
            int count = (await ReadExact(1, ct).ConfigureAwait(continueOnCapturedContext: false))[0];
            if (count == 0)
            {
                throw new IOException("VNC server rejected connection (no security types).");
            }

            byte[] types = await ReadExact(count, ct).ConfigureAwait(continueOnCapturedContext: false);
            int chosen = ((Array.IndexOf(types, (byte)1) >= 0) ? 1 : ((Array.IndexOf(types, (byte)2) >= 0) ? 2 : types[0]));
            await _stream.WriteAsync(new byte[1] { (byte)chosen }, ct).ConfigureAwait(continueOnCapturedContext: false);
            return chosen;
        }

        byte[] b = await ReadExact(4, ct).ConfigureAwait(continueOnCapturedContext: false);
        return (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3];
    }

    public async Task SetPixelFormatAsync(RfbPixelFormat fmt, CancellationToken ct = default(CancellationToken))
    {
        byte[] msg = new byte[20]
        {
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0
        };
        fmt.ToBytes().CopyTo(msg, 4);
        await _stream.WriteAsync(msg, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task SetEncodingsAsync(int[] encodings, CancellationToken ct = default(CancellationToken))
    {
        byte[] msg = new byte[4 + encodings.Length * 4];
        msg[0] = 2;
        msg[2] = (byte)(encodings.Length >> 8);
        msg[3] = (byte)(encodings.Length & 0xFF);
        for (int i = 0; i < encodings.Length; i++)
        {
            int e = encodings[i];
            int o = 4 + i * 4;
            msg[o] = (byte)(e >> 24);
            msg[o + 1] = (byte)(e >> 16);
            msg[o + 2] = (byte)(e >> 8);
            msg[o + 3] = (byte)e;
        }

        await _stream.WriteAsync(msg, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task RequestUpdateAsync(bool incremental = true, CancellationToken ct = default(CancellationToken))
    {
        int w = Width;
        int h = Height;
        byte[] msg = new byte[10]
        {
            3,
            (byte)(incremental ? 1u : 0u),
            0,
            0,
            0,
            0,
            (byte)(w >> 8),
            (byte)(w & 0xFF),
            (byte)(h >> 8),
            (byte)(h & 0xFF)
        };
        await _stream.WriteAsync(msg, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<List<RfbRectUpdate>> ReadUpdateAsync(CancellationToken ct = default(CancellationToken))
    {
        byte[] head = await ReadExact(4, ct).ConfigureAwait(continueOnCapturedContext: false);
        if (head[0] != 0)
        {
            throw new IOException($"Unexpected server message type {head[0]}.");
        }

        int rects = (head[2] << 8) | head[3];
        List<RfbRectUpdate> changed = new List<RfbRectUpdate>(rects);
        for (int i = 0; i < rects; i++)
        {
            byte[] rh = await ReadExact(12, ct).ConfigureAwait(continueOnCapturedContext: false);
            int x = (rh[0] << 8) | rh[1];
            int y = (rh[2] << 8) | rh[3];
            int w = (rh[4] << 8) | rh[5];
            int h = (rh[6] << 8) | rh[7];
            int enc = (rh[8] << 24) | (rh[9] << 16) | (rh[10] << 8) | rh[11];
            await ApplyRectAsync(x, y, w, h, enc, ct).ConfigureAwait(continueOnCapturedContext: false);
            RfbRectUpdate r = new RfbRectUpdate(x, y, w, h);
            changed.Add(r);
            RegionUpdated?.Invoke(this, r);
        }

        return changed;
    }

    private async Task ApplyRectAsync(int x, int y, int w, int h, int enc, CancellationToken ct)
    {
        switch (enc)
        {
            case 0:
                DecodeRaw(
                    data: await ReadExact(w * h * 4, ct).ConfigureAwait(continueOnCapturedContext: false),
                    fb: Framebuffer,
                    fbWidth: Width,
                    x: x,
                    y: y,
                    w: w,
                    h: h);
                break;
            case 1:
                {
                    byte[] cr = await ReadExact(4, ct).ConfigureAwait(continueOnCapturedContext: false);
                    CopyRect(
                        srcX: (cr[0] << 8) | cr[1],
                        srcY: (cr[2] << 8) | cr[3],
                        fb: Framebuffer,
                        fbWidth: Width,
                        dstX: x,
                        dstY: y,
                        w: w,
                        h: h);
                    break;
                }

            case 2:
                {
                    byte[] hd = await ReadExact(8, ct).ConfigureAwait(continueOnCapturedContext: false);
                    int sub = (hd[0] << 24) | (hd[1] << 16) | (hd[2] << 8) | hd[3];
                    FillRect(color: ReadBgra(hd.AsSpan(4)), fb: Framebuffer, fbWidth: Width, x: x, y: y, w: w, h: h);
                    for (int s = 0; s < sub; s++)
                    {
                        byte[] sr = await ReadExact(12, ct).ConfigureAwait(continueOnCapturedContext: false);
                        uint color = ReadBgra(sr.AsSpan(0));
                        int sxx = (sr[4] << 8) | sr[5];
                        int syy = (sr[6] << 8) | sr[7];
                        FillRect(
                            w: (sr[8] << 8) | sr[9],
                            h: (sr[10] << 8) | sr[11],
                            fb: Framebuffer,
                            fbWidth: Width,
                            x: x + sxx,
                            y: y + syy,
                            color: color);
                    }

                    break;
                }

            default:
                throw new NotSupportedException($"RFB encoding {enc} not supported.");
        }
    }

    public static (int Major, int Minor) ParseVersion(string banner)
    {
        string text = banner.Trim();
        if (text.Length < 11 || !text.StartsWith("RFB ", StringComparison.Ordinal))
        {
            throw new FormatException("Bad RFB banner.");
        }

        int item = int.Parse(text.Substring(4, 3));
        int item2 = int.Parse(text.Substring(8, 3));
        return (Major: item, Minor: item2);
    }

    public static byte[] EncryptChallenge(string password, byte[] challenge)
    {
        byte[] array = new byte[8];
        byte[] bytes = Encoding.ASCII.GetBytes(password);
        for (int i = 0; i < 8 && i < bytes.Length; i++)
        {
            array[i] = ReverseBits(bytes[i]);
        }

        using DES dES = DES.Create();
        dES.Mode = CipherMode.ECB;
        dES.Padding = PaddingMode.None;
        dES.Key = array;
        using ICryptoTransform cryptoTransform = dES.CreateEncryptor();
        byte[] array2 = new byte[16];
        cryptoTransform.TransformBlock(challenge, 0, 16, array2, 0);
        return array2;
    }

    private static byte ReverseBits(byte b)
    {
        int num = 0;
        for (int i = 0; i < 8; i++)
        {
            num = (num << 1) | (b & 1);
            b >>= 1;
        }

        return (byte)num;
    }

    public static RfbServerInit ParseServerInit(byte[] head, string name)
    {
        int width = (head[0] << 8) | head[1];
        int height = (head[2] << 8) | head[3];
        RfbPixelFormat format = RfbPixelFormat.Parse(head.AsSpan(4, 16));
        return new RfbServerInit(width, height, format, name);
    }

    public static void DecodeRaw(uint[] fb, int fbWidth, int x, int y, int w, int h, byte[] data)
    {
        int num = 0;
        for (int i = 0; i < h; i++)
        {
            int num2 = (y + i) * fbWidth + x;
            int num3 = 0;
            while (num3 < w)
            {
                fb[num2] = ReadBgra(data.AsSpan(num));
                num3++;
                num += 4;
                num2++;
            }
        }
    }

    private static uint ReadBgra(ReadOnlySpan<byte> p)
    {
        byte b = p[0];
        byte b2 = p[1];
        byte b3 = p[2];
        return (uint)(-16777216 | (b3 << 16) | (b2 << 8) | b);
    }

    private static void CopyRect(uint[] fb, int fbWidth, int srcX, int srcY, int dstX, int dstY, int w, int h)
    {
        if (srcY < dstY)
        {
            for (int num = h - 1; num >= 0; num--)
            {
                Array.Copy(fb, (srcY + num) * fbWidth + srcX, fb, (dstY + num) * fbWidth + dstX, w);
            }
        }
        else
        {
            for (int i = 0; i < h; i++)
            {
                Array.Copy(fb, (srcY + i) * fbWidth + srcX, fb, (dstY + i) * fbWidth + dstX, w);
            }
        }
    }

    private static void FillRect(uint[] fb, int fbWidth, int x, int y, int w, int h, uint color)
    {
        for (int i = 0; i < h; i++)
        {
            int num = (y + i) * fbWidth + x;
            for (int j = 0; j < w; j++)
            {
                fb[num + j] = color;
            }
        }
    }

    private async Task<byte[]> ReadExact(int count, CancellationToken ct)
    {
        byte[] buf = new byte[count];
        int n;
        for (int off = 0; off < count; off += n)
        {
            n = await _stream.ReadAsync(buf.AsMemory(off, count - off), ct).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                throw new IOException("VNC stream closed.");
            }
        }

        return buf;
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _client.Dispose();
    }
}
