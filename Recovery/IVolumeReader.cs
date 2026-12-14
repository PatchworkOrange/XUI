namespace XUI.Recovery;

/// <summary>
/// Random-access reader over a disk volume (or image buffer). Implementations:
/// <see cref="FileVolumeReader"/> for real volumes/images, <see cref="MemoryVolumeReader"/> for tests.
/// </summary>
public interface IVolumeReader : IDisposable
{
    /// <summary>
    /// Total readable length in bytes (may be <see cref="ulong.MaxValue"/> if unknown).
    /// </summary>
    ulong Length
 { get; }

    /// <summary>
    /// Reads up to <paramref name="count"/> bytes at <paramref name="offset"/>; returns bytes read.
    /// </summary>
    int Read(ulong offset, byte[] buffer, int index, int count);

    /// <summary>
    /// Reads exactly <paramref name="count"/> bytes, zero-padded past end of volume.
    /// </summary>
    byte[] ReadExactly(ulong offset, int count)
    {
        var buffer = new byte[count];
        int read = 0;
        while (read < count)
        {
            int n = Read(offset + (ulong)read, buffer, read, count - read);
            if (n <= 0)
            {
                break;
            }

            read += n;
        }

        return buffer;
    }
}
