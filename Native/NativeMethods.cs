using System.CodeDom.Compiler;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace XUI.Native;

internal static partial class NativeMethods
{
    public const int WM_ACTIVATE = 6;

    public const int WM_PAINT = 15;
    public const int WM_NCCALCSIZE = 131;

    public const int WM_NCHITTEST = 132;

    public const int WM_NCACTIVATE = 134;

    public const int WM_NCMOUSEMOVE = 160;

    public const int WM_NCLBUTTONDOWN = 161;

    public const int WM_NCLBUTTONUP = 162;

    public const int WM_NCLBUTTONDBLCLK = 163;

    public const int WM_NCMOUSELEAVE = 674;

    public const int WM_SYSCOMMAND = 274;

    public const int WM_DPICHANGED = 736;

    public const int HTTRANSPARENT = -1;

    public const int HTCLIENT = 1;

    public const int HTCAPTION = 2;

    public const int HTMINBUTTON = 8;

    public const int HTMAXBUTTON = 9;

    public const int HTLEFT = 10;

    public const int HTRIGHT = 11;

    public const int HTTOP = 12;

    public const int HTTOPLEFT = 13;

    public const int HTTOPRIGHT = 14;

    public const int HTBOTTOM = 15;

    public const int HTBOTTOMLEFT = 16;

    public const int HTBOTTOMRIGHT = 17;

    public const int HTCLOSE = 20;

    public const int SC_MINIMIZE = 61472;

    public const int SC_MAXIMIZE = 61488;

    public const int SC_CLOSE = 61536;

    public const int SC_RESTORE = 61728;

    public const int SC_SIZE = 61440;

    public const int SC_MOVE = 61456;

    public const int SC_KEYMENU = 61696;

    public const int WM_NCRBUTTONUP = 165;

    public const int WM_CONTEXTMENU = 123;

    public const int WM_POPUPSYSTEMMENU = 787;

    public const int WM_NCUAHDRAWCAPTION = 174;

    public const int WM_NCUAHDRAWFRAME = 175;

    public const int GWL_EXSTYLE = -20;

    public const int WS_EX_COMPOSITED = 33554432;

    public const uint TPM_RETURNCMD = 256u;

    public const uint TME_LEAVE = 2u;

    public const uint TME_NONCLIENT = 16u;

    public const uint SWP_NOSIZE = 1u;

    public const uint SWP_NOMOVE = 2u;

    public const uint SWP_NOZORDER = 4u;

    public const uint SWP_NOACTIVATE = 16u;

    public const uint SWP_FRAMECHANGED = 32u;

    public const int SM_CXSIZEFRAME = 32;

    public const int SM_CYSIZEFRAME = 33;

    public const int SM_CXPADDEDBORDER = 92;

    public const int DWMWA_NCRENDERING_POLICY = 2;

    public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

    public const int DWMWA_BORDER_COLOR = 34;

    public const int DWMNCRP_DISABLED = 1;

    public const int DWMNCRP_ENABLED = 2;

    public const int DWMWA_COLOR_NONE = -2;

    public const int DWMWA_COLOR_DEFAULT = -1;

    public const int WM_MOVING = 534;

    public const int WM_ENTERSIZEMOVE = 561;

    public const int WM_EXITSIZEMOVE = 562;

    public const int WS_EX_TOOLWINDOW = 128;

    public const int WS_EX_NOACTIVATE = 134217728;

    public const int WS_EX_TRANSPARENT = 32;

    public const int WS_EX_TOPMOST = 8;

    public const int SB_HORZ = 0;

    public const int SB_VERT = 1;

    public const int SIF_RANGE = 1;

    public const int SIF_PAGE = 2;

    public const int SIF_POS = 4;

    public const int SIF_TRACKPOS = 16;

    public const int SIF_ALL = 23;

    public const int OBJID_VSCROLL = -5;

    public const int OBJID_HSCROLL = -6;

    public const int STATE_SYSTEM_INVISIBLE = 32768;

    public const int STATE_SYSTEM_OFFSCREEN = 65536;

    public const int WM_HSCROLL = 276;

    public const int WM_VSCROLL = 277;

