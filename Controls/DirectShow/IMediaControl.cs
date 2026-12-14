using System.Runtime.InteropServices;

namespace XUI.Controls.DirectShow;

/// <summary>
/// IMediaControl (control.h): a dual interface, so the four IDispatch slots
/// are declared as placeholders first (never called — only their count
/// matters for the vtable), followed by Run/Pause/Stop/…
/// </summary>
[ComImport]
[Guid("56A868B1-0AD4-11CE-B03A-0020AF0BA770")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMediaControl
{
    // IDispatch slots (count placeholders).
    void GetTypeInfoCount(out uint pctinfo);

    void GetTypeInfo(uint iTInfo, uint lcid, nint ppTInfo);

    void GetIDsOfNames(ref Guid riid, [MarshalAs(UnmanagedType.LPArray)] string[] names,
        uint cNames, uint lcid, nint rgszDispId);

    void Invoke(uint dispIdMember, ref Guid riid, uint lcid, ushort flags,
        nint pDispParams, nint pVarResult, nint pExcepInfo, out uint puArgErr);

    void Run();
    void Pause();
    void Stop();
    void GetState(uint timeoutMs, out uint state);
    void RenderFile(string fileName);
    void AddSourceFilter(string fileName, out object filter);
    void get_FilterCollection(out object collection);
    void get_RegFilterCollection(out object collection);
    void StopWhenReady();
}
