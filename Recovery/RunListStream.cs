namespace XUI.Recovery;

/// <summary>
/// Read-only seekable stream over physical segments (disk offset/length pairs),
/// used to materialize file contents described by NTFS runlists or FAT cluster chains.
/// </summary>
public sealed class RunListStream(IVolumeReader volume, IReadOnlyList<(ulong Offset, ulong Length)> segments, ulong length) : Stream
{
    private readonly IVolumeReader _volume = volume ?? throw new ArgumentNullException(nameof(volume));
    private readonly IReadOnlyList<(ulong Offset, ulong Length)> _segments = segments ?? throw new ArgumentNullException(nameof(segments));
    private long _position;
    private int _segmentIndex;

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length => (long)length;

    public override long Position
    {
        get => _position;
        set => Seek(value, SeekOrigin.Begin);
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (count == 0)
        {
            return 0;
        }

        long remaining = Length - _position;
        if (remaining <= 0)
        {
            return 0;
        }

        int want = (int)Math.Min(count, remaining);

        // Locate the segment containing _position (segments are in file order).
        ulong pos = (ulong)_position;
        ulong segStart = 0;
        int idx = Math.Min(_segmentIndex, _segments.Count - 1);
        if (idx < 0)
        {
            return 0;
        }

        // Fast path: cached segment still contains pos.
        var seg = _segments[idx];
        ulong segOffsetInFile = SegmentFileOffset(idx);
        if (pos < segOffsetInFile || pos >= segOffsetInFile + seg.Length)
        {
            idx = 0;
            segOffsetInFile = 0;
            while (idx < _segments.Count)
            {
                seg = _segments[idx];
                if (pos < segOffsetInFile + seg.Length)
                {
                    break;
                }

                segOffsetInFile += seg.Length;
                idx++;
            }

            if (idx >= _segments.Count)
            {
                return 0;
            }
        }

        _segmentIndex = idx;
        segStart = segOffsetInFile;
        _ = segStart;
        ulong inSegment = pos - segOffsetInFile;
        long readable = (long)Math.Min((ulong)want, seg.Length - inSegment);
        int n = _volume.Read(seg.Offset + inSegment, buffer, offset, (int)readable);
        _position += n;
        return n;
    }

    private ulong SegmentFileOffset(int index)
    {
        ulong sum = 0;
        for (int i = 0; i < index; i++)
        {
            sum += _segments[i].Length;
        }

        return sum;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        long target = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => Length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin)),
        };
        if (target < 0)
        {
            throw new IOException("Cannot seek before the start of the stream.");
        }

        _position = target;
        return _position;
    }

    public override void Flush()
    {
    }

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
