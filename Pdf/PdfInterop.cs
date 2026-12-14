using System.CodeDom.Compiler;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace XUI.Pdf;

internal static class PdfInterop
{
    private static readonly Guid IID_IPdfDocumentStatics = new Guid("433A0B5F-C007-4788-90F2-08143D922599");

    private static readonly Guid IID_IPdfPageRenderOptions = new Guid("3C98056F-B7CF-4C29-9A04-52D90267F425");

    private static readonly Guid IID_IRandomAccessStream = new Guid("905A0FE1-BC53-11DF-8C49-001E4FC686DA");

    private static readonly Guid IID_IAsyncInfo = new Guid("00000036-0000-0000-C000-000000000046");

    private const int E_WRONG_PASSWORD = -2147023573;

    private static nint s_factory;

    private static double s_scale = 1.0;

    internal static nint Factory
    {
        get
        {
            if (s_factory != 0)
            {
                return s_factory;
            }

            nint num = HString("Windows.Data.Pdf.PdfDocument");
            try
            {
                if (RoGetActivationFactory(num, in IID_IPdfDocumentStatics, out var factory) >= 0)
                {
                    s_factory = factory;
                }
            }
            finally
            {
                WindowsDeleteString(num);
            }

            return s_factory;
        }
    }

    [DllImport("combase.dll", ExactSpelling = true)]
    internal static extern int RoInitialize(int type);

