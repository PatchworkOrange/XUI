using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// IMFSample (mfobjects.h) — FLAT definition: the 30 IMFAttributes slots are
/// declared as placeholders first. (Interface inheritance flattening in
/// .NET misplaced the derived slots in live testing: GetSampleFlags hit
/// attribute methods and GetBufferByIndex faulted natively. Flat works.)
/// </summary>
[ComImport]
[Guid("C40A00F2-B93A-4D80-AE8C-5A1C634F58E4")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMFSample
{
    // IMFAttributes slots 0-29 (placeholders — only slot count matters).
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
    void Attr10(nint a, nint b);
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

    // IMFSample's own methods, header order.
    void GetSampleFlags(out uint flags);

    void SetSampleFlags(uint flags);
    void GetSampleTime(out long time);
    void SetSampleTime(long time);
    void GetSampleDuration(out long duration);
    void SetSampleDuration(long duration);
    void GetBufferCount(out uint count);
    void GetBufferByIndex(uint index, out IMFMediaBuffer buffer);
    void ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
    void AddBuffer(IMFMediaBuffer buffer);
    void RemoveBufferByIndex(uint index);
    void RemoveAllBuffers();
    void GetTotalLength(out uint length);
    void CopyToBuffer(IMFMediaBuffer buffer);
}
