using System.Runtime.InteropServices;

namespace XUI.Controls.DirectShow;

/// <summary>
/// IVideoWindow (control.h): dual interface; IDispatch slots first (placeholders), then window properties/methods in header order.
/// </summary>
[ComImport]
[Guid("56A868B4-0AD4-11CE-B03A-0020AF0BA770")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IVideoWindow
{
    // IDispatch slots (count placeholders).
    void GetTypeInfoCount(out uint pctinfo);

    void GetTypeInfo(uint iTInfo, uint lcid, nint ppTInfo);

    void GetIDsOfNames(ref Guid riid, [MarshalAs(UnmanagedType.LPArray)] string[] names,
        uint cNames, uint lcid, nint rgszDispId);

    void Invoke(uint dispIdMember, ref Guid riid, uint lcid, ushort flags,
        nint pDispParams, nint pVarResult, nint pExcepInfo, out uint puArgErr);

    void put_Caption(string caption);
    void get_Caption(out string caption);
    void put_WindowStyle(int style);
    void get_WindowStyle(out int style);
    void put_WindowStyleEx(int styleEx);
    void get_WindowStyleEx(out int styleEx);
    void put_AutoShow(int autoShow);
    void get_AutoShow(out int autoShow);
    void put_WindowState(int state);
    void get_WindowState(out int state);
    void put_BackgroundPalette(int usePalette);
    void get_BackgroundPalette(out int usePalette);
    void put_Visible(int visible);
    void get_Visible(out int visible);
    void put_Left(int left);
    void get_Left(out int left);
    void put_Width(int width);
    void get_Width(out int width);
    void put_Top(int top);
    void get_Top(out int top);
    void put_Height(int height);
    void get_Height(out int height);
    void put_Owner(nint owner);
    void get_Owner(out nint owner);
    void put_MessageDrain(nint drain);
    void get_MessageDrain(out nint drain);
    void get_BorderColor(out int color);
    void put_BorderColor(int color);
    void get_FullScreenMode(out int fullScreen);
    void put_FullScreenMode(int fullScreen);
    void SetWindowForeground();
    void NotifyOwnerMessage(nint hwnd, uint message, nint wParam, nint lParam);
    void SetWindowPosition(int left, int top, int width, int height);
    void GetWindowPosition(out int left, out int top, out int width, out int height);
    void GetMinIdealImageSize(out int width, out int height);
    void GetMaxIdealImageSize(out int width, out int height);
    void GetRestorePosition(out int left, out int top, out int width, out int height);
    void HideCursor(int hide);
    void IsCursorHidden(out int hidden);
}
