using System.Globalization;
using System.Text;

namespace XUI.MediaMetadata;

/// <summary>
/// EXIF/TIFF parser: walks IFD0, ExifIFD, GPSIFD and IFD1 with endianness and
/// Update-Sequence safety, formatting common tags (including GPS decimal degrees).
/// Used for JPEG APP1 segments and standalone TIFF files.
/// </summary>
public static class ExifParser
{
    private static readonly Dictionary<ushort, string> Ifd0Names = new()
    {
        [0x0100] = "Image Width",
        [0x0101] = "Image Height",
        [0x0102] = "Bits Per Sample",
        [0x0103] = "Compression",
        [0x0106] = "Photometric Interpretation",
        [0x010E] = "Image Description",
        [0x010F] = "Make",
        [0x0110] = "Model",
        [0x0112] = "Orientation",
        [0x0115] = "Samples Per Pixel",
        [0x011A] = "X Resolution",
        [0x011B] = "Y Resolution",
        [0x011C] = "Planar Configuration",
        [0x0128] = "Resolution Unit",
        [0x012D] = "Transfer Function",
        [0x0131] = "Software",
        [0x0132] = "Date/Time",
        [0x013B] = "Artist",
        [0x013E] = "White Point",
        [0x013F] = "Primary Chromaticities",
        [0x0211] = "YCbCr Coefficients",
        [0x0212] = "YCbCr Sub-Sampling",
        [0x0213] = "YCbCr Positioning",
        [0x0214] = "Reference Black/White",
        [0x8298] = "Copyright",
        [0x8769] = "Exif Offset",
        [0x8825] = "GPS Offset",
    };

    private static readonly Dictionary<ushort, string> ExifNames = new()
    {
        [0x829A] = "Exposure Time",
        [0x829D] = "F Number",
        [0x8822] = "Exposure Program",
        [0x8824] = "Spectral Sensitivity",
        [0x8827] = "ISO Speed",
        [0x8830] = "Sensitivity Type",
        [0x9000] = "Exif Version",
        [0x9003] = "Date/Time Original",
        [0x9004] = "Date/Time Digitized",
        [0x9101] = "Components Configuration",
        [0x9102] = "Compressed Bits Per Pixel",
        [0x9201] = "Shutter Speed",
        [0x9202] = "Aperture",
        [0x9203] = "Brightness",
        [0x9204] = "Exposure Bias",
        [0x9205] = "Max Aperture",
        [0x9206] = "Subject Distance",
        [0x9207] = "Metering Mode",
        [0x9208] = "Light Source",
        [0x9209] = "Flash",
        [0x920A] = "Focal Length",
        [0x9214] = "Subject Area",
        [0x9286] = "User Comment",
        [0x9290] = "SubSec Time",
        [0x9291] = "SubSec Time Original",
        [0x9292] = "SubSec Time Digitized",
        [0xA000] = "Pixel X Dimension",
        [0xA001] = "Pixel Y Dimension",
        [0xA002] = "Related Sound File",
        [0xA004] = "Related Image Width",
        [0xA005] = "Interoperability Offset",
        [0xA20B] = "Flash Energy",
        [0xA20E] = "Focal Plane X Resolution",
        [0xA20F] = "Focal Plane Y Resolution",
        [0xA210] = "Focal Plane Resolution Unit",
        [0xA214] = "Exposure Index",
        [0xA405] = "Focal Length (35mm)",
        [0xA406] = "Scene Capture Type",
        [0xA407] = "Gain Control",
        [0xA408] = "Contrast",
        [0xA409] = "Saturation",
        [0xA40A] = "Sharpness",
        [0xA40C] = "Subject Distance Range",
        [0xA420] = "Image Unique ID",
        [0xA430] = "Camera Owner Name",
        [0xA431] = "Body Serial Number",
        [0xA432] = "Lens Specification",
        [0xA433] = "Lens Make",
        [0xA434] = "Lens Model",
        [0xA435] = "Lens Serial Number",
    };