    public const int SB_THUMBPOSITION = 4;

    public const int SB_ENDSCROLL = 8;

    public const int EM_LINESCROLL = 182;

    public const int EM_GETSCROLLPOS = 1245;

    public const int EM_SETSCROLLPOS = 1246;

    public static bool IsWindows11 { get; } = Environment.OSVersion.Version.Build >= 22000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", ExactSpelling = true)]
    public static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", ExactSpelling = true)]
    public static extern nint SetWindowLongPtr(nint hWnd, int nIndex, nint value);

    public unsafe static int DwmExtendFrameIntoClientArea(nint hwnd, in MARGINS margins)
    {
        int result;
        fixed (MARGINS* _margins_native = &margins)
        {
            result = __PInvoke(hwnd, _margins_native);
        }

        return result;
        [DllImport("dwmapi.dll", EntryPoint = "DwmExtendFrameIntoClientArea", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __hwnd_native, MARGINS* __margins_native);
    }

    public unsafe static int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size)
    {
        int result;
        fixed (int* _value_native = &value)
        {
            result = __PInvoke(hwnd, attribute, _value_native, size);
        }

        return result;
        [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __hwnd_native, int __attribute_native, int* __value_native, int __size_native);
    }

    [DllImport("dwmapi.dll", ExactSpelling = true)]
    public static extern int DwmFlush();

