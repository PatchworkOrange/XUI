using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMFMediaType (mfobjects.h): IMFAttributes plus the five type-specific methods.
/// </summary>
[ComImport]
[Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMFMediaType : IMFAttributes
{
    void GetMajorType(out Guid majorType);
    void IsCompressedFormat(out int compressed);
    void IsEqual(object? other, out uint flags);
    void GetRepresentation(Guid representationId, out nint representation);
    void FreeRepresentation(Guid representationId, nint representation);
}
