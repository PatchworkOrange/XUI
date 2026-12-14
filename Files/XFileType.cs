namespace XUI.Files;

/// <summary>
/// Content-based file type detection by magic bytes — it reads the header, not the extension. Returns a
/// <see cref="FileFormat"/>, with MIME type and a typical extension. Pure and unit-testable.
/// </summary>
public static class XFileType
{
    /// <summary>
    /// Detect a format from the first bytes of a file's content.
    /// </summary>
    public static FileFormat Detect(ReadOnlySpan<byte> h)
    {
        if (h.Length < 2)
        {
            return FileFormat.Unknown;
        }

        // byte-order marks / text
        if (Starts(h, 0xEF, 0xBB, 0xBF))
        {
            return FileFormat.Utf8Bom;
        }

        if (Starts(h, 0xFF, 0xFE) || Starts(h, 0xFE, 0xFF))
        {
            return FileFormat.Utf16;
        }

        // images
        if (Starts(h, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A))
        {
            return FileFormat.Png;
        }

        if (Starts(h, 0xFF, 0xD8, 0xFF))
        {
            return FileFormat.Jpeg;
        }

        if (Ascii(h, "GIF87a") || Ascii(h, "GIF89a"))
        {
            return FileFormat.Gif;
        }

        if (Starts(h, 0x42, 0x4D))
        {
            return FileFormat.Bmp;
        }

        if (h.Length >= 12 && Ascii(h, "RIFF") && Ascii(h[8..], "WEBP"))
        {
            return FileFormat.WebP;
        }

        if (h.Length >= 12 && Ascii(h, "RIFF") && Ascii(h[8..], "WAVE"))
        {
            return FileFormat.Wav;
        }

        if (h.Length >= 12 && Ascii(h, "RIFF") && Ascii(h[8..], "AVI "))
        {
            return FileFormat.Avi;
        }

        if (Starts(h, 0x49, 0x49, 0x2A, 0x00) || Starts(h, 0x4D, 0x4D, 0x00, 0x2A))
        {
            return FileFormat.Tiff;
        }

        if (Starts(h, 0x00, 0x00, 0x01, 0x00))
        {
            return FileFormat.Ico;
        }

        // archives / compression
        if (Starts(h, 0x50, 0x4B, 0x03, 0x04) || Starts(h, 0x50, 0x4B, 0x05, 0x06) || Starts(h, 0x50, 0x4B, 0x07, 0x08))
        {
            return FileFormat.Zip;
        }

        if (Starts(h, 0x1F, 0x8B))
        {
            return FileFormat.Gzip;
        }

        if (Ascii(h, "BZh"))
        {
            return FileFormat.Bzip2;
        }

        if (Starts(h, 0xFD, 0x37, 0x7A, 0x58, 0x5A, 0x00))
        {
            return FileFormat.Xz;
        }

        if (Starts(h, 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C))
        {
            return FileFormat.SevenZip;
        }

        if (Ascii(h, "Rar!"))
        {
            return FileFormat.Rar;
        }

        if (Starts(h, 0x28, 0xB5, 0x2F, 0xFD))
        {
            return FileFormat.Zstd;
        }

        // audio / video
        if (Ascii(h, "ID3") || Starts(h, 0xFF, 0xFB) || Starts(h, 0xFF, 0xF3) || Starts(h, 0xFF, 0xF2))
        {
            return FileFormat.Mp3;
        }

        if (Ascii(h, "fLaC"))
        {
            return FileFormat.Flac;
        }

        if (Ascii(h, "OggS"))
        {
            return FileFormat.Ogg;
        }

        if (h.Length >= 12 && Ascii(h[4..], "ftyp"))
        {
            return FileFormat.Mp4;
        }

        if (Starts(h, 0x1A, 0x45, 0xDF, 0xA3))
        {
            return FileFormat.Mkv; // also WebM (EBML)
        }

        if (Starts(h, 0x52, 0x61, 0x72))
        {
            return FileFormat.Rar;
        }

        // executables / data
        if (Starts(h, 0x7F, 0x45, 0x4C, 0x46))
        {
            return FileFormat.Elf;
        }

        if (Starts(h, 0x4D, 0x5A))
        {
            return FileFormat.Pe;
        }

        if (Starts(h, 0xFE, 0xED, 0xFA, 0xCE) || Starts(h, 0xFE, 0xED, 0xFA, 0xCF) || Starts(h, 0xCF, 0xFA, 0xED, 0xFE))
        {
            return FileFormat.MachO;
        }

        if (Starts(h, 0x00, 0x61, 0x73, 0x6D))
        {
            return FileFormat.Wasm;
        }

        if (Starts(h, 0xCA, 0xFE, 0xBA, 0xBE))
        {
            return FileFormat.Class;
        }

        if (Ascii(h, "SQLite format 3"))
        {
            return FileFormat.Sqlite;
        }

        if (Ascii(h, "{\\rtf"))
        {
            return FileFormat.Rtf;
        }

        if (Ascii(h, "%PDF"))
        {
            return FileFormat.Pdf;
        }

        // text-ish (loose)
        ReadOnlySpan<byte> t = Trim(h);
        if (Ascii(t, "<?xml") || Ascii(t, "<svg"))
        {
            return Ascii(t, "<svg") ? FileFormat.Svg : FileFormat.Xml;
        }

        if (t.Length > 0 && (t[0] == (byte)'{' || t[0] == (byte)'['))
        {
            return FileFormat.Json;
        }

        return FileFormat.Unknown;
    }