    private static readonly Dictionary<ushort, string> GpsNames = new()
    {
        [0x0000] = "GPS Version ID",
        [0x0001] = "GPS Latitude Ref",
        [0x0002] = "GPS Latitude",
        [0x0003] = "GPS Longitude Ref",
        [0x0004] = "GPS Longitude",
        [0x0005] = "GPS Altitude Ref",
        [0x0006] = "GPS Altitude",
        [0x0007] = "GPS Time Stamp",
        [0x0008] = "GPS Satellites",
        [0x0009] = "GPS Status",
        [0x000A] = "GPS Measure Mode",
        [0x000B] = "GPS DOP",
        [0x000C] = "GPS Speed Ref",
        [0x000D] = "GPS Speed",
        [0x000E] = "GPS Track Ref",
        [0x000F] = "GPS Track",
        [0x0010] = "GPS Img Direction Ref",
        [0x0011] = "GPS Img Direction",
        [0x0012] = "GPS Map Datum",
        [0x0013] = "GPS Dest Latitude Ref",
        [0x0014] = "GPS Dest Latitude",
        [0x0015] = "GPS Dest Longitude Ref",
        [0x0016] = "GPS Dest Longitude",
        [0x001F] = "GPS Processing Method",
        [0x0020] = "GPS Area Information",
        [0x0021] = "GPS Date Stamp",
        [0x0022] = "GPS Differential",
        [0x0023] = "GPS H Positioning Error",
    };

    private static readonly HashSet<ushort> SkipTags = [0x0111, 0x0116, 0x0117, 0x0144, 0x0145, 0x0201, 0x0202, 0x927C, 0x0102];

    private static readonly string[] Orientations =
    [
        "Unknown", "Horizontal (normal)", "Mirrored horizontal", "Rotated 180°",
        "Mirrored vertical", "Mirrored horizontal then rotated 90° CW",
        "Rotated 90° CW", "Mirrored horizontal then rotated 90° CCW", "Rotated 90° CCW",
    ];

    /// <summary>
    /// Parses EXIF from JPEG bytes (locates the APP1 "Exif\0\0" segment). Returns JPEG dimension tags too.
    /// </summary>
    public static List<MediaTag> ParseJpeg(ReadOnlySpan<byte> data)
    {
        var tags = new List<MediaTag>();
        if (data.Length < 4 || data[0] != 0xFF || data[1] != 0xD8)
        {
            return tags;
        }

        int pos = 2;
        while (pos + 4 <= data.Length)
        {
            if (data[pos] != 0xFF)
            {
                break;
            }

            byte marker = data[pos + 1];
            if (marker == 0xD9 || marker == 0xDA)
            {
                break; // EOI / SOS
            }

            if (marker >= 0xD0 && marker <= 0xD9)
            {
                pos += 2;
                continue;
            }

            int segLen = (data[pos + 2] << 8) | data[pos + 3];
            if (segLen < 2 || pos + 2 + segLen > data.Length)
            {
                break;
            }

            if (marker == 0xE1 && segLen > 8 &&
                data[pos + 4] == (byte)'E' && data[pos + 5] == (byte)'x' &&
                data[pos + 6] == (byte)'i' && data[pos + 7] == (byte)'f')
            {
                ParseTiffInto(data[(pos + 10)..], tags);
            }
            else if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
            {
                // SOFn: precision(1) height(2) width(2)
                if (segLen >= 7)
                {
                    int h = (data[pos + 5] << 8) | data[pos + 6];
                    int w = (data[pos + 7] << 8) | data[pos + 8];
                    tags.Add(new MediaTag("Image", "Width", w.ToString()));
                    tags.Add(new MediaTag("Image", "Height", h.ToString()));
                }
            }

            pos += 2 + segLen;
        }

        return tags;
    }