    private unsafe static int RoGetActivationFactory(nint classId, in Guid iid, out nint factory)
    {
        factory = 0;
        int result;
        fixed (nint* _factory_native = &factory)
        {
            fixed (Guid* _iid_native = &iid)
            {
                result = __PInvoke(classId, _iid_native, _factory_native);
            }
        }

        return result;
        [DllImport("combase.dll", EntryPoint = "RoGetActivationFactory", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __classId_native, Guid* __iid_native, nint* __factory_native);
    }

    private unsafe static int RoActivateInstance(nint classId, out nint instance)
    {
        instance = 0;
        int result;
        fixed (nint* _instance_native = &instance)
        {
            result = __PInvoke(classId, _instance_native);
        }

        return result;
        [DllImport("combase.dll", EntryPoint = "RoActivateInstance", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __classId_native, nint* __instance_native);
    }

    private unsafe static int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string source, uint length, out nint hstring)
    {
        hstring = 0;
        int result;
        fixed (nint* _hstring_native = &hstring)
        {
            fixed (char* ptr = &Utf16StringMarshaller.GetPinnableReference(source))
            {
                void* _source_native = ptr;
                result = __PInvoke((ushort*)_source_native, length, _hstring_native);
            }
        }

        return result;
        [DllImport("combase.dll", EntryPoint = "WindowsCreateString", ExactSpelling = true)]
        unsafe static extern int __PInvoke(ushort* __source_native, uint __length_native, nint* __hstring_native);
    }

    [DllImport("combase.dll", ExactSpelling = true)]
    private static extern int WindowsDeleteString(nint hstring);

    [DllImport("shlwapi.dll", ExactSpelling = true)]
    private unsafe static extern nint SHCreateMemStream(byte* init, uint size);

    private unsafe static int CreateRandomAccessStreamOverStream(nint stream, int options, in Guid riid, out nint ppv)
    {
        ppv = 0;
        int result;
        fixed (nint* _ppv_native = &ppv)
        {
            fixed (Guid* _riid_native = &riid)
            {
                result = __PInvoke(stream, options, _riid_native, _ppv_native);
            }
        }

        return result;
        [DllImport("shcore.dll", EntryPoint = "CreateRandomAccessStreamOverStream", ExactSpelling = true)]
        unsafe static extern int __PInvoke(nint __stream_native, int __options_native, Guid* __riid_native, nint* __ppv_native);
    }

    private unsafe static void** V(nint obj)
    {
        return *(void***)obj;
    }

    internal unsafe static void Release(nint obj)
    {
        if (obj != 0)
        {
            ((delegate* unmanaged[Stdcall]<nint, uint>)V(obj)[2])(obj);
        }
    }

    private static void Check(int hr)
    {
        if (hr < 0)
        {
            Marshal.ThrowExceptionForHR(hr);
        }
    }

    private unsafe static nint QueryInterface(nint obj, Guid iid)
    {
        nint result = default;
        Check(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)(*V(obj)))(obj, &iid, &result));
        return result;
    }

    private static nint HString(string s)
    {
        Check(WindowsCreateString(s, (uint)s.Length, out var hstring));
        return hstring;
    }

    private unsafe static int Wait(nint asyncOp)
    {
        nint num = QueryInterface(asyncOp, IID_IAsyncInfo);
        try
        {
            int num2 = 0;
            int num3 = 0;
            while (true)
            {
                Check(((delegate* unmanaged[Stdcall]<nint, int*, int>)V(num)[7])(num, &num2));
                switch (num2)
                {
                    case 0:
                        if (++num3 < 50)
                        {
                            Thread.Yield();
                        }
                        else
                        {
                            Thread.Sleep(1);
                        }

                        break;
                    case 1:
                        return 0;
                    default:
                        {
                            int num4 = 0;
                            ((delegate* unmanaged[Stdcall]<nint, int*, int>)V(num)[8])(num, &num4);
                            return (num4 != 0) ? num4 : (-2147467260);
                        }
                }
            }
        }
        finally
        {
            Release(num);
        }
    }

    private static nint WrapStream(nint istream)
    {
        Check(CreateRandomAccessStreamOverStream(istream, 0, in IID_IRandomAccessStream, out var ppv));
        return ppv;
    }

    internal unsafe static nint LoadDocument(byte[] data, string? password)
    {
        nint factory = Factory;
        if (factory == 0)
        {
            throw new PlatformNotSupportedException("The Windows PDF engine (Windows.Data.Pdf) is not available.");
        }

        nint num = 0;
        nint num2 = 0;
        nint num3 = 0;
        nint num4;
        fixed (byte* init = data)
        {
            num4 = SHCreateMemStream(init, (uint)data.Length);
        }

        if (num4 == 0)
        {
            throw new OutOfMemoryException();
        }

        try
        {
            num = WrapStream(num4);
            if (password != null)
            {
                num3 = HString(password);
                Check(((delegate* unmanaged[Stdcall]<nint, nint, nint, nint*, int>)V(factory)[9])(factory, num, num3, &num2));
            }
            else
            {
                Check(((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)V(factory)[8])(factory, num, &num2));
            }

            int num5 = Wait(num2);
            if (num5 == -2147023573)
            {
                throw new PdfPasswordException(password != null);
            }

            Check(num5);
            nint result = default;
            Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)V(num2)[8])(num2, &result));
            return result;
        }
        finally
        {
            Release(num2);
            Release(num);
            Release(num4);
            if (num3 != 0)
            {
                WindowsDeleteString(num3);
            }
        }
    }

    internal unsafe static int PageCount(nint doc)
    {
        uint result = default;
        Check(((delegate* unmanaged[Stdcall]<nint, uint*, int>)V(doc)[7])(doc, &result));
        return (int)result;
    }

    internal unsafe static bool IsPasswordProtected(nint doc)
    {
        byte b = default;
        Check(((delegate* unmanaged[Stdcall]<nint, byte*, int>)V(doc)[8])(doc, &b));
        return b != 0;
    }

    internal unsafe static nint GetPage(nint doc, int index)
    {
        nint result = default;
        Check(((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)V(doc)[6])(doc, (uint)index, &result));
        return result;
    }

    internal unsafe static SizeF PageSize(nint page)
    {
        SizeF result = default;
        Check(((delegate* unmanaged[Stdcall]<nint, SizeF*, int>)V(page)[10])(page, &result));
        return result;
    }

    internal static Bitmap Render(nint page, int width, int height, Color background)
    {
        Bitmap bitmap = RenderRaw(
            page,
            Math.Max(1, (int)Math.Round((double)width / s_scale)),
            Math.Max(1, (int)Math.Round((double)height / s_scale)),
            background);
        if (bitmap.Width == width && bitmap.Height == height)
        {
            return bitmap;
        }

        if (Math.Abs(bitmap.Width - width) > 2)
        {
            s_scale *= (double)bitmap.Width / (double)width;
            bitmap.Dispose();
            bitmap = RenderRaw(
                page,
                Math.Max(1, (int)Math.Round((double)width / s_scale)),
                Math.Max(1, (int)Math.Round((double)height / s_scale)),
                background);
            if (bitmap.Width == width && bitmap.Height == height)
            {
                return bitmap;
            }
        }

        Bitmap bitmap2 = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
        bitmap2.SetResolution(96f, 96f);
        using (Graphics graphics = Graphics.FromImage(bitmap2))
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            using ImageAttributes imageAttributes = new ImageAttributes();
            imageAttributes.SetWrapMode(WrapMode.TileFlipXY);
            graphics.DrawImage(
                bitmap,
                new Rectangle(0, 0, width, height),
                0,
                0,
                bitmap.Width,
                bitmap.Height,
                GraphicsUnit.Pixel,
                imageAttributes);
        }

        bitmap.Dispose();
        return bitmap2;
    }

    private unsafe static Bitmap RenderRaw(nint page, int width, int height, Color background)
    {
        nint num = SHCreateMemStream(null, 0u);
        nint num2 = 0;
        nint instance = 0;
        nint num3 = 0;
        nint num4 = 0;
        nint num5 = 0;
        if (num == 0)
        {
            throw new OutOfMemoryException();
        }

        try
        {
            num2 = WrapStream(num);
            num5 = HString("Windows.Data.Pdf.PdfPageRenderOptions");
            Check(RoActivateInstance(num5, out instance));
            num3 = QueryInterface(instance, IID_IPdfPageRenderOptions);
            Check(((delegate* unmanaged[Stdcall]<nint, uint, int>)V(num3)[9])(num3, (uint)width));
            Check(((delegate* unmanaged[Stdcall]<nint, uint, int>)V(num3)[11])(num3, (uint)height));
            uint num6 = (uint)(background.A | (background.R << 8) | (background.G << 16) | (background.B << 24));
            Check(((delegate* unmanaged[Stdcall]<nint, uint, int>)V(num3)[13])(num3, num6));
            Check(((delegate* unmanaged[Stdcall]<nint, nint, nint, nint*, int>)V(page)[7])(page, num2, num3, &num4));
            Check(Wait(num4));
            return ReadBitmap(num);
        }
        finally
        {
            Release(num4);
            Release(num3);
            Release(instance);
            Release(num2);
            Release(num);
            if (num5 != 0)
            {
                WindowsDeleteString(num5);
            }
        }
    }

    private unsafe static Bitmap ReadBitmap(nint istream)
    {
        ulong num = default;
        Check(((delegate* unmanaged[Stdcall]<nint, long, int, ulong*, int>)V(istream)[5])(istream, 0L, 2, &num));
        Check(((delegate* unmanaged[Stdcall]<nint, long, int, ulong*, int>)V(istream)[5])(istream, 0L, 0, null));
        byte[] array = new byte[num];
        uint count = default;
        fixed (byte* ptr = array)
        {
            Check(((delegate* unmanaged[Stdcall]<nint, byte*, uint, uint*, int>)V(istream)[3])(istream, ptr, (uint)num, &count));
        }

        using MemoryStream stream = new MemoryStream(array, 0, (int)count);
        using Bitmap bitmap = new Bitmap(stream);
        Bitmap bitmap2 = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format32bppPArgb);
        bitmap2.SetResolution(96f, 96f);
        using (Graphics graphics = Graphics.FromImage(bitmap2))
        {
            graphics.DrawImage(
                bitmap,
                new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                GraphicsUnit.Pixel);
        }

        return bitmap2;
    }
}
