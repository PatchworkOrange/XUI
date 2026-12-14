using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace XUI.Net;

public static class XFileShare
{
    private const int BufferSize = 65536;

    public static async Task SendFileAsync(
        string host,
        int port,
        string filePath,
        IProgress<XTransferProgress>? progress = null,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath, "filePath");
        FileInfo fi = new FileInfo(filePath);
        if (!fi.Exists)
        {
            throw new FileNotFoundException("File to send not found.", filePath);
        }

        string sha = await Sha256HexAsync(filePath, ct).ConfigureAwait(continueOnCapturedContext: false);
        using TcpClient client = new TcpClient();
        await client.ConnectAsync(host, port, ct).ConfigureAwait(continueOnCapturedContext: false);
        using NetworkStream ns = client.GetStream();
        string header = $"{Uri.EscapeDataString(fi.Name)}|{fi.Length}|{sha}\n";
        await ns.WriteAsync(Encoding.UTF8.GetBytes(header), ct).ConfigureAwait(continueOnCapturedContext: false);
        using FileStream fs = File.OpenRead(filePath);
        byte[] buf = new byte[65536];
        long sent = 0L;
        while (true)
        {
            int num;
            int r = (num = await fs.ReadAsync(buf, ct).ConfigureAwait(continueOnCapturedContext: false));
            if (num <= 0)
            {
                break;
            }

            await ns.WriteAsync(buf.AsMemory(0, r), ct).ConfigureAwait(continueOnCapturedContext: false);
            sent += r;
            progress?.Report(new XTransferProgress(fi.Name, sent, fi.Length));
        }

        await ns.FlushAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> ReceiveFileAsync(
        int port,
        string destDir,
        IProgress<XTransferProgress>? progress = null,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destDir, "destDir");
        TcpListener listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        try
        {
            using TcpClient client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
            using NetworkStream ns = client.GetStream();
            string[] parts = (await ReadHeaderLineAsync(ns, ct).ConfigureAwait(continueOnCapturedContext: false)).Split('|');
            if (parts.Length != 3)
            {
                throw new IOException("Malformed transfer header.");
            }

            string name = Uri.UnescapeDataString(parts[0]);
            long size = long.Parse(parts[1]);
            string wantSha = parts[2];
            Directory.CreateDirectory(destDir);
            string dest = Path.Combine(destDir, SafeName(name));
            await using (FileStream fs = File.Create(dest))
            {
                byte[] buf = new byte[65536];
                long got = 0L;
                while (got < size)
                {
                    int want = (int)Math.Min(buf.Length, size - got);
                    int r = await ns.ReadAsync(buf.AsMemory(0, want), ct).ConfigureAwait(continueOnCapturedContext: false);
                    if (r <= 0)
                    {
                        break;
                    }

                    await fs.WriteAsync(buf.AsMemory(0, r), ct).ConfigureAwait(continueOnCapturedContext: false);
                    got += r;
                    progress?.Report(new XTransferProgress(name, got, size));
                }

                if (got != size)
                {
                    throw new IOException($"Transfer truncated ({got} of {size} bytes).");
                }
            }

            if (!string.Equals(
                await Sha256HexAsync(dest, ct).ConfigureAwait(continueOnCapturedContext: false),
                wantSha,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Checksum mismatch — the received file is corrupted.");
            }

            return dest;
        }
        finally
        {
            listener.Stop();
        }
    }

    public static async Task<string> Sha256HexAsync(string path, CancellationToken ct = default(CancellationToken))
    {
        string result;
        await using (FileStream fs = File.OpenRead(path))
        {
            using SHA256 sha = SHA256.Create();
            result = Convert
                .ToHexString(await sha.ComputeHashAsync(fs, ct).ConfigureAwait(continueOnCapturedContext: false))
                .ToLowerInvariant();
        }

        return result;
    }

    private static async Task<string> ReadHeaderLineAsync(NetworkStream ns, CancellationToken ct)
    {
        StringBuilder sb = new StringBuilder(128);
        byte[] one = new byte[1];
        while (sb.Length < 8192
            && await ns.ReadAsync(one.AsMemory(0, 1), ct).ConfigureAwait(continueOnCapturedContext: false) > 0
            && one[0] != 10)
        {
            sb.Append((char)one[0]);
        }

        return sb.ToString().TrimEnd('\r');
    }

    private static string SafeName(string name)
    {
        char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
        foreach (char oldChar in invalidFileNameChars)
        {
            name = name.Replace(oldChar, '_');
        }

        name = name.Trim();
        return (name.Length == 0) ? "received.bin" : name;
    }
}
