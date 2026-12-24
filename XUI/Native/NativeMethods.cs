using System.Runtime.InteropServices;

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

    // The 32-bit user32 exports use the original LONG entry points.
    public static nint GetWindowLongPtr(nint hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLong64(hWnd, nIndex) : GetWindowLong32(hWnd, nIndex);

    public static nint SetWindowLongPtr(nint hWnd, int nIndex, nint value) =>
        IntPtr.Size == 8 ? SetWindowLong64(hWnd, nIndex, value) : SetWindowLong32(hWnd, nIndex, (int)value);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static partial nint GetWindowLong64(nint hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static partial int GetWindowLong32(nint hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static partial nint SetWindowLong64(nint hWnd, int nIndex, nint value);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static partial int SetWindowLong32(nint hWnd, int nIndex, int value);

    [LibraryImport("dwmapi.dll")]
    public static partial int DwmExtendFrameIntoClientArea(nint hwnd, in MARGINS margins);

    [LibraryImport("dwmapi.dll")]
    public static partial int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    [LibraryImport("dwmapi.dll")]
    public static partial int DwmFlush();

    [LibraryImport("user32.dll")]
    public static partial nint GetSystemMenu(nint hWnd, [MarshalAs(UnmanagedType.Bool)] bool bRevert);

    [LibraryImport("user32.dll")]
    public static partial int TrackPopupMenuEx(nint hMenu, uint uFlags, int x, int y, nint hwnd, nint lptpm);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    public static partial bool PostMessage(nint hWnd, int msg, nint wParam, nint lParam);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool TrackMouseEvent(ref TRACKMOUSEEVENT lpEventTrack);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [LibraryImport("user32.dll")]
    public static partial int GetSystemMetricsForDpi(int nIndex, uint dpi);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool IsZoomed(nint hWnd);

    [LibraryImport("uxtheme.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int SetWindowTheme(nint hwnd, string? pszSubAppName, string? pszSubIdList);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool CreateCaret(nint hWnd, nint hBitmap, int nWidth, int nHeight);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool DestroyCaret();

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool SetCaretPos(int x, int y);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool ShowCaret(nint hWnd);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool HideCaret(nint hWnd);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("gdi32.dll")]
    public static partial bool DeleteObject(nint hObject);

    [LibraryImport("gdi32.dll")]
    public static partial nint CreateSolidBrush(int colorRef);

    [LibraryImport("gdi32.dll")]
    public static partial int SetBkColor(nint hdc, int colorRef);

    [LibraryImport("gdi32.dll")]
    public static partial int SetTextColor(nint hdc, int colorRef);

    public static int ColorRef(Color c)
    {
        return c.R | (c.G << 8) | (c.B << 16);
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool ReleaseCapture();

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    public static partial nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool GetScrollInfo(nint hwnd, int nBar, ref SCROLLINFO lpsi);

    [return: MarshalAs(UnmanagedType.Bool)]
    [LibraryImport("user32.dll")]
    public static partial bool GetScrollBarInfo(nint hwnd, int idObject, ref SCROLLBARINFO psbi);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    public static partial nint SendMessage(nint hWnd, int msg, nint wParam, ref POINT lParam);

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
