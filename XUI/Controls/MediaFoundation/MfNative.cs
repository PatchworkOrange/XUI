using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

#nullable enable

namespace XUI.Controls.MediaFoundation
{
    /// <summary>
    /// Provides Media Foundation entry points, format identifiers and attribute keys for the player.
    /// </summary>
    public static partial class MfNative
    {
        #region Constants

        public const uint MF_VERSION = 0x00020070;
        public const uint FirstAudioStream = 0xFFFFFFFD;
        public const uint FirstVideoStream = 0xFFFFFFFC;
        public const uint ReaderError = 0x00000001;
        public const uint ReaderEndOfStream = 0x00000002;

        #endregion Constants

        #region Media Types and Formats

        // MFMediaType_Audio and MFMediaType_Video (mfapi.h).
        public static readonly Guid MediaTypeAudio = new("73647561-0000-0010-8000-00AA00389B71");
        public static readonly Guid MediaTypeVideo = new("73646976-0000-0010-8000-00AA00389B71");

        /// <summary>
        /// The WAVE_FORMAT_PCM (1) media subtype GUID.
        /// </summary>
        public static readonly Guid AudioFormatPcm = new("00000001-0000-0010-8000-00AA00389B71");

        // MFVideoFormat_RGB32 and MFVideoFormat_RGB24 use D3D format values 22 and 21.
        public static readonly Guid VideoFormatRgb32 = new("00000016-0000-0010-8000-00AA00389B71");
        public static readonly Guid VideoFormatRgb24 = new("00000015-0000-0010-8000-00AA00389B71");

        #endregion Media Types and Formats

        #region Media Type Attributes

        // MF_MT_* attribute keys (mfapi.h).
        public static readonly Guid MtMajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        public static readonly Guid MtSubtype = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");

