namespace XUI.Files;

/// <summary>
/// Known file formats recognised by <see cref="XFileType"/>.
/// </summary>
public enum FileFormat
{
    Unknown,
    // images
    Png,
    Jpeg,
    Gif,
    Bmp,
    WebP,
    Tiff,
    Ico,
    Svg,
    // documents / archives
    Pdf,
    Zip,
    Gzip,
    Bzip2,
    Xz,
    SevenZip,
    Rar,
    Tar,
    Zstd,
    // audio / video
    Mp3,
    Wav,
    Flac,
    Ogg,
    Mp4,
    Mkv,
    Avi,
    Webm,
    // executables / data
    Elf,
    Pe,
    MachO,
    Wasm,
    Class,
    Sqlite,
    Rtf,
    // text-ish
    Xml,
    Json,
    Utf8Bom,
    Utf16,
}
