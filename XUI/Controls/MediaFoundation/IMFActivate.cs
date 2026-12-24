using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMFActivate (mfobjects.h) — FLAT definition (30 IMFAttributes slots as
/// placeholders, Attr10 = GetAllocatedString with its real signature, then
/// ActivateObject/ShutdownObject/DetachObject). Flattening avoids the
/// derived-interface slot misplacement seen live with IMFSample.
/// </summary>
[ComImport]
[Guid("7FEE9E9A-4A89-47A6-899C-B6A53A70FB67")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMFActivate
{
    // IMFAttributes slots 0-9 (placeholders).
    void Attr0(nint a, nint b);

    void Attr1(nint a, nint b);
    void Attr2(nint a, nint b);
    void Attr3(nint a, nint b);
    void Attr4(nint a, nint b);
    void Attr5(nint a, nint b);
    void Attr6(nint a, nint b);
    void Attr7(nint a, nint b);
    void Attr8(nint a, nint b);
    void Attr9(nint a, nint b);

    /// <summary>
    /// Real GetAllocatedString slot (IMFAttributes #10).
    /// </summary>
    void GetAllocatedString(ref Guid guidKey, out nint text, out uint length);

    void Attr11(nint a, nint b);
    void Attr12(nint a, nint b);
    void Attr13(nint a, nint b);
    void Attr14(nint a, nint b);
    void Attr15(nint a);
    void Attr16(nint a);
    void Attr17(nint a);
    void Attr18(nint a, nint b);
    void Attr19(nint a, nint b);
    void Attr20(nint a, nint b);
    void Attr21(nint a, nint b);
    void Attr22(nint a, nint b);
    void Attr23(nint a, nint b);
    void Attr24(nint a, nint b);
    void Attr25(nint a);
    void Attr26(nint a);
    void Attr27(out uint count); // GetCount
    void Attr28(nint a, nint b, nint c);
    void Attr29(nint a, nint b);

    void ActivateObject(ref Guid iid, out nint service); // void** — wrap with Marshal.GetObjectForIUnknown
    void ShutdownObject();
    void DetachObject();
}