    /// <summary>
    /// Parses a bare TIFF stream (also the TIFF payload inside JPEG APP1).
    /// </summary>
    public static List<MediaTag> ParseTiff(ReadOnlySpan<byte> tiff)
    {
        var tags = new List<MediaTag>();
        ParseTiffInto(tiff, tags);
        return tags;
    }

    private static void ParseTiffInto(ReadOnlySpan<byte> tiff, List<MediaTag> tags)
    {
        try
        {
            if (tiff.Length < 8)
            {
                return;
            }

            bool little;
            if (tiff[0] == (byte)'I' && tiff[1] == (byte)'I')
            {
                little = true;
            }
            else if (tiff[0] == (byte)'M' && tiff[1] == (byte)'M')
            {
                little = false;
            }
            else
            {
                return;
            }

            if (U16(tiff, 2, little) != 42)
            {
                return;
            }

            uint ifd0Off = U32(tiff, 4, little);
            if (ifd0Off == 0 || ifd0Off >= tiff.Length)
            {
                return;
            }

            uint nextIfd = WalkIfd(tiff, ifd0Off, little, "EXIF", Ifd0Names, tags, isIfd0: true);
            if (nextIfd != 0 && nextIfd < (uint)tiff.Length)
            {
                WalkIfd(tiff, nextIfd, little, "EXIF", Ifd0Names, tags, isIfd0: false);
            }
        }
        catch (Exception ex) when (ex is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            // Corrupt/truncated EXIF: keep whatever was collected.
        }
    }

    private static uint WalkIfd(ReadOnlySpan<byte> tiff, uint offset, bool little,
        string group, Dictionary<ushort, string> names, List<MediaTag> tags, bool isIfd0)
    {
        if (offset + 2 > (uint)tiff.Length)
        {
            return 0;
        }

        int count = U16(tiff, (int)offset, little);
        uint next = 0;
        if (offset + 2 + (uint)count * 12 + 4 <= (uint)tiff.Length)
        {
            next = U32(tiff, (int)(offset + 2 + (uint)count * 12), little);
        }

        double? gpsLat = null;
        double? gpsLon = null;
        string? gpsLatRef = null;
        string? gpsLonRef = null;

        for (int i = 0; i < count; i++)
        {
            int e = (int)offset + 2 + i * 12;
            if (e + 12 > tiff.Length)
            {
                break;
            }

            ushort tag = U16(tiff, e, little);
            ushort type = U16(tiff, e + 2, little);
            uint comp = U32(tiff, e + 4, little);
            if (SkipTags.Contains(tag))
            {
                continue;
            }

            if (isIfd0 && tag == 0x8769) // ExifIFD pointer
            {
                uint exifOff = U32(tiff, e + 8, little);
                if (exifOff != 0 && exifOff < (uint)tiff.Length)
                {
                    WalkIfd(tiff, exifOff, little, "EXIF", ExifNames, tags, isIfd0: false);
                }

                continue;
            }

            if (isIfd0 && tag == 0x8825) // GPSIFD pointer
            {
                uint gpsOff = U32(tiff, e + 8, little);
                if (gpsOff != 0 && gpsOff < (uint)tiff.Length)
                {
                    var before = tags.Count;
                    WalkIfd(tiff, gpsOff, little, "GPS", GpsNames, tags, isIfd0: false);
                    // Extract raw DMS values for decimal conversion below.
                    ReadGpsDecimals(tiff, gpsOff, little, out gpsLat, out gpsLon, out gpsLatRef, out gpsLonRef);
                    _ = before;
                }

                continue;
            }

            string name = names.TryGetValue(tag, out var n) ? n : $"Tag 0x{tag:X4}";
            string? value = FormatValue(tiff, e, type, comp, little, tag);
            if (value != null)
            {
                tags.Add(new MediaTag(group, name, value));
            }
        }

        if (gpsLat != null && gpsLon != null)
        {
            double lat = gpsLat.Value * (gpsLatRef == "S" ? -1 : 1);
            double lon = gpsLon.Value * (gpsLonRef == "W" ? -1 : 1);
            tags.Add(new MediaTag("GPS", "Latitude (decimal)",
                lat.ToString("F6", CultureInfo.InvariantCulture)));
            tags.Add(new MediaTag("GPS", "Longitude (decimal)",
                lon.ToString("F6", CultureInfo.InvariantCulture)));
        }

        return next;
    }