    public static nint GetSystemMenu(nint hWnd, [MarshalAs(UnmanagedType.Bool)] bool bRevert)
    {
        int _bRevert_native = (bRevert ? 1 : 0);
        return __PInvoke(hWnd, _bRevert_native);
        [DllImport("user32.dll", EntryPoint = "GetSystemMenu", ExactSpelling = true)]
        static extern nint __PInvoke(nint __hWnd_native, int __bRevert_native);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    public static extern int TrackPopupMenuEx(nint hMenu, uint uFlags, int x, int y, nint hwnd, nint lptpm);

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool PostMessage(nint hWnd, int msg, nint wParam, nint lParam)
    {
        int num = __PInvoke(hWnd, msg, wParam, lParam);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "PostMessageW", ExactSpelling = true)]
        static extern int __PInvoke(nint __hWnd_native, int __msg_native, nint __wParam_native, nint __lParam_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public unsafe static bool TrackMouseEvent(ref TRACKMOUSEEVENT lpEventTrack)
    {
        int num;
        fixed (TRACKMOUSEEVENT* _lpEventTrack_native = &lpEventTrack)
        {
            num = __PInvoke(_lpEventTrack_native);
        }

        return num != 0;
        [DllImport("user32.dll", EntryPoint = "TrackMouseEvent", ExactSpelling = true)]
        unsafe static extern int __PInvoke(TRACKMOUSEEVENT* __lpEventTrack_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags)
    {
        int num = __PInvoke(hWnd, hWndInsertAfter, x, y, cx, cy, flags);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "SetWindowPos", ExactSpelling = true)]
        static extern int __PInvoke(
            nint __hWnd_native,
            nint __hWndInsertAfter_native,
            int __x_native,
            int __y_native,
            int __cx_native,
            int __cy_native,
            uint __flags_native);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    public static extern int GetSystemMetricsForDpi(int nIndex, uint dpi);

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool IsZoomed(nint hWnd)
    {
        int num = __PInvoke(hWnd);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "IsZoomed", ExactSpelling = true)]
        static extern int __PInvoke(nint __hWnd_native);
    }

    public unsafe static int SetWindowTheme(nint hwnd, string? pszSubAppName, string? pszSubIdList)
    {
        int result;
        fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(pszSubIdList))
        {
            void* _pszSubIdList_native = ptr;
            fixed (char* ptr2 = &Utf16StringMarshaller.GetPinnableReference(pszSubAppName))
            {
                void* _pszSubAppName_native = ptr2;
                result = __PInvoke(hwnd, (ushort*)_pszSubAppName_native, (ushort*)_pszSubIdList_native);
            }
        }

        return result;
        [DllImport("uxtheme.dll", EntryPoint = "SetWindowTheme", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __hwnd_native, ushort* __pszSubAppName_native, ushort* __pszSubIdList_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool CreateCaret(nint hWnd, nint hBitmap, int nWidth, int nHeight)
    {
        int num = __PInvoke(hWnd, hBitmap, nWidth, nHeight);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "CreateCaret", ExactSpelling = true)]
        static extern int __PInvoke(nint __hWnd_native, nint __hBitmap_native, int __nWidth_native, int __nHeight_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool DestroyCaret()
    {
        int num = __PInvoke();
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "DestroyCaret", ExactSpelling = true)]
        static extern int __PInvoke();
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool SetCaretPos(int x, int y)
    {
        int num = __PInvoke(x, y);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "SetCaretPos", ExactSpelling = true)]
        static extern int __PInvoke(int __x_native, int __y_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool ShowCaret(nint hWnd)
    {
        int num = __PInvoke(hWnd);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "ShowCaret", ExactSpelling = true)]
        static extern int __PInvoke(nint __hWnd_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool HideCaret(nint hWnd)
    {
        int num = __PInvoke(hWnd);
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "HideCaret", ExactSpelling = true)]
        static extern int __PInvoke(nint __hWnd_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool DeleteObject(nint hObject)
    {
        int num = __PInvoke(hObject);
        return num != 0;
        [DllImport("gdi32.dll", EntryPoint = "DeleteObject", ExactSpelling = true)]
        static extern int __PInvoke(nint __hObject_native);
    }

    [DllImport("gdi32.dll", ExactSpelling = true)]
    public static extern nint CreateSolidBrush(int colorRef);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    public static extern int SetBkColor(nint hdc, int colorRef);

    [DllImport("gdi32.dll", ExactSpelling = true)]
    public static extern int SetTextColor(nint hdc, int colorRef);

    public static int ColorRef(Color c)
    {
        return c.R | (c.G << 8) | (c.B << 16);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public static bool ReleaseCapture()
    {
        int num = __PInvoke();
        return num != 0;
        [DllImport("user32.dll", EntryPoint = "ReleaseCapture", ExactSpelling = true)]
        static extern int __PInvoke();
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
    public static extern nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

    [return: MarshalAs(UnmanagedType.Bool)]
    public unsafe static bool GetScrollInfo(nint hwnd, int nBar, ref SCROLLINFO lpsi)
    {
        int num;
        fixed (SCROLLINFO* _lpsi_native = &lpsi)
        {
            num = __PInvoke(hwnd, nBar, _lpsi_native);
        }

        return num != 0;
        [DllImport("user32.dll", EntryPoint = "GetScrollInfo", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __hwnd_native, int __nBar_native, SCROLLINFO* __lpsi_native);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    public unsafe static bool GetScrollBarInfo(nint hwnd, int idObject, ref SCROLLBARINFO psbi)
    {
        int num;
        fixed (SCROLLBARINFO* _psbi_native = &psbi)
        {
            num = __PInvoke(hwnd, idObject, _psbi_native);
        }

        return num != 0;
        [DllImport("user32.dll", EntryPoint = "GetScrollBarInfo", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __hwnd_native, int __idObject_native, SCROLLBARINFO* __psbi_native);
    }

    public unsafe static nint SendMessage(nint hWnd, int msg, nint wParam, ref POINT lParam)
    {
        nint result;
        fixed (POINT* _lParam_native = &lParam)
        {
            result = __PInvoke(hWnd, msg, wParam, _lParam_native);
        }

        return result;
        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        unsafe static extern nint __PInvoke(nint __hWnd_native, int __msg_native, nint __wParam_native, POINT* __lParam_native);
    }

    public static int LoWord(nint v)
    {
        return (short)v;
    }

    public static int HiWord(nint v)
    {
        return (short)((long)v >> 16);
    }

    public static void SetDwmInt(nint hwnd, int attribute, int value)
    {
        try
        {
            DwmSetWindowAttribute(hwnd, attribute, ref value, 4);
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    public static int ToColorRef(Color c)
    {
        return c.R | (c.G << 8) | (c.B << 16);
    }

    public static void FrameChanged(nint hwnd)
    {
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 55u);
    }
}