    /// <summary>
    /// Detect a format by reading the first bytes of a file on disk.
    /// </summary>
    public static FileFormat DetectFile(string path)
    {
        using var fs = File.OpenRead(path);
        Span<byte> buf = stackalloc byte[64];
        int n = fs.Read(buf);
        return Detect(buf[..n]);
    }

    /// <summary>
    /// The MIME type for a format.
    /// </summary>
    public static string Mime(FileFormat f) => f switch
    {
        FileFormat.Png => "image/png",
        FileFormat.Jpeg => "image/jpeg",
        FileFormat.Gif => "image/gif",
        FileFormat.Bmp => "image/bmp",
        FileFormat.WebP => "image/webp",
        FileFormat.Tiff => "image/tiff",
        FileFormat.Ico => "image/x-icon",
        FileFormat.Svg => "image/svg+xml",
        FileFormat.Pdf => "application/pdf",
        FileFormat.Zip => "application/zip",
        FileFormat.Gzip => "application/gzip",
        FileFormat.Bzip2 => "application/x-bzip2",
        FileFormat.Xz => "application/x-xz",
        FileFormat.SevenZip => "application/x-7z-compressed",
        FileFormat.Rar => "application/vnd.rar",
        FileFormat.Tar => "application/x-tar",
        FileFormat.Zstd => "application/zstd",
        FileFormat.Mp3 => "audio/mpeg",
        FileFormat.Wav => "audio/wav",
        FileFormat.Flac => "audio/flac",
        FileFormat.Ogg => "audio/ogg",
        FileFormat.Mp4 => "video/mp4",
        FileFormat.Mkv => "video/x-matroska",
        FileFormat.Avi => "video/x-msvideo",
        FileFormat.Webm => "video/webm",
        FileFormat.Elf => "application/x-elf",
        FileFormat.Pe => "application/vnd.microsoft.portable-executable",
        FileFormat.MachO => "application/x-mach-binary",
        FileFormat.Wasm => "application/wasm",
        FileFormat.Class => "application/java-vm",
        FileFormat.Sqlite => "application/vnd.sqlite3",
        FileFormat.Rtf => "application/rtf",
        FileFormat.Xml => "application/xml",
        FileFormat.Json => "application/json",
        _ => "application/octet-stream",
    };

    /// <summary>
    /// A typical extension (no dot) for a format.
    /// </summary>
    public static string Extension(FileFormat f) => f switch
    {
        FileFormat.Png => "png",
        FileFormat.Jpeg => "jpg",
        FileFormat.Gif => "gif",
        FileFormat.Bmp => "bmp",
        FileFormat.WebP => "webp",
        FileFormat.Tiff => "tif",
        FileFormat.Ico => "ico",
        FileFormat.Svg => "svg",
        FileFormat.Pdf => "pdf",
        FileFormat.Zip => "zip",
        FileFormat.Gzip => "gz",
        FileFormat.Bzip2 => "bz2",
        FileFormat.Xz => "xz",
        FileFormat.SevenZip => "7z",
        FileFormat.Rar => "rar",
        FileFormat.Tar => "tar",
        FileFormat.Zstd => "zst",
        FileFormat.Mp3 => "mp3",
        FileFormat.Wav => "wav",
        FileFormat.Flac => "flac",
        FileFormat.Ogg => "ogg",
        FileFormat.Mp4 => "mp4",
        FileFormat.Mkv => "mkv",
        FileFormat.Avi => "avi",
        FileFormat.Webm => "webm",
        FileFormat.Elf => "elf",
        FileFormat.Pe => "exe",
        FileFormat.MachO => "macho",
        FileFormat.Wasm => "wasm",
        FileFormat.Class => "class",
        FileFormat.Sqlite => "sqlite",
        FileFormat.Rtf => "rtf",
        FileFormat.Xml => "xml",
        FileFormat.Json => "json",
        _ => "bin",
    };

    // ───────────────────────────── helpers ─────────────────────────────
    private static bool Starts(ReadOnlySpan<byte> h, params byte[] sig)
    {
        if (h.Length < sig.Length)
        {
            return false;
        }

        for (int i = 0; i < sig.Length; i++)
        {
            if (h[i] != sig[i])
            {
                return false;
            }
        }

        return true;
    }

    private static bool Ascii(ReadOnlySpan<byte> h, string sig)
    {
        if (h.Length < sig.Length)
        {
            return false;
        }

        for (int i = 0; i < sig.Length; i++)
        {
            if (h[i] != (byte)sig[i])
            {
                return false;
            }
        }

        return true;
    }

    private static ReadOnlySpan<byte> Trim(ReadOnlySpan<byte> h)
    {
        int i = 0;
        while (i < h.Length
            && (h[i] == (byte)' '
                || h[i] == (byte)'\t'
                || h[i] == (byte)'\r'
                || h[i] == (byte)'\n'
                || h[i] == 0xEF
                || h[i] == 0xBB
                || h[i] == 0xBF))
        {
            i++;
        }

        return h[i..];
    }
}
