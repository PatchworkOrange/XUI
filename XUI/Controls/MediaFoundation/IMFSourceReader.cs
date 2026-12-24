using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMFSourceReader (mfreadwrite.h). Synchronous pull decoding:
/// SetCurrentMediaType to PCM, then ReadSample. First audio stream
/// selector is MF_SOURCE_READER_FIRST_AUDIO_STREAM (0xFFFFFFFD).
/// </summary>
[ComImport]
[Guid("70AE66F2-C809-4E4F-8915-BDCB406B7993")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMFSourceReader
{
    void GetStreamSelection(uint streamIndex, out int selected);
    void SetStreamSelection(uint streamIndex, int selected);
    void GetNativeMediaType(uint streamIndex, uint mediaTypeIndex, out IMFMediaType mediaType);
    void GetCurrentMediaType(uint streamIndex, out IMFMediaType mediaType);
    void SetCurrentMediaType(uint streamIndex, nint reserved, IMFMediaType mediaType);
    void SetCurrentPosition(ref Guid timeFormat, ref PropVariant position);

    void ReadSample(uint streamIndex, uint controlFlags, out uint actualStreamIndex,
        out uint flags, out long timestamp, out IMFSample? sample);

    void Flush(uint streamIndex);
    void GetServiceForStream(uint streamIndex, ref Guid serviceId, ref Guid iid, out object? service);
    void GetPresentationAttribute(uint streamIndex, ref Guid attribute, out object? value);
}