    private static void ReadGpsDecimals(ReadOnlySpan<byte> tiff, uint offset, bool little,
        out double? lat, out double? lon, out string? latRef, out string? lonRef)
    {
        lat = lon = null;
        latRef = lonRef = null;
        int count = U16(tiff, (int)offset, little);
        for (int i = 0; i < count; i++)
        {
            int e = (int)offset + 2 + i * 12;
            if (e + 12 > tiff.Length)
            {
                break;
            }

            ushort tag = U16(tiff, e, little);
            ushort type = U16(tiff, e + 2, little);
            uint comp = U32(tiff, e + 4, little);
            int valuePos = ValuePosition(tiff, e, type, comp, little);
            if (valuePos < 0)
            {
                continue;
            }

            switch (tag)
            {
                case 0x0001:
                    latRef = Encoding.ASCII.GetString(tiff.Slice(valuePos, 2)).TrimEnd('\0');
                    break;
                case 0x0003:
                    lonRef = Encoding.ASCII.GetString(tiff.Slice(valuePos, 2)).TrimEnd('\0');
                    break;
                case 0x0002:
                    lat = ReadDms(tiff, valuePos, little);
                    break;
                case 0x0004:
                    lon = ReadDms(tiff, valuePos, little);
                    break;
            }
        }
    }

    private static double? ReadDms(ReadOnlySpan<byte> tiff, int pos, bool little)
    {
        if (pos + 24 > tiff.Length)
        {
            return null;
        }

        double d = Rational(tiff, pos, little);
        double m = Rational(tiff, pos + 8, little);
        double s = Rational(tiff, pos + 16, little);
        return d + m / 60.0 + s / 3600.0;
    }

    private static int TypeSize(ushort type) => type switch
    {
        1 or 2 or 6 or 7 => 1,
        3 or 8 => 2,
        4 or 9 or 11 => 4,
        5 or 10 or 12 => 8,
        _ => 0,
    };

    private static int ValuePosition(ReadOnlySpan<byte> tiff, int entryPos, ushort type, uint comp, bool little)
    {
        long total = (long)TypeSize(type) * comp;
        if (total <= 4)
        {
            return entryPos + 8;
        }

        uint off = U32(tiff, entryPos + 8, little);
        return off < (uint)tiff.Length ? (int)off : -1;
    }

