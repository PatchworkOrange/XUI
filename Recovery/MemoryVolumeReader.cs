namespace XUI.Recovery;

/// <summary>
/// In-memory <see cref="IVolumeReader"/> over a byte array (tests and image buffers).
/// </summary>
public sealed class MemoryVolumeReader(byte[] data) : IVolumeReader
{
    private readonly byte[] _data = data ?? throw new ArgumentNullException(nameof(data));

    public ulong Length => (ulong)_data.Length;

    public int Read(ulong offset, byte[] buffer, int index, int count)
    {
        if (offset >= (ulong)_data.Length)
        {
            return 0;
        }

        int available = (int)Math.Min((ulong)count, (ulong)_data.Length - offset);
        Array.Copy(_data, (long)offset, buffer, index, available);
        return available;
    }

    public void Dispose()
    {
    }
}
