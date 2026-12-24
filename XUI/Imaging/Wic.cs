using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace XUI.Imaging;

/// <summary>
/// Windows Imaging Component decoding via direct COM vtable calls (function pointers, no runtime
/// marshalling). Decodes anything with an installed WIC codec (PNG, JPEG, BMP, TIFF, ICO, GIF, JPEG-XR,
/// DDS, WebP, HEIF/HEIC, AVIF, camera RAW, JPEG XL...) to premultiplied 32-bit BGRA, so alpha is exact.
/// </summary>
internal static unsafe partial class Wic
{
    private static readonly Guid CLSID_WICImagingFactory = new("cacaf262-9370-4615-a13b-9f5539da4c0a");
    private static readonly Guid IID_IWICImagingFactory = new("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    private static readonly Guid GUID_WICPixelFormat32bppPBGRA = new("6fddc324-4e03-4bfe-b185-3d77768dc910");

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid rclsid, nint pUnkOuter, uint dwClsContext, in Guid riid, out nint ppv);

    [LibraryImport("ole32.dll")]
    private static partial int CoInitializeEx(nint reserved, uint coInit);

    [LibraryImport("ole32.dll")]
    private static partial int PropVariantClear(ref PROPVARIANT pvar);

    [ThreadStatic]
    private static nint t_factory;

    private static void** V(nint obj) => *(void***)obj;

    private static void Release(nint obj)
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

    private static nint Factory
    {
        get
        {
            if (t_factory != 0)
            {
                return t_factory;
            }

            int hr = CoCreateInstance(CLSID_WICImagingFactory, 0, 1 /*CLSCTX_INPROC_SERVER*/, IID_IWICImagingFactory, out var f);
            if (hr == unchecked((int)0x800401F0)) // CO_E_NOTINITIALIZED (worker thread)
            {
                CoInitializeEx(0, 0 /*COINIT_MULTITHREADED*/);
                hr = CoCreateInstance(CLSID_WICImagingFactory, 0, 1, IID_IWICImagingFactory, out f);
            }

            Check(hr);
            return t_factory = f;
        }
    }

    /// <summary>
    /// Decodes every frame of an encoded image held in memory.
    /// </summary>
    public static List<Bitmap> Decode(byte[] data, out int orientation)
    {
        orientation = 1;
        var frames = new List<Bitmap>();
        nint factory = Factory;
        nint stream = 0;
        nint decoder = 0;
        fixed (byte* p = data)
        {
            try
            {
                Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)V(factory)[14])(
                    factory,
                    &stream));                     // CreateStream
                Check(((delegate* unmanaged[Stdcall]<nint, byte*, uint, int>)V(stream)[16])(
                    stream,
                    p,
                    (uint)data.Length));      // InitializeFromMemory
                Check(((delegate* unmanaged[Stdcall]<nint, nint, Guid*, int, nint*, int>)V(factory)[4])(
                    factory,
                    stream,
                    null,
                    1 /*CacheOnLoad*/,
                    &decoder)); // CreateDecoderFromStream
                uint count = 0;
                Check(((delegate* unmanaged[Stdcall]<nint, uint*, int>)V(decoder)[12])(
                    decoder,
                    &count));                        // GetFrameCount
                for (uint i = 0; i < count; i++)
                {
                    nint frame = 0;
                    Check(((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)V(decoder)[13])(decoder, i, &frame));           // GetFrame
                    try
                    {
                        if (i == 0)
                        {
                            orientation = ReadOrientation(frame);
                        }

                        frames.Add(ToBitmap(factory, frame));
                    }
                    finally
                    {
                        Release(frame);
                    }
                }
            }
            catch
            {
                foreach (var f in frames)
                {
                    f.Dispose();
                }

                throw;
            }
            finally
            {
                Release(decoder);
                Release(stream);
            }
        }

        return frames;
    }

    private static Bitmap ToBitmap(nint factory, nint frame)
    {
        nint conv = 0;
        try
        {
            Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)V(factory)[10])(
                factory,
                &conv));                              // CreateFormatConverter
            var fmt = GUID_WICPixelFormat32bppPBGRA;
            Check(((delegate* unmanaged[Stdcall]<nint, nint, Guid*, int, nint, double, int, int>)V(conv)[8])(
                conv,
                frame,
                &fmt,
                0,
                0,
                0.0,
                0)); // Initialize
            uint w;
            uint h;
            Check(((delegate* unmanaged[Stdcall]<nint, uint*, uint*, int>)V(conv)[3])(
                conv,
                &w,
                &h));                              // GetSize
            var bmp = new Bitmap((int)w, (int)h, PixelFormat.Format32bppPArgb);
            var bd = bmp.LockBits(new Rectangle(0, 0, (int)w, (int)h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                uint stride = (uint)bd.Stride;
                Check(((delegate* unmanaged[Stdcall]<nint, void*, uint, uint, byte*, int>)V(conv)[7])(
                    conv,
                    null,
                    stride,
                    stride * h,
                    (byte*)bd.Scan0)); // CopyPixels
            }
            finally
            {
                bmp.UnlockBits(bd);
            }

            double dx;
            double dy;
            if (((delegate* unmanaged[Stdcall]<nint, double*, double*, int>)V(frame)[5])(frame, &dx, &dy) >= 0
                && dx > 1
                && dy > 1)  // GetResolution
            {
                bmp.SetResolution((float)dx, (float)dy);
            }

            return bmp;
        }
        finally
        {
            Release(conv);
        }
    }

    private static int ReadOrientation(nint frame)
    {
        nint reader = 0;
        try
        {
            if (((delegate* unmanaged[Stdcall]<nint, nint*, int>)V(frame)[8])(frame, &reader) < 0 || reader == 0)
            {
                return 1;     // GetMetadataQueryReader
            }

            foreach (var query in new[] { "/app1/ifd/{ushort=274}", "/ifd/{ushort=274}" })
            {
                var pv = new PROPVARIANT();
                fixed (char* q = query)
                {
                    if (((delegate* unmanaged[Stdcall]<nint, char*, PROPVARIANT*, int>)V(reader)[5])(
                        reader,
                        q,
                        &pv) >= 0)    // GetMetadataByName
                    {
                        int value = pv.vt == 18 /*VT_UI2*/ ? (ushort)pv.p1 : 1;
                        PropVariantClear(ref pv);
                        if (value is >= 1 and <= 8)
                        {
                            return value;
                        }
                    }
                }
            }

            return 1;
        }
        catch
        {
            return 1;
        }
        finally
        {
            Release(reader);
        }
    }
}
