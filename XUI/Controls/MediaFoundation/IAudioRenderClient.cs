using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IAudioRenderClient (audioclient.h).
/// </summary>
[ComImport]
[Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAudioRenderClient
{
    void GetBuffer(uint frames, out nint data);
    void ReleaseBuffer(uint framesWritten, uint bufferFlags);
}
