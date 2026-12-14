using System.Net.Sockets;
using System.Text;

namespace XUI.HttpProxy;

public sealed partial class HttpProxyServer
{
    /// <summary>
    /// Minimal buffered line reader over a network stream (leftover bytes preserved).
    /// </summary>
    private sealed class BufferedReader(NetworkStream stream)
    {
        private readonly NetworkStream _stream = stream;
        private readonly List<byte> _leftover = [];

        public async ValueTask<int> ReadAsync(Memory<byte> destination, CancellationToken ct)
        {
            if (_leftover.Count > 0)
            {
                int n = Math.Min(destination.Length, _leftover.Count);
                for (int i = 0; i < n; i++)
                {
                    destination.Span[i] = _leftover[i];
                }

                _leftover.RemoveRange(0, n);
                return n;
            }

            return await _stream.ReadAsync(destination, ct).ConfigureAwait(false);
        }

        public async Task<string?> ReadLineAsync(CancellationToken ct)
        {
            var line = new List<byte>();
            var one = new byte[1];
            while (true)
            {
                int n;
                if (_leftover.Count > 0)
                {
                    n = 1;
                    one[0] = _leftover[0];
                    _leftover.RemoveAt(0);
                }
                else
                {
                    n = await _stream.ReadAsync(one.AsMemory(), ct).ConfigureAwait(false);
                }

                if (n <= 0)
                {
                    return line.Count == 0 ? null : Encoding.ASCII.GetString(line.ToArray()).TrimEnd('\r');
                }

                if (one[0] == (byte)'\n')
                {
                    break;
                }

                line.Add(one[0]);
                if (line.Count > MaxHeaderBytes)
                {
                    throw new InvalidDataException("Header line too long.");
                }
            }

            return Encoding.ASCII.GetString(line.ToArray()).TrimEnd('\r');
        }
    }
}
