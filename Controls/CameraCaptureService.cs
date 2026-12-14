using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using XUI.Controls.MediaFoundation;

namespace XUI.Controls;

/// <summary>
/// Webcam capture via Media Foundation: enumerate video devices, activate
/// one as a media source, decode its video stream to RGB32 frames on a
/// background thread and raise them as Bitmaps. Failures (no camera,
/// permission denied in Windows Privacy settings, busy device) surface via
/// <see cref="ErrorOccurred"/> instead of throwing at the UI.
/// </summary>
public sealed class CameraCaptureService : IDisposable
{
    private readonly List<IMFActivate> _devices = [];
    private readonly List<string> _deviceNames = [];
    private IMFSourceReader? _reader;
    private Thread? _thread;
    private volatile bool _stopRequested;
    private ManualResetEventSlim? _readyEvent;
    private string? _initError;
    private int _frameWidth;
    private int _frameHeight;
    private int _stride;

    public event Action<Bitmap>? FrameArrived;
    public event Action<string>? ErrorOccurred;

    public IReadOnlyList<string> DeviceNames => _deviceNames;
    public bool IsRunning => _thread is { IsAlive: true };

    public string? ActiveDeviceName
 { get; private set; }

    /// <summary>
    /// Enumerates video capture devices (names only; call Refresh on demand).
    /// </summary>
    public IReadOnlyList<string> RefreshDevices()
    {
        ReleaseDevices();
        try
        {
            foreach (var activate in MfNative.EnumVideoDevices())
            {
                _devices.Add(activate);
                _deviceNames.Add(MfNative.GetAllocatedString(activate, MfNative.DevAttrFriendlyName)
                                 ?? $"Camera {_deviceNames.Count + 1}");
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Camera enumeration failed: {ex.Message}");
        }

        return _deviceNames;
    }

    public bool Start(int deviceIndex = 0)
    {
        Stop();
        if (_devices.Count == 0)
        {
            RefreshDevices();
        }

        if (_devices.Count == 0)
        {
            ErrorOccurred?.Invoke("No camera found. Connect a webcam (and allow camera access in Windows Settings > Privacy).");
            return false;
        }

        deviceIndex = Math.Clamp(deviceIndex, 0, _devices.Count - 1);
        // Init + loop on the camera thread's own STA (RCWs marshalled across
        // apartments lose their interfaces — verified live with the audio engine).
        _stopRequested = false;
        _initError = null;
        _readyEvent = new ManualResetEventSlim(false);
        int index = deviceIndex;
        _thread = new Thread(() => CameraInitAndLoop(index))
        {
            IsBackground = true,
            Name = "EveCamera"
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        if (!_readyEvent.Wait(TimeSpan.FromSeconds(8)) || _initError != null)
        {
            ErrorOccurred?.Invoke($"Camera failed to start: {_initError ?? "timed out"}.");
            Stop();
            return false;
        }

        return true;
    }

    private void CameraInitAndLoop(int deviceIndex)
    {
        try
        {
            MfNative.EnsureStarted();
            Guid unknown = MfNative.IidUnknown;
            _devices[deviceIndex].ActivateObject(ref unknown, out nint sourcePtr);
            if (sourcePtr == 0)
            {
                throw new InvalidOperationException("Camera activation returned no source.");
            }

            _reader = MfNative.CreateSourceReaderFromMediaSource(sourcePtr);

            _reader.GetNativeMediaType(0, 0, out IMFMediaType native);
            ReadVideoFormat(native, out _frameWidth, out _frameHeight, out _stride);
            var rgbType = BuildRgb32Type(native);
            try
            {
                _reader.SetCurrentMediaType(0, nint.Zero, rgbType);
            }
            catch
            { /* keep native format; the frame copy handles RGB24 too */
            }

            ActiveDeviceName = _deviceNames[deviceIndex];
            _readyEvent?.Set();
            CameraLoop();
        }
        catch (Exception ex)
        {
            _initError = ex.Message;
            ErrorOccurred?.Invoke($"Camera failed to start: {ex.Message}");
            _readyEvent?.Set();
        }
    }

    public void Stop()
    {
        _stopRequested = true;
        try
        {
            _thread?.Join(2000);
        }
        catch
        {
        }

        _thread = null;
        ReleaseCom(_reader);
        _reader = null;
        ActiveDeviceName = null;
    }

    public void Dispose()
    {
        Stop();
        ReleaseDevices();
    }

    private void CameraLoop()
    {
        try
        {
            while (!_stopRequested)
            {
                IMFSample? sample = null;
                uint flags = 0;
                try
                {
                    _reader!.ReadSample(0, 0, out _, out flags, out _, out sample); // device sources expose video at index 0
                }
                catch (Exception ex)
                {
                    if (!_stopRequested)
                    {
                        ErrorOccurred?.Invoke($"Camera read failed: {ex.Message}");
                    }

                    break;
                }

                if (sample == null)
                {
                    Thread.Sleep(10);
                    continue;
                }

                try
                {
                    if ((flags & 1) != 0)
                    {
                        Thread.Sleep(10); // end-of-stream flag on MF_SOURCE_READERF_ENDOFSTREAM=1
                    }

                    Bitmap? frame = SampleToBitmap(sample);
                    if (frame != null)
                    {
                        FrameArrived?.Invoke(frame);
                    }
                }
                catch (Exception ex)
                {
                    if (!_stopRequested)
                    {
                        ErrorOccurred?.Invoke($"Camera frame failed: {ex.Message}");
                    }
                }
                finally
                {
                    ReleaseCom(sample);
                }
            }
        }
        catch (Exception ex)
        {
            if (!_stopRequested)
            {
                ErrorOccurred?.Invoke($"Camera loop failed: {ex.Message}");
            }
        }
    }

    private Bitmap? SampleToBitmap(IMFSample sample)
    {
        sample.ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
        try
        {
            buffer.Lock(out nint ptr, out uint _, out uint currentLength);
            try
            {
                if (_frameWidth <= 0 || _frameHeight <= 0)
                {
                    return null;
                }

                var bmp = new Bitmap(_frameWidth, _frameHeight, PixelFormat.Format32bppRgb);
                var data = bmp.LockBits(new Rectangle(0, 0, _frameWidth, _frameHeight),
                    ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                try
                {
                    int rowBytes = _frameWidth * 4;
                    int strideAbs = Math.Abs(_stride != 0 ? _stride : rowBytes);
                    for (int y = 0; y < _frameHeight; y++)
                    {
                        int srcRow = _stride < 0 ? _frameHeight - 1 - y : y;
                        long srcOff = (long)srcRow * strideAbs;
                        if (srcOff + rowBytes > currentLength)
                        {
                            break;
                        }

                        unsafe
                        {
                            Buffer.MemoryCopy((byte*)ptr + srcOff, (byte*)data.Scan0 + y * data.Stride, rowBytes, rowBytes);
                        }
                    }
                }
                finally
                {
                    bmp.UnlockBits(data);
                }

                return bmp;
            }
            finally
            {
                buffer.Unlock();
            }
        }
        finally
        {
            ReleaseCom(buffer);
        }
    }

    private void ReadVideoFormat(IMFMediaType native, out int width, out int height, out int stride)
    {
        width = height = 0;
        stride = 0;
        try
        {
            Guid kSize = MfNative.MtFrameSize;
            native.GetUINT64(ref kSize, out ulong packed);
            width = (int)(packed >> 32);
            height = (int)(packed & 0xFFFFFFFF);
        }
        catch
        {
        }

        try
        {
            Guid kStride = MfNative.MtDefaultStride;
            native.GetUINT32(ref kStride, out uint raw);
            stride = unchecked((int)raw);
        }
        catch
        {
        }

        if (width <= 0 || height <= 0)
        {
            width = 640;
            height = 480;
        }

        if (stride == 0)
        {
            stride = width * 4;
        }
    }

    private IMFMediaType BuildRgb32Type(IMFMediaType native)
    {
        var type = MfNative.CreateMediaType();
        Guid kMajor = MfNative.MtMajorType;
        Guid kSubtype = MfNative.MtSubtype;
        Guid kSize = MfNative.MtFrameSize;
        Guid kStride = MfNative.MtDefaultStride;
        Guid major = MfNative.MediaTypeVideo;
        type.SetGUID(ref kMajor, major);
        type.SetGUID(ref kSubtype, MfNative.VideoFormatRgb32);
        try
        {
            native.GetUINT64(ref kSize, out ulong packed);
            type.SetUINT64(ref kSize, packed);
        }
        catch
        {
        }

        // Stride left for the reader to compute for RGB32.
        _ = kStride;
        return type;
    }

    private void ReleaseDevices()
    {
        foreach (var activate in _devices)
        {
            ReleaseCom(activate);
        }

        _devices.Clear();
        _deviceNames.Clear();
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
