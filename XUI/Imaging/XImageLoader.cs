using System.Drawing.Imaging;
using System.Text;

namespace XUI.Imaging;

/// <summary>
/// Loads any image Windows can decode, plus formats it can't:
/// <list type="bullet">
/// <item>WIC: PNG, JPEG, BMP, TIFF (multi-page), ICO/CUR (all sizes), JPEG-XR, DDS, and, with Windows codecs installed, WebP, HEIC/HEIF, AVIF, JPEG XL, camera RAW.</item>
/// <item>GDI+: animated GIF (with frame delays), EMF/WMF vector metafiles.</item>
/// <item>Built in: TGA (all variants incl. RLE), QOI.</item>
/// </list>
/// Alpha is preserved (premultiplied BGRA), EXIF orientation is applied.
/// </summary>
public static class XImageLoader
{
    public static readonly string[] KnownExtensions =
    [
        ".png", ".jpg", ".jpeg", ".jpe", ".jfif", ".bmp", ".dib", ".gif", ".tif", ".tiff", ".ico", ".cur", ".emf", ".wmf",
        ".jxr", ".wdp", ".hdp", ".dds", ".webp", ".heic", ".heif", ".avif", ".jxl", ".tga", ".qoi",
        ".dng", ".cr2", ".cr3", ".nef", ".arw", ".orf", ".rw2", ".raf",
    ];

    public static string FileDialogFilter =>
        "All images|" + string.Join(";", KnownExtensions.Select(e => "*" + e)) + "|All files|*.*";

    public static XImageFile Load(string path) => Load(File.ReadAllBytes(path), Path.GetExtension(path));

