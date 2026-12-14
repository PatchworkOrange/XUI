namespace XUI.Controls;

public partial class XVideoPlayer
{
    private sealed class AudioChunk
    {
        public required byte[] Data;
        public int Offset;
    }
}
