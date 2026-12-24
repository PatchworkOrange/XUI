using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMFMediaBuffer (mfobjects.h).
/// </summary>
[ComImport]
[Guid("045FA593-8799-42B8-BC8D-8968C6453507")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMFMediaBuffer
{
    void Lock(out nint data, out uint maxLength, out uint currentLength);
    void Unlock();
    void GetCurrentLength(out uint length);
    void SetCurrentLength(uint length);
    void GetMaxLength(out uint maxLength);
}
