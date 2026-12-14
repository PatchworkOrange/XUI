using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// Media Foundation entry points (mfplat.dll) plus the format GUIDs/keys the player uses (verified in SDK headers).
/// </summary>
public static class MfNative
{
    public const uint MF_VERSION = 0x00020070;
    public const uint FirstAudioStream = 0xFFFFFFFC;
    public const uint ReaderEndOfStream = 0x00000001;

    // MFMediaType_Audio / MFMediaType_Video (mfapi.h DEFINE_GUIDs).
    public static readonly Guid MediaTypeAudio = new("73647561-0000-0010-8000-00AA00389B71");

    public static readonly Guid MediaTypeVideo = new("73646976-0000-0010-8000-00AA00389B71");

    /// <summary>
    /// MFAudioFormat_PCM: WAVE_FORMAT_PCM (1) as a media subtype GUID.
    /// </summary>
    public static readonly Guid AudioFormatPcm = new("00000001-0000-0010-8000-00AA00389B71");

    // MF_MT_* PROPERTYKEYs (mfapi.h).
    public static readonly Guid MtMajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");

    public static readonly Guid MtSubtype = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    public static readonly Guid MtAudioSamplesPerSec = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    public static readonly Guid MtAudioNumChannels = new("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    public static readonly Guid MtAudioBitsPerSample = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    public static readonly Guid MtAudioAvgBytesPerSec = new("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    public static readonly Guid MtAudioBlockAlignment = new("322de230-9eeb-43bd-ab7a-ff412251541d");

    public static readonly Guid ClsidMmDeviceEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E"); // mmdeviceapi.h DECLSPEC_UUID
    public static readonly Guid IidAudioClient = new("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
    public static readonly Guid IidAudioRenderClient = new("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");
    public static readonly Guid IidAudioCaptureClient = new("C8ADBD64-E71E-48A0-A4DE-185C395CD317");
    public static readonly Guid IidUnknown = new("00000000-0000-0000-C000-000000000046");

    // Device enumeration (mfidl.h EXTERN_GUIDs): key SOURCE_TYPE, value VIDCAP_GUID.
    public static readonly Guid DevSourceTypeKey = new("c60ac5fe-252a-478f-a0ef-bc8fa5f7cad3");

    public static readonly Guid DevSourceVidcapGuid = new("8ac3587a-4ae7-42d8-99e0-0a6013eef90f");
    public static readonly Guid DevAttrFriendlyName = new("60d0e559-52f8-4fa2-bbce-acdb34a8ec01");

    // Video format keys (mfapi.h comments) + MFVideoFormat_RGB32 (D3DFMT_X8R8G8B8 = 22).
    public static readonly Guid MtFrameSize = new("1652c33d-d6b2-4012-b834-72030849a37d");

    public static readonly Guid MtDefaultStride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    public static readonly Guid VideoFormatRgb32 = new("00000016-0000-0010-8000-00AA00389B71");
    public static readonly Guid VideoFormatRgb24 = new("00000015-0000-0010-8000-00AA00389B71");

    public const uint FirstVideoStream = 0xFFFFFFFD;

    private static bool _started;

    public static void EnsureStarted()
    {
        if (_started)
        {
            return;
        }

        int hr = MFStartup(MF_VERSION, 0);
        if (hr != 0)
        {
            Marshal.ThrowExceptionForHR(hr);
        }

        _started = true;
    }

    [DllImport("mfplat.dll", PreserveSig = true)]
    private static extern int MFStartup(uint version, uint flags);

    [DllImport("mfplat.dll", PreserveSig = true)]
    private static extern int MFShutdown();

    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, PreserveSig = true)] // MFCreateSourceReaderFromURL lives here, not mfplat
    private static extern int MFCreateSourceReaderFromURL(
        [MarshalAs(UnmanagedType.LPWStr)] string url, nint attributes, out IMFSourceReader? reader);

    [DllImport("mfplat.dll", PreserveSig = true)]
    private static extern int MFCreateMediaType(out IMFMediaType? mediaType);