    private static string? FormatValue(ReadOnlySpan<byte> tiff, int e, ushort type, uint comp, bool little, ushort tag)
    {
        int pos = ValuePosition(tiff, e, type, comp, little);
        if (pos < 0)
        {
            return null;
        }

        try
        {
            switch (type)
            {
                case 2: // ASCII
                    {
                        int len = (int)Math.Min(comp, tiff.Length - pos);
                        return Encoding.ASCII.GetString(tiff.Slice(pos, len)).TrimEnd('\0').Trim();
                    }

                case 3: // SHORT
                    {
                        var vals = new List<string>();
                        for (int i = 0; i < comp && pos + i * 2 + 2 <= tiff.Length; i++)
                        {
                            vals.Add(U16(tiff, pos + i * 2, little).ToString());
                        }

                        if (tag == 0x0112 && vals.Count == 1 && int.TryParse(vals[0], out int o) &&
                            o >= 0 && o < Orientations.Length)
                        {
                            return Orientations[o];
                        }

                        return string.Join(", ", vals);
                    }

                case 4: // LONG
                case 9: // SLONG
                    {
                        var vals = new List<string>();
                        for (int i = 0; i < comp && pos + i * 4 + 4 <= tiff.Length; i++)
                        {
                            vals.Add(type == 4
                                ? U32(tiff, pos + i * 4, little).ToString()
                                : ((int)U32(tiff, pos + i * 4, little)).ToString());
                        }

                        return string.Join(", ", vals);
                    }

                case 5: // RATIONAL
                case 10: // SRATIONAL
                    {
                        var vals = new List<string>();
                        for (int i = 0; i < comp && pos + i * 8 + 8 <= tiff.Length; i++)
                        {
                            long num = type == 5
                                ? U32(tiff, pos + i * 8, little)
                                : (int)U32(tiff, pos + i * 8, little);
                            long den = type == 5
                                ? U32(tiff, pos + i * 8 + 4, little)
                                : (int)U32(tiff, pos + i * 8 + 4, little);
                            if (den == 0)
                            {
                                vals.Add("0");
                                continue;
                            }

                            double v = (double)num / den;
                            string dec = v.ToString("0.####", CultureInfo.InvariantCulture);
                            vals.Add(den == 1 ? dec : $"{dec} ({num}/{den})");
                        }

                        if (tag is 0x0002 or 0x0004 && vals.Count == 1)
                        {
                            double? dms = ReadDms(tiff, pos, little);
                            if (dms != null)
                            {
                                return dms.Value.ToString("F6", CultureInfo.InvariantCulture) + "°";
                            }
                        }

                        return string.Join(", ", vals);
                    }

                case 1: // BYTE
                case 6: // SBYTE
                case 7: // UNDEFINED
                    {
                        if (tag == 0x9286)
                        {
                            return DecodeUserComment(tiff.Slice(pos, (int)Math.Min(comp, tiff.Length - pos)));
                        }

                        if (comp <= 4)
                        {
                            var vals = new List<string>();
                            for (int i = 0; i < comp && pos + i < tiff.Length; i++)
                            {
                                vals.Add(tiff[pos + i].ToString());
                            }

                            return string.Join(", ", vals);
                        }

                        return null; // skip large binary blobs
                    }

                case 8: // SSHORT
                    {
                        var vals = new List<string>();
                        for (int i = 0; i < comp && pos + i * 2 + 2 <= tiff.Length; i++)
                        {
                            vals.Add(((short)U16(tiff, pos + i * 2, little)).ToString());
                        }

                        return string.Join(", ", vals);
                    }

                case 11: // FLOAT
                case 12: // DOUBLE
                    return null;
                default:
                    return null;
            }
        }
        catch (Exception ex) when (ex is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static string DecodeUserComment(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 8)
        {
            string prefix = Encoding.ASCII.GetString(bytes[..8]);
            ReadOnlySpan<byte> rest = bytes[8..];
            if (prefix.StartsWith("UNICODE", StringComparison.Ordinal))
            {
                return Encoding.Unicode.GetString(rest).TrimEnd('\0').Trim();
            }

            if (prefix.StartsWith("ASCII", StringComparison.Ordinal))
            {
                return Encoding.ASCII.GetString(rest).TrimEnd('\0').Trim();
            }
        }

        return Encoding.UTF8.GetString(bytes).TrimEnd('\0').Trim();
    }

    private static double Rational(ReadOnlySpan<byte> data, int pos, bool little)
    {
        long num = U32(data, pos, little);
        long den = U32(data, pos + 4, little);
        return den == 0 ? 0 : (double)num / den;
    }

    private static ushort U16(ReadOnlySpan<byte> d, int pos, bool little) =>
        little ? BitConverter.ToUInt16(d.Slice(pos)) : (ushort)((d[pos] << 8) | d[pos + 1]);

    private static uint U32(ReadOnlySpan<byte> d, int pos, bool little) =>
        little ? BitConverter.ToUInt32(d.Slice(pos)) : (uint)((d[pos] << 24) | (d[pos + 1] << 16) | (d[pos + 2] << 8) | d[pos + 3]);
}
