using System.Runtime.InteropServices;

namespace XUI.Controls;

/// <summary>
/// Hosts the Windows Media Player ActiveX control (wmplayer.ocx) for
/// XVideoPlayer: WMP's own playback pipeline (formats/codecs it supports —
/// MP4, MP3, WMV, AVI, MOV… broader with a codec pack) under our themed
/// transport bar. <see cref="Ocx"/> is the late-bound automation object.
/// </summary>
[ComVisible(true)]
public sealed class WmpHost : AxHost
{
    private const string WmpClsid = "6BF52A52-394A-4867-BD76-80A3F0F1B81B";

    public WmpHost() : base(WmpClsid)
    {
    }

    /// <summary>
    /// The automation object (dynamic WMP API), or null when the OCX is unavailable.
    /// </summary>
    public dynamic? Ocx
    {
        get
        {
            try
            {
                return GetOcx();
            }
            catch
            {
                return null;
            }
        }
    }
}
