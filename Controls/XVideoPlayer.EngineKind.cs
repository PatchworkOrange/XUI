namespace XUI.Controls;

public partial class XVideoPlayer
{
    // Two engines: video → DirectShow graph; audio → Media Foundation
    // SourceReader → WASAPI render loop (the Win11 DS graph runs but renders
    // no audible output for music files — verified live, hence MF for audio).
    private enum EngineKind
    {
        None,
        DirectShow,
        MediaFoundation
    }
}
