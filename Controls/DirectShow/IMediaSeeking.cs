using System.Runtime.InteropServices;

namespace XUI.Controls.DirectShow;

/// <summary>
/// IMediaSeeking (strmif.h): time positions are in 100-ns units. Only duration/current/set-position are called.
/// </summary>
[ComImport]
[Guid("36B73880-C2C8-11CF-8B46-00805F6CEF60")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IMediaSeeking
{
    void GetCapabilities(out uint capabilities);
    void CheckCapabilities(ref uint capabilities);
    void IsFormatSupported(ref Guid format, out int supported);
    void QueryPreferredFormat(ref Guid format, out object mediaType);
    void GetTimeFormat(out Guid format);
    void IsUsingTimeFormat(ref Guid format, out int usingFormat);
    void SetTimeFormat(ref Guid format);
    void GetDuration(out long duration);
    void GetStopPosition(out long stop);
    void GetCurrentPosition(out long current);
    void ConvertTimeFormat(out long target, ref long source, ref Guid sourceFormat, long targetFormat);
    void SetPositions(long current, uint currentFlags, long stop, uint stopFlags);
    void GetPositions(out long current, out long stop);
    void GetAvailable(out long available);
    void SetRate(double rate);
    void GetRate(out double rate);
    void GetPreroll(out long preroll);
}