        public static readonly Guid MtAudioSamplesPerSec = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        public static readonly Guid MtAudioNumChannels = new("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        public static readonly Guid MtAudioBitsPerSample = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        public static readonly Guid MtAudioAvgBytesPerSec = new("1aab75c8-cfef-451c-ab95-ac034b8e1731");
        public static readonly Guid MtAudioBlockAlignment = new("322de230-9eeb-43bd-ab7a-ff412251541d");

        public static readonly Guid MtFrameSize = new("1652c33d-d6b2-4012-b834-72030849a37d");
        public static readonly Guid MtDefaultStride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");

        #endregion Media Type Attributes

        #region Device and COM Identifiers

        // Video capture uses SOURCE_TYPE as the key and VIDCAP_GUID as its value (mfidl.h).
        public static readonly Guid DevSourceTypeKey = new("c60ac5fe-252a-478f-a0ef-bc8fa5f7cad3");
        public static readonly Guid DevSourceVidcapGuid = new("8ac3587a-4ae7-42d8-99e0-0a6013eef90f");
        public static readonly Guid DevAttrFriendlyName = new("60d0e559-52f8-4fa2-bbce-acdb34a8ec01");

        // Device enumerator CLSID (mmdeviceapi.h) and COM interface IDs.
        public static readonly Guid ClsidMmDeviceEnumerator = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
        public static readonly Guid IidAudioClient = new("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
        public static readonly Guid IidAudioRenderClient = new("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");
        public static readonly Guid IidAudioCaptureClient = new("C8ADBD64-E71E-48A0-A4DE-185C395CD317");
        public static readonly Guid IidUnknown = new("00000000-0000-0000-C000-000000000046");

        #endregion Device and COM Identifiers

        #region Startup

        private static readonly object StartupLock = new();
        private static volatile bool _started;

        public static void EnsureStarted()
        {
            if (_started)
            {
                return;
            }

            lock (StartupLock)
            {
                if (!_started)
                {
                    Marshal.ThrowExceptionForHR(MFStartup(MF_VERSION, 0));
                    _started = true;
                }
            }
        }

        #endregion Startup

        #region Source Readers

        public static IMFSourceReader CreateSourceReader(string path)
        {
            EnsureStarted();

            int hr = MFCreateSourceReaderFromURL(
                path,
                nint.Zero,
                out var reader);

            if (hr != 0 || reader == null)
            {
                Marshal.ThrowExceptionForHR(
                    hr == 0 ? unchecked((int)0x80004005) : hr);
            }

            return reader!;
        }

        public static IMFSourceReader CreateSourceReaderFromMediaSource(nint mediaSourcePtr)
        {
            EnsureStarted();

            int hr = MFCreateSourceReaderFromMediaSource(
                mediaSourcePtr,
                nint.Zero,
                out var reader);

            if (hr != 0 || reader == null)
            {
                Marshal.ThrowExceptionForHR(
                    hr == 0 ? unchecked((int)0x80004005) : hr);
            }

            return reader!;
        }

        #endregion Source Readers

        #region Media Types and Attributes

        public static IMFMediaType CreateMediaType()
        {
            EnsureStarted();

            int hr = MFCreateMediaType(out var mediaType);

            if (hr != 0 || mediaType == null)
            {
                Marshal.ThrowExceptionForHR(
                    hr == 0 ? unchecked((int)0x80004005) : hr);
            }

            return mediaType!;
        }

        public static IMFAttributes CreateAttributes(uint count = 1)
        {
            EnsureStarted();

            int hr = MFCreateAttributes(out var attributes, count);

            if (hr != 0 || attributes == null)
            {
                Marshal.ThrowExceptionForHR(
                    hr == 0 ? unchecked((int)0x80004005) : hr);
            }

            return attributes!;
        }

        /// <summary>
        /// Reads a string attribute and frees the buffer allocated by Media Foundation.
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

        #endregion Media Types and Attributes

        #region Video Capture

        /// <summary>
        /// Enumerates video capture devices. The caller must release each returned IMFActivate.
        /// </summary>
        public static List<IMFActivate> EnumVideoDevices()
        {
            EnsureStarted();

            var attributes = CreateAttributes(1);
            nint arrayPtr = 0;
            uint count = 0;
            var result = new List<IMFActivate>();

            try
            {
                Guid key = DevSourceTypeKey;
                attributes.SetGUID(ref key, DevSourceVidcapGuid);
                Marshal.ThrowExceptionForHR(MFEnumDeviceSources(attributes, out arrayPtr, out count));

                if (arrayPtr == 0)
                {
                    if (count != 0)
                    {
                        throw new COMException("Media Foundation returned an invalid device list.");
                    }

                    return result;
                }

                for (uint i = 0; i < count; i++)
                {
                    nint ptr = Marshal.ReadIntPtr(arrayPtr, checked((int)i * nint.Size));
                    if (ptr != 0 && Marshal.GetObjectForIUnknown(ptr) is IMFActivate activate)
                    {
                        result.Add(activate);
                    }
                }

                return result;
            }
            finally
            {
                // The array owns one native reference per entry, separate from the managed wrappers.
                if (arrayPtr != 0)
                {
                    for (uint i = 0; i < count; i++)
                    {
                        nint ptr = Marshal.ReadIntPtr(arrayPtr, checked((int)i * nint.Size));
                        if (ptr != 0)
                        {
                            Marshal.Release(ptr);
                        }
                    }

                    Marshal.FreeCoTaskMem(arrayPtr);
                }

                ReleaseCom(attributes);
            }
        }

        #endregion Video Capture

        #region Native Methods

        [LibraryImport("mfplat.dll")]
        private static partial int MFStartup(uint version, uint flags);

        [LibraryImport("mfplat.dll")]
        private static partial int MFShutdown();

        [LibraryImport("mfplat.dll")]
        private static partial int MFCreateMediaType(
            [MarshalUsing(typeof(ComMarshaller<IMFMediaType>))]
            out IMFMediaType? mediaType);

        [LibraryImport("mfplat.dll")]
        private static partial int MFCreateAttributes(
            [MarshalUsing(typeof(ComMarshaller<IMFAttributes>))]
            out IMFAttributes? attributes,
            uint count);

        [LibraryImport("mfreadwrite.dll", StringMarshalling = StringMarshalling.Utf16)]
        private static partial int MFCreateSourceReaderFromURL(
            string url,
            nint attributes,
            [MarshalUsing(typeof(ComMarshaller<IMFSourceReader>))]
            out IMFSourceReader? reader);

        [LibraryImport("mfreadwrite.dll")]
        private static partial int MFCreateSourceReaderFromMediaSource(
            nint mediaSource,
            nint attributes,
            [MarshalUsing(typeof(ComMarshaller<IMFSourceReader>))]
            out IMFSourceReader? reader);

        // MFEnumDeviceSources is exported by mf.dll and forwarded to MFCORE.
        [LibraryImport("mf.dll")]
        private static partial int MFEnumDeviceSources(
            [MarshalUsing(typeof(ComMarshaller<IMFAttributes>))]
            IMFAttributes attributes,
            out nint devices,
            out uint count);

        #endregion Native Methods

        #region COM Interop

        // Keep the existing COM interfaces while LibraryImport passes native pointers.
        [CustomMarshaller(
            typeof(CustomMarshallerAttribute.GenericPlaceholder),
            MarshalMode.Default,
            typeof(ComMarshaller<>))]
        private static class ComMarshaller<T> where T : class
        {
            public static nint ConvertToUnmanaged(T? value)
            {
                return value is null
                    ? nint.Zero
                    : Marshal.GetComInterfaceForObject<T, T>(value);
            }

            public static T? ConvertToManaged(nint ptr)
            {
                return ptr == nint.Zero
                    ? null
                    : (T)Marshal.GetObjectForIUnknown(ptr);
            }

            // Release only the native reference passed across this call.
            public static void Free(nint ptr)
            {
                if (ptr != nint.Zero)
                {
                    Marshal.Release(ptr);
                }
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

        #endregion COM Interop
    }
}
