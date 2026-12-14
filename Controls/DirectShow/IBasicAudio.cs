using System.Runtime.InteropServices;

namespace XUI.Controls.DirectShow;

/// <summary>
/// IBasicAudio (control.h): dual interface; IDispatch slots first (placeholders), then Volume/Balance accessors.
/// </summary>
[ComImport]
[Guid("56A868B3-0AD4-11CE-B03A-0020AF0BA770")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IBasicAudio
{
    // IDispatch slots (count placeholders).
    void GetTypeInfoCount(out uint pctinfo);

    void GetTypeInfo(uint iTInfo, uint lcid, nint ppTInfo);

    void GetIDsOfNames(ref Guid riid, [MarshalAs(UnmanagedType.LPArray)] string[] names,
        uint cNames, uint lcid, nint rgszDispId);

    void Invoke(uint dispIdMember, ref Guid riid, uint lcid, ushort flags,
        nint pDispParams, nint pVarResult, nint pExcepInfo, out uint puArgErr);

    void put_Volume(int volume);
    void get_Volume(out int volume);
    void put_Balance(int balance);
    void get_Balance(out int balance);
}