    public static IMFSourceReader CreateSourceReader(string path)
    {
        EnsureStarted();
        int hr = MFCreateSourceReaderFromURL(path, nint.Zero, out var reader);
        if (hr != 0 || reader == null)
        {
            Marshal.ThrowExceptionForHR(hr == 0 ? unchecked((int)0x80004005) : hr);
        }

        return reader!;
    }

    public static IMFMediaType CreateMediaType()
    {
        EnsureStarted();
        int hr = MFCreateMediaType(out var mediaType);
        if (hr != 0 || mediaType == null)
        {
            Marshal.ThrowExceptionForHR(hr == 0 ? unchecked((int)0x80004005) : hr);
        }

        return mediaType!;
    }

    [DllImport("mfplat.dll", PreserveSig = true)]
    private static extern int MFCreateAttributes(out IMFAttributes? attributes, uint count);

    [DllImport("mf.dll", PreserveSig = true)] // MFEnumDeviceSources lives in mf.dll (forwarded to MFCORE)
    private static extern int MFEnumDeviceSources(IMFAttributes attributes, out nint devices, out uint count);

    [DllImport("mfreadwrite.dll", PreserveSig = true)]
    private static extern int MFCreateSourceReaderFromMediaSource(
        nint mediaSource, nint attributes, out IMFSourceReader? reader);

    public static IMFAttributes CreateAttributes(uint count = 1)
    {
        EnsureStarted();
        int hr = MFCreateAttributes(out var attributes, count);
        if (hr != 0 || attributes == null)
        {
            Marshal.ThrowExceptionForHR(hr == 0 ? unchecked((int)0x80004005) : hr);
        }

        return attributes!;
    }

    /// <summary>
    /// Enumerates video capture devices (webcams); each returned IMFActivate needs releasing by the caller.
    /// </summary>
    public static List<IMFActivate> EnumVideoDevices()
    {
        EnsureStarted();
        var attributes = CreateAttributes(1);
        Guid key = DevSourceTypeKey;
        attributes.SetGUID(ref key, DevSourceVidcapGuid);
        int hr = MFEnumDeviceSources(attributes, out nint arrayPtr, out uint count);
        if (hr != 0 || arrayPtr == 0)
        {
            Marshal.ThrowExceptionForHR(hr);
        }

        var result = new List<IMFActivate>();
        try
        {
            for (uint i = 0; i < count; i++)
            {
                nint ptr = Marshal.ReadIntPtr(arrayPtr, (int)i * nint.Size);
                if (ptr == 0)
                {
                    continue;
                }

                if (Marshal.GetObjectForIUnknown(ptr) is IMFActivate activate)
                {
                    result.Add(activate);
                }
            }
        }
        finally
        {
            Marshal.FreeCoTaskMem(arrayPtr);
            ReleaseCom(attributes);
        }

        return result;
    }

    public static IMFSourceReader CreateSourceReaderFromMediaSource(nint mediaSourcePtr)
    {
        EnsureStarted();
        int hr = MFCreateSourceReaderFromMediaSource(mediaSourcePtr, nint.Zero, out var reader);
        if (hr != 0 || reader == null)
        {
            Marshal.ThrowExceptionForHR(hr == 0 ? unchecked((int)0x80004005) : hr);
        }

        return reader!;
    }

    /// <summary>
    /// Reads an allocated-string attribute (CoTaskMem, freed here) from any IMFAttributes-shaped object.
    /// </summary>
    public static string? GetAllocatedString(IMFActivate activate, Guid key)
    {
        try
        {
            Guid k = key;
            activate.GetAllocatedString(ref k, out nint ptr, out uint _);
            if (ptr == 0)
            {
                return null;
            }

            try
            {
                return Marshal.PtrToStringUni(ptr);
            }
            finally
            {
                Marshal.FreeCoTaskMem(ptr);
            }
        }
        catch
        {
            return null;
        }
    }

    private static void ReleaseCom(object? comObject)
    {
        try
        {
            if (comObject != null && Marshal.IsComObject(comObject))
            {
                Marshal.ReleaseComObject(comObject);
            }
        }
        catch
        {
        }
    }
}