    public static XImageFile Load(Stream stream, string? extensionHint = null)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return Load(ms.ToArray(), extensionHint);
    }

    public static XImageFile Load(byte[] data, string? extensionHint = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        string ext = (extensionHint ?? "").ToLowerInvariant();
        var kind = Sniff(data, ext);
        switch (kind)
        {
            case "GIF":
                return LoadGdi(data, "GIF");
            case "EMF":
            case "WMF":
                return LoadGdi(data, kind);
            case "TGA":
                return new XImageFile([Tga.Decode(data)], "TGA");
            case "QOI":
                return new XImageFile([Qoi.Decode(data)], "QOI");
            case "SVG":
                throw new NotSupportedException("SVG is vector XML; it is not supported yet by XImageLoader.");
        }

        try
        {
            var frames = Wic.Decode(data, out int orientation);
            if (frames.Count == 0)
            {
                throw new InvalidDataException("No frames.");
            }

            if (orientation != 1)
            {
                foreach (var f in frames)
                {
                    f.RotateFlip(OrientationToRotateFlip(orientation));
                }
            }

            int preferred = 0;
            if (kind is "ICO" or "CUR")
            {
                preferred = frames.Select((f, i) => (Area: f.Width * f.Height, i)).MaxBy(x => x.Area).i;
            }

            return new XImageFile(frames, kind, null, preferred);
        }
        catch (Exception wicError) when (wicError is not OutOfMemoryException)
        {
            try
            {
                return LoadGdi(data, kind);
            }
            catch
            {
                throw new NotSupportedException(
                    $"Cannot decode image ({kind}). If it's WebP/HEIC/AVIF/JXL, install the matching Windows codec extension.",
                    wicError);
            }
        }
    }

    /// <summary>
    /// Convenience: first (or preferred) frame as an Image you own.
    /// </summary>
    public static Image LoadImage(string path)
    {
        var f = Load(path);
        var img = f.Frames[f.PreferredFrame];
        foreach (var other in f.Frames)
        {
            if (other != img)
            {
                other.Dispose();
            }
        }

        return img;
    }

    private static XImageFile LoadGdi(byte[] data, string kind)
    {
        var ms = new MemoryStream(data); // GDI+ needs the stream for the image's lifetime
        var img = Image.FromStream(ms, useEmbeddedColorManagement: true, validateImageData: true);
        int[]? delays = null;
        if (img.FrameDimensionsList.Contains(FrameDimension.Time.Guid))
        {
            int n = img.GetFrameCount(FrameDimension.Time);
            if (n > 1)
            {
                delays = new int[n];
                byte[]? raw = null;
                try
                {
                    raw = img.GetPropertyItem(0x5100)?.Value;
                }
                catch (ArgumentException)
                {
                }

                for (int i = 0; i < n; i++)
                {
                    int cs = raw != null && raw.Length >= (i + 1) * 4 ? BitConverter.ToInt32(raw, i * 4) : 10;
                    delays[i] = cs <= 1 ? 100 : cs * 10; // browsers treat 0/10ms as 100ms
                }
            }
        }

        return new XImageFile([img], kind, delays);
    }

    private static string Sniff(byte[] d, string ext)
    {
        bool Starts(params byte[] sig) => d.Length >= sig.Length && sig.Select((b, i) => d[i] == b).All(x => x);
        // TGA has no magic number, and an uncompressed TGA header (00 00 02 00) collides with the CUR signature,
        // so the extension decides first.
        if (ext is ".tga" or ".icb" or ".vda" or ".vst")
        {
            return "TGA";
        }

        if (Starts(0x89, 0x50, 0x4E, 0x47))
        {
            return "PNG";
        }

        if (Starts(0xFF, 0xD8, 0xFF))
        {
            return "JPEG";
        }

        if (Starts((byte)'G', (byte)'I', (byte)'F', (byte)'8'))
        {
            return "GIF";
        }

        if (Starts((byte)'B', (byte)'M'))
        {
            return "BMP";
        }

        if (Starts(0x49, 0x49, 0x2A, 0x00) || Starts(0x4D, 0x4D, 0x00, 0x2A))
        {
            return ext is ".dng" or ".cr2" or ".nef" or ".arw" or ".orf" or ".rw2" ? "RAW" : "TIFF";
        }

        if (Starts(0x00, 0x00, 0x01, 0x00))
        {
            return "ICO";
        }

        if (Starts(0x00, 0x00, 0x02, 0x00))
        {
            return "CUR";
        }

        if (Starts((byte)'q', (byte)'o', (byte)'i', (byte)'f'))
        {
            return "QOI";
        }

        if (Starts((byte)'D', (byte)'D', (byte)'S', (byte)' '))
        {
            return "DDS";
        }

        if (Starts(0xD7, 0xCD, 0xC6, 0x9A))
        {
            return "WMF";
        }

        if (d.Length > 44 && d[40] == 0x20 && d[41] == 0x45 && d[42] == 0x4D && d[43] == 0x46)
        {
            return "EMF";
        }

        if (Starts(0x49, 0x49, 0xBC))
        {
            return "JXR";
        }

        if (d.Length > 12 && Encoding.ASCII.GetString(d, 0, 4) == "RIFF" && Encoding.ASCII.GetString(d, 8, 4) == "WEBP")
        {
            return "WebP";
        }

        if (d.Length > 12 && Encoding.ASCII.GetString(d, 4, 4) == "ftyp")
        {
            var brand = Encoding.ASCII.GetString(d, 8, 4);
            return brand.StartsWith("avi", StringComparison.Ordinal) ? "AVIF" : "HEIF";
        }

        if (Starts(0xFF, 0x0A) || Starts(0x00, 0x00, 0x00, 0x0C, 0x4A, 0x58, 0x4C, 0x20))
        {
            return "JXL";
        }

        if (ext == ".svg" || LooksLikeSvg(d))
        {
            return "SVG";
        }

        if (ext == ".tga" || ext == ".icb" || ext == ".vda" || ext == ".vst")
        {
            return "TGA";
        }

        return ext.Length > 1 ? ext[1..].ToUpperInvariant() : "Unknown";
    }

    private static bool LooksLikeSvg(byte[] d)
    {
        int n = Math.Min(d.Length, 512);
        var head = Encoding.UTF8.GetString(d, 0, n).TrimStart('﻿', ' ', '\r', '\n', '\t');
        return head.StartsWith("<svg", StringComparison.OrdinalIgnoreCase) ||
               (head.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase) && head.Contains("<svg", StringComparison.OrdinalIgnoreCase));
    }

    internal static RotateFlipType OrientationToRotateFlip(int o) => o switch
    {
        2 => RotateFlipType.RotateNoneFlipX,
        3 => RotateFlipType.Rotate180FlipNone,
        4 => RotateFlipType.RotateNoneFlipY,
        5 => RotateFlipType.Rotate90FlipX,
        6 => RotateFlipType.Rotate90FlipNone,
        7 => RotateFlipType.Rotate270FlipX,
        8 => RotateFlipType.Rotate270FlipNone,
        _ => RotateFlipType.RotateNoneFlipNone,
    };
}
