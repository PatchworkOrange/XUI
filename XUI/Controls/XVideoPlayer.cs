using System.ComponentModel;
using System.Runtime.InteropServices;
using XUI.Controls.DirectShow;
using XUI.Controls.MediaFoundation;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A themed video/audio player with a built-in transport bar (play/pause,
/// stop, scrubber, time, volume). Playback runs on a typed DirectShow COM
/// graph (IGraphBuilder/IMediaControl/IMediaSeeking/IBasicAudio/IVideoWindow
/// — see Controls\DirectShow): late-bound `dynamic` fails on the FilterGraph
/// coclass ("does not contain RenderFile"), and Windows Media Player's OCX
/// no longer exists on Windows 11. The graph itself runs (verified:
/// GetState=Running); Windows 11's MF-backed graph does not implement
/// seeking queries (E_NOTIMPL), so duration falls back to shell file
/// metadata and position falls back to a play-clock.
/// </summary>
[ToolboxItem(true)]
[DefaultProperty(nameof(Source)), DefaultEvent(nameof(StateChanged))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Source), nameof(AutoPlay), nameof(Loop), nameof(Volume), nameof(ShowControls))]
[Description("Themed video/audio player (DirectShow) with built-in transport bar.")]
public partial class XVideoPlayer : XControl
{
    private static readonly Guid CLSID_FilterGraph = new("e436ebb3-524f-11ce-9f53-0020af0ba770");

    private const int WS_CHILD = 0x40000000;
    private const int WS_CLIPSIBLINGS = 0x04000000;

    private readonly Panel _screen = new() { BackColor = Color.Black };
    private readonly System.Windows.Forms.Timer _positionTimer = new() { Interval = 250 };
    private object? _graphObject;
    private IGraphBuilder? _graph;
    private IMediaControl? _control;
    private IMediaSeeking? _seeking;
    private IBasicAudio? _audio;
    private IVideoWindow? _videoWindow;
    private bool _hasVideo;
    private double _duration;
    private VideoState _state = VideoState.Empty;
    private string _source = "";
    private string _error = "";
    private int _volume = 50; // Eve's rule: media starts at 50%, changeable live
    private bool _muted;
    private bool _autoPlay = true;
    private bool _loop;
    private bool _showControls = true;
    private bool _scrubbing;
    private bool _endedFired;

    // Play-clock fallback for graphs that won't report position (Win11 MF graph).
    private double _virtualPos;

    private long _clockTick;
    private EngineKind _engine = EngineKind.None;

    private static readonly string[] AudioExtensions =
        [".mp3", ".wav", ".flac", ".ogg", ".m4a", ".aac", ".wma", ".opus", ".aif", ".aiff", ".mid", ".midi"];

    private IMFSourceReader? _mfReader;
    private IAudioClient? _mfClient;
    private IAudioRenderClient? _mfRender;
    private Thread? _mfThread;
    private ManualResetEventSlim? _mfReadyEvent;
    private string? _mfStartError;
    private volatile bool _mfPaused;
    private volatile bool _mfStopRequested;
    private volatile bool _mfEnded;
    private long _mfSeekTicks = -1; // 100-ns units; -1 = no seek pending (accessed via Volatile.Read/Write)
    private uint _bufferFrames;
    private int _frameBytes = 4;

    public XVideoPlayer()
    {
        SetStyle(ControlStyles.Selectable, true);
        _positionTimer.Tick += (_, _) => Invalidate();
        _screen.MouseDown += (_, _) => TogglePlay();
        Controls.Add(_screen);
        Size = new Size(400, 260);
    }

    protected override Size DefaultSize => new(400, 260);

    public event EventHandler? StateChanged;
    public event EventHandler? MediaOpened;
    public event EventHandler? MediaEnded;

    #region Properties

    [Category("Behavior"), DefaultValue(""), Description("Path or URL of the media file to play.")]
    public string Source
    {
        get => _source;
        set
        {
            _source = value ?? "";
            if (!DesignEnvironment.IsDesignMode(this) && _source.Length > 0)
            {
                Open(_source);
            }
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Start playing as soon as a source is opened.")]
    public bool AutoPlay
    {
        get => _autoPlay;
        set => _autoPlay = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("Restart automatically when playback reaches the end.")]
    public bool Loop
    {
        get => _loop;
        set => _loop = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Show the transport bar (play/pause, scrubber, time, volume).")]
    public bool ShowControls
    {
        get => _showControls;
        set
        {
            _showControls = value;
            LayoutScreen();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(80), Description("Volume, 0–100.")]
    public int Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0, 100);
            ApplyVolume();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool Muted
    {
        get => _muted;
        set
        {
            _muted = value;
            ApplyVolume();
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VideoState PlaybackState => _state;

    [Browsable(false)]
    public bool IsPlaying => _state == VideoState.Playing;

    [Browsable(false)]
    public double Duration => _duration;

    [Browsable(false)]
    public string LastError => _error;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Position
    {
        get
        {
            // Clock-only by design: Windows 11's MF-backed graph reports
            // E_NOTIMPL/garbage from seeking queries and can fault when poked
            // from paint (verified live). Run/Pause/Stop are the safe calls.
            if (_state == VideoState.Playing)
            {
                long now = Environment.TickCount64;
                if (_clockTick == 0)
                {
                    _clockTick = now;
                }

                _virtualPos += (now - _clockTick) / 1000.0;
                _clockTick = now;
                if (_duration > 0 && _virtualPos > _duration)
                {
                    _virtualPos = _duration;
                }
            }

            return _virtualPos;
        }
        set
        {
            _virtualPos = _duration > 0 ? Math.Clamp(value, 0, _duration) : Math.Max(0, value);
            _clockTick = Environment.TickCount64;
            if (_engine == EngineKind.MediaFoundation)
            {
                Volatile.Write(ref _mfSeekTicks, (long)(_virtualPos * 10_000_000));
            }
        }
    }

    #endregion

    #region Playback control

    public void Open(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (AudioExtensions.Contains(ext))
        {
            try
            {
                OpenMediaFoundation(path);
            }
            catch (Exception ex)
            {
                _engine = EngineKind.None;
                _error = "Cannot play this file. " + ex.Message;
                _hasVideo = false;
                SetState(VideoState.Empty);
                Invalidate();
            }
        }
        else
        {
            OpenDirectShow(path);
        }
    }

    private void OpenDirectShow(string path)
    {
        Close();
        _engine = EngineKind.DirectShow;
        _endedFired = false;
        _virtualPos = 0;
        try
        {
            var type = Type.GetTypeFromCLSID(CLSID_FilterGraph, throwOnError: true)!;
            object graphObject = Activator.CreateInstance(type)!;
            _graphObject = graphObject;
            _graph = (IGraphBuilder)graphObject;
            _graph.RenderFile(path, null);
            try
            {
                _control = (IMediaControl)graphObject;
            }
            catch (InvalidCastException)
            {
            }

            try
            {
                _seeking = (IMediaSeeking)graphObject;
            }
            catch (InvalidCastException)
            {
            }

            try
            {
                _audio = (IBasicAudio)graphObject;
            }
            catch (InvalidCastException)
            {
            }

            try
            {
                _videoWindow = (IVideoWindow)graphObject;
            }
            catch (InvalidCastException)
            {
            }

            if (_videoWindow != null)
            {
                try
                {
                    _videoWindow.put_Owner(_screen.Handle);
                    _videoWindow.put_WindowStyle(WS_CHILD | WS_CLIPSIBLINGS);
                    _videoWindow.put_MessageDrain(_screen.Handle);
                    _hasVideo = true;
                    LayoutVideo();
                }
                catch
                {
                    _hasVideo = false;
                } // audio-only files have no video window
            }

            _duration = ReadShellDuration(path);
            if (_duration <= 0)
            {
                _duration = ReadGraphDuration();
            }

            _source = path;
            ApplyVolume();
            _error = "";
            MediaOpened?.Invoke(this, EventArgs.Empty);
            if (_autoPlay)
            {
                Play();
            }
            else
            {
                SetState(VideoState.Paused);
            }
        }
        catch (Exception ex)
        {
            _error = "Cannot play this file. " + ex.Message;
            Close();
            Invalidate();
        }
    }

    // ------------------------------------------------------------ Media Foundation audio engine

    private void OpenMediaFoundation(string path)
    {
        Close();
        _engine = EngineKind.MediaFoundation;
        _endedFired = false;
        _virtualPos = 0;
        _mfSeekTicks = -1;
        _mfEnded = false;
        _mfStopRequested = false;
        _mfPaused = !_autoPlay;
        _duration = ReadShellDuration(path);
        _source = path;
        _error = "";
        _hasVideo = false;

        // The MF/WASAPI objects are created AND used on the loop's own STA
        // thread: RCWs marshalled across apartments lose IMFSourceReader
        // (E_NOINTERFACE, verified live). Ready is signalled before returning.
        _mfReadyEvent = new ManualResetEventSlim(false);
        _mfStartError = null;
        _mfThread = new Thread(() => MfInitAndLoop(path))
        {
            IsBackground = true,
            Name = "EveMfAudioLoop"
        };
        _mfThread.SetApartmentState(ApartmentState.STA);
        _mfThread.Start();
        if (!_mfReadyEvent.Wait(TimeSpan.FromSeconds(8)))
        {
            throw new InvalidOperationException("Audio engine timed out starting.");
        }

        if (_mfStartError != null)
        {
            throw new InvalidOperationException(_mfStartError);
        }

        _clockTick = Environment.TickCount64;
        MediaOpened?.Invoke(this, EventArgs.Empty);
        SetState(_autoPlay ? VideoState.Playing : VideoState.Paused);
        if (_autoPlay)
        {
            StartTicker();
        }
    }

    private void MfInitAndLoop(string path)
    {
        try
        {
            InitMfEngine(path);
            _mfReadyEvent?.Set();
            MfLoop();
        }
        catch (Exception ex)
        {
            _mfStartError = ex.Message;
            _error = "Audio engine: " + ex.Message;
            _mfReadyEvent?.Set();
        }
    }

    private void InitMfEngine(string path)
    {
        MfNative.EnsureStarted();
        _mfReader = MfNative.CreateSourceReader(path);

        // WASAPI client on the default multimedia render endpoint.
        var enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(
            Type.GetTypeFromCLSID(MfNative.ClsidMmDeviceEnumerator, throwOnError: true)!)!;
        WaveFormatEx mix;
        try
        {
            enumerator.GetDefaultAudioEndpoint(0, 1, out IMMDevice device);
            try
            {
                Guid clientIid = MfNative.IidAudioClient;
                device.Activate(ref clientIid, 23, nint.Zero, out nint clientPtr);
                _mfClient = TakeInterface<IAudioClient>(clientPtr);
            }
            finally
            {
                ReleaseCom(device);
            }
        }
        finally
        {
            ReleaseCom(enumerator);
        }

        _mfClient.GetMixFormat(out nint fmtPtr);
        try
        {
            mix = Marshal.PtrToStructure<WaveFormatEx>(fmtPtr);
        }
        finally
        {
            Marshal.FreeCoTaskMem(fmtPtr);
        }

        if (mix.Channels == 0 || mix.SamplesPerSec == 0)
        {
            throw new InvalidOperationException("The output device returned an invalid audio format.");
        }

        // Decode to PCM16 at the mix rate/channels; gain is applied in the loop.
        var pcm = new WaveFormatEx
        {
            FormatTag = 1,
            Channels = mix.Channels,
            SamplesPerSec = mix.SamplesPerSec,
            BitsPerSample = 16,
            BlockAlign = (ushort)(mix.Channels * 2),
            AvgBytesPerSec = mix.SamplesPerSec * mix.Channels * 2,
            ExtraSize = 0,
        };
        _frameBytes = pcm.Channels * 2;
        var mediaType = MfNative.CreateMediaType();
        try
        {
            Guid majorType = MfNative.MediaTypeAudio;
            Guid subtype = MfNative.AudioFormatPcm;
            Guid kMajor = MfNative.MtMajorType;
            Guid kSubtype = MfNative.MtSubtype;
            Guid kRate = MfNative.MtAudioSamplesPerSec;
            Guid kCh = MfNative.MtAudioNumChannels;
            Guid kBits = MfNative.MtAudioBitsPerSample;
            Guid kAvg = MfNative.MtAudioAvgBytesPerSec;
            Guid kAlign = MfNative.MtAudioBlockAlignment;
            mediaType.SetGUID(ref kMajor, majorType);
            mediaType.SetGUID(ref kSubtype, subtype);
            mediaType.SetUINT32(ref kRate, pcm.SamplesPerSec);
            mediaType.SetUINT32(ref kCh, pcm.Channels);
            mediaType.SetUINT32(ref kBits, 16);
            mediaType.SetUINT32(ref kAvg, pcm.AvgBytesPerSec);
            mediaType.SetUINT32(ref kAlign, pcm.BlockAlign);
            _mfReader.SetCurrentMediaType(0, nint.Zero, mediaType); // stream index (FIRST_AUDIO_STREAM rejected here in live testing)
        }
        finally
        {
            ReleaseCom(mediaType);
        }

        _mfClient.Initialize(0, 0, 0, 0, ref pcm, nint.Zero);
        _mfClient.GetBufferSize(out _bufferFrames);
        Guid renderIid = MfNative.IidAudioRenderClient;
        _mfClient.GetService(ref renderIid, out nint renderPtr);
        _mfRender = TakeInterface<IAudioRenderClient>(renderPtr);
    }

    private static T TakeInterface<T>(nint pointer) where T : class
    {
        if (pointer == 0)
        {
            throw new COMException("The audio device returned a null interface.");
        }

        try
        {
            return (T)Marshal.GetObjectForIUnknown(pointer);
        }
        finally
        {
            Marshal.Release(pointer);
        }
    }

    private static byte[] CopyPcm(IMFSample sample, int frameBytes)
    {
        sample.ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
        try
        {
            buffer.Lock(out nint data, out _, out uint length);
            try
            {
                int size = checked((int)length);
                if (size % frameBytes != 0)
                {
                    throw new InvalidDataException("The decoder returned an incomplete PCM frame.");
                }

                byte[] bytes = new byte[size];
                if (size > 0)
                {
                    Marshal.Copy(data, bytes, 0, size);
                }

                return bytes;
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

    private void MfLoop()
    {
        var pending = new Queue<AudioChunk>();
        long pendingBytes = 0;
        bool endOfStream = false;
        try
        {
            _mfClient!.Start();
            while (!_mfStopRequested)
            {
                if (_mfPaused)
                {
                    Thread.Sleep(10);
                    continue;
                }

                long pendingSeek = Volatile.Read(ref _mfSeekTicks);
                if (pendingSeek >= 0)
                {
                    long seekTicks = pendingSeek;
                    try
                    {
                        Guid empty = Guid.Empty;
                        var pv = PropVariant.FromLong(seekTicks);
                        _mfReader!.SetCurrentPosition(ref empty, ref pv);
                    }
                    catch
                    {
                    }

                    pending.Clear();
                    pendingBytes = 0;
                    Volatile.Write(ref _mfSeekTicks, -1);
                    endOfStream = false;
                    _mfEnded = false;
                }

                _mfClient.GetCurrentPadding(out uint padding);
                uint available = _bufferFrames > padding ? _bufferFrames - padding : 0;
                if (available > 0 && pending.Count > 0)
                {
                    int frames = (int)Math.Min((long)available, pendingBytes / Math.Max(1, _frameBytes));
                    if (frames > 0)
                    {
                        _mfRender!.GetBuffer((uint)frames, out nint buffer);
                        int written = 0;
                        try
                        {
                            double gain = _muted ? 0 : _volume / 100.0;
                            while (written < frames && pending.Count > 0)
                            {
                                AudioChunk chunk = pending.Peek();
                                int chunkFrames = Math.Min(frames - written,
                                    (chunk.Data.Length - chunk.Offset) / Math.Max(1, _frameBytes));
                                for (int i = 0; i < chunkFrames * _frameBytes; i += 2)
                                {
                                    short s = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(
                                        chunk.Data.AsSpan(chunk.Offset + i, sizeof(short)));
                                    short o = (short)Math.Clamp(s * gain, short.MinValue, short.MaxValue);
                                    Marshal.WriteInt16(buffer, written * _frameBytes + i, o);
                                }

                                written += chunkFrames;
                                chunk.Offset += chunkFrames * _frameBytes;
                                if (chunk.Offset >= chunk.Data.Length)
                                {
                                    pending.Dequeue();
                                }
                            }
                        }
                        finally
                        {
                            // A successful GetBuffer must always be paired with ReleaseBuffer.
                            _mfRender.ReleaseBuffer(written == frames ? (uint)frames : 0, 0);
                        }

                        pendingBytes -= (long)frames * _frameBytes;
                        continue;
                    }
                }

                if (endOfStream)
                {
                    // Signal completion only after WASAPI has played the final buffered frame.
                    if (pending.Count == 0 && padding == 0)
                    {
                        _mfEnded = true;
                        break;
                    }

                    Thread.Sleep(5);
                    continue;
                }

                if (pendingBytes >= (long)_bufferFrames * _frameBytes * 4)
                {
                    Thread.Sleep(5);
                    continue;
                }

                // Keep the stream index used for SetCurrentMediaType above.
                _mfReader!.ReadSample(0, 0, out _, out uint flags, out _, out IMFSample? sample);
                try
                {
                    if ((flags & MfNative.ReaderError) != 0)
                    {
                        throw new InvalidOperationException("Media Foundation reported a source reader error.");
                    }

                    endOfStream = (flags & MfNative.ReaderEndOfStream) != 0;
                    if (sample == null)
                    {
                        if (!endOfStream)
                        {
                            Thread.Sleep(5);
                        }

                        continue;
                    }

                    var data = CopyPcm(sample, _frameBytes);
                    if (data.Length > 0)
                    {
                        pending.Enqueue(new AudioChunk { Data = data });
                        pendingBytes += data.Length;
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
            _error = "Audio engine: " + ex.Message;
        }
        finally
        {
            try
            {
                _mfClient?.Stop();
            }
            catch
            {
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

    private void StopMfEngine()
    {
        _mfStopRequested = true;
        _mfPaused = false;
        try
        {
            _mfThread?.Join(2000);
        }
        catch
        {
        }

        _mfThread = null;
        ReleaseCom(_mfReader);
        ReleaseCom(_mfClient);
        ReleaseCom(_mfRender);
        _mfReader = null;
        _mfClient = null;
        _mfRender = null;
        _mfEnded = false;
        _mfSeekTicks = -1;
    }

    public void Play()
    {
        if (_engine == EngineKind.MediaFoundation)
        {
            if (_mfThread == null || !_mfThread.IsAlive)
            {
                if (_source.Length > 0)
                {
                    Open(_source); // recreates reader+loop, honours AutoPlay gate
                }

                return;
            }

            _mfPaused = false;
            _clockTick = Environment.TickCount64;
            SetState(VideoState.Playing);
            StartTicker();
            return;
        }

        if (_control == null)
        {
            if (_source.Length > 0)
            {
                Open(_source);
            }

            if (_control == null || _autoPlay)
            {
                return;
            }
        }

        try
        {
            _control.Run();
            _clockTick = Environment.TickCount64;
            SetState(VideoState.Playing);
            StartTicker();
        }
        catch (Exception ex)
        {
            _error = "Playback failed: " + ex.Message;
            Invalidate();
        }
    }

    public void Pause()
    {
        _ = Position; // bank elapsed clock time before pausing (both engines)
        if (_engine == EngineKind.MediaFoundation)
        {
            _mfPaused = true;
            SetState(VideoState.Paused);
            return;
        }

        if (_control == null)
        {
            return;
        }

        try
        {
            _control.Pause();
            SetState(VideoState.Paused);
        }
        catch
        {
        }
    }

    public void Stop()
    {
        if (_engine == EngineKind.MediaFoundation)
        {
            _virtualPos = 0;
            Volatile.Write(ref _mfSeekTicks, 0);
            _clockTick = Environment.TickCount64;
            SetState(VideoState.Stopped);
            return;
        }

        if (_control == null)
        {
            return;
        }

        try
        {
            _control.Stop();
        }
        catch
        {
        }

        _virtualPos = 0;
        SetState(VideoState.Stopped);
    }

    public void TogglePlay()
    {
        if (_state == VideoState.Playing)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    private void Close()
    {
        StopMfEngine();
        CloseDirectShowGraph();
        _engine = EngineKind.None;
    }

    private void CloseDirectShowGraph()
    {
        if (_graphObject == null)
        {
            _state = VideoState.Empty;
            _hasVideo = false;
            _duration = 0;
            _virtualPos = 0;
            return;
        }

        try
        {
            _control?.Stop();
        }
        catch
        {
        }

        try
        {
            Marshal.ReleaseComObject(_graphObject);
        }
        catch
        {
        }

        _graphObject = null;
        _graph = null;
        _control = null;
        _seeking = null;
        _audio = null;
        _videoWindow = null;
        _hasVideo = false;
        _duration = 0;
        _virtualPos = 0;
        _endedFired = false;
        SetState(VideoState.Empty);
    }

    private void SetState(VideoState s)
    {
        if (_state == s)
        {
            Invalidate();
            return;
        }

        _state = s;
        if (s != VideoState.Playing)
        {
            _positionTimer.Stop();
        }

        Invalidate();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void StartTicker() => _positionTimer.Start();

    private double ReadGraphDuration()
    {
        try
        {
            if (_seeking == null)
            {
                return 0;
            }

            _seeking.GetDuration(out long ticks);
            return ticks / 10_000_000.0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Duration from the shell's property store (System.Media.Duration), for graphs that won't report it.
    /// </summary>
    private static double ReadShellDuration(string path)
    {
        object? shell = null;
        object? folder = null;
        object? item = null;
        try
        {
            string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
            string? file = Path.GetFileName(path);
            if (dir == null || file == null)
            {
                return 0;
            }

            var shellType = Type.GetTypeFromProgID("Shell.Application");
            if (shellType == null)
            {
                return 0;
            }

            shell = Activator.CreateInstance(shellType);
            if (shell == null)
            {
                return 0;
            }

            dynamic sh = shell;
            folder = sh.NameSpace(dir);
            if (folder == null)
            {
                return 0;
            }

            item = ((dynamic)folder).ParseName(file);
            if (item == null)
            {
                return 0;
            }

            dynamic it = item;
            object? raw = null;
            try
            {
                raw = it.ExtendedProperty("System.Media.Duration");
            }
            catch
            {
            }

            if (raw == null)
            {
                try
                {
                    raw = it.ExtendedProperty("Duration");
                }
                catch
                {
                }
            }

            return raw switch
            {
                ulong u => u / 10_000_000.0,
                long l => l / 10_000_000.0,
                int i => i / 10_000_000.0,
                double d => d > 100000 ? d / 10_000_000.0 : d,
                _ => 0,
            };
        }
        catch
        {
            return 0;
        }
        finally
        {
            foreach (object? o in new[] { item, folder, shell })
            {
                try
                {
                    if (o != null && System.Runtime.InteropServices.Marshal.IsComObject(o))
                    {
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(o);
                    }
                }
                catch
                {
                }
            }
        }
    }

    private void ApplyVolume()
    {
        if (_audio == null)
        {
            return;
        }

        int db = _muted || _volume <= 0 ? -10000 : (int)Math.Clamp(2000 * Math.Log10(_volume / 100.0), -10000, 0);
        try
        {
            _audio.put_Volume(db);
        }
        catch
        {
        }
    }

    #endregion

    #region Layout

    private int TransportH => _showControls ? S(44) : 0;

    private void LayoutScreen() => _screen.SetBounds(0, 0, Width, Math.Max(0, Height - TransportH));

    private void LayoutVideo()
    {
        if (!_hasVideo || _videoWindow == null)
        {
            return;
        }

        try
        {
            _videoWindow.SetWindowPosition(0, 0, _screen.ClientSize.Width, _screen.ClientSize.Height);
        }
        catch
        {
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutScreen();
        LayoutVideo();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutScreen();
    }

    #endregion

    #region Transport bar (owner-drawn, timer-free)

    private Rectangle TransportRect => new(0, Height - TransportH, Width, TransportH);

    private Rectangle PlayRect => new(S(6), Height - TransportH + S(8), S(28), S(28));
    private Rectangle StopRect => new(S(38), Height - TransportH + S(8), S(28), S(28));
    private Rectangle VolRect => new(Width - S(96), Height - TransportH + S(18), S(80), S(8));

    private Rectangle SeekRect
    {
        get
        {
            int left = S(74) + S(64);
            return new Rectangle(left, Height - TransportH + S(18), Math.Max(S(20), Width - left - S(108)), S(8));
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;

        if (!_hasVideo)
        {
            using var bg = new SolidBrush(t.Surface);
            g.FillRectangle(bg, new Rectangle(0, 0, Width, Height - TransportH));
            string msg = _error.Length > 0 ? _error : _state == VideoState.Empty ? "No media" : "Audio";
            TextRenderer.DrawText(g, msg, Font, new Rectangle(0, 0, Width, Height - TransportH), t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
        }

        if (!_showControls)
        {
            return;
        }

        using (var bar = new SolidBrush(t.TitleBarBack.Or(t.Surface)))
        {
            g.FillRectangle(bar, TransportRect);
        }

        Color fg = t.Text;
        if (_state == VideoState.Playing)
        {
            DrawPause(g, PlayRect, fg);
        }
        else
        {
            DrawPlay(g, PlayRect, fg);
        }

        DrawStop(g, StopRect, fg);

        double pos = Position;
        double dur = _duration;
        if (_engine == EngineKind.MediaFoundation && _mfEnded && _state == VideoState.Playing)
        {
            SetState(VideoState.Stopped);
            if (!_endedFired)
            {
                _endedFired = true;
                MediaEnded?.Invoke(this, EventArgs.Empty);
            }
        }

        if (_loop && dur > 0 && pos >= dur - 0.15 && _state == VideoState.Playing)
        {
            Position = 0;
        }
        else if (dur > 0 && pos >= dur - 0.15 && _state == VideoState.Playing)
        {
            Stop();
            if (!_endedFired)
            {
                _endedFired = true;
                MediaEnded?.Invoke(this, EventArgs.Empty);
            }
        }

        var seek = SeekRect;
        string time = Fmt(pos);
        TextRenderer.DrawText(g, time, Font, new Rectangle(S(70) + S(2), Height - TransportH, S(60), TransportH), t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Right);

        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 45), seek, seek.Height / 2f, CornerShape);
        float frac = dur > 0 ? (float)Math.Clamp(pos / dur, 0, 1) : 0;
        var fill = new RectangleF(seek.X, seek.Y, seek.Width * frac, seek.Height);
        Painter.FillShape(g, t.Accent, fill, seek.Height / 2f, CornerShape);
        if (dur > 0)
        {
            int kx = seek.X + (int)(seek.Width * frac);
            using var kb = new SolidBrush(t.Accent);
            g.FillEllipse(kb, kx - S(6), seek.Y + seek.Height / 2 - S(6), S(12), S(12));
        }

        TextRenderer.DrawText(g, Fmt(dur), Font, new Rectangle(seek.Right + S(4), Height - TransportH, S(56), TransportH), t.TextMuted,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

        var vr = VolRect;
        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 45), vr, vr.Height / 2f, CornerShape);
        float vf = _muted ? 0 : _volume / 100f;
        Painter.FillShape(g, t.TextMuted, new RectangleF(vr.X, vr.Y, vr.Width * vf, vr.Height), vr.Height / 2f, CornerShape);
    }

    private void DrawPlay(Graphics g, Rectangle r, Color c)
    {
        var m = Rectangle.Inflate(r, -S(8), -S(6));
        using var b = new SolidBrush(c);
        g.FillPolygon(b, [new PointF(m.Left, m.Top), new PointF(m.Left, m.Bottom), new PointF(m.Right, m.Top + m.Height / 2f)]);
    }

    private void DrawPause(Graphics g, Rectangle r, Color c)
    {
        var m = Rectangle.Inflate(r, -S(8), -S(6));
        using var b = new SolidBrush(c);
        int w = m.Width / 3;
        g.FillRectangle(b, m.Left, m.Top, w, m.Height);
        g.FillRectangle(b, m.Right - w, m.Top, w, m.Height);
    }

    private void DrawStop(Graphics g, Rectangle r, Color c)
    {
        var m = Rectangle.Inflate(r, -S(8), -S(8));
        using var b = new SolidBrush(c);
        g.FillRectangle(b, m);
    }

    private static string Fmt(double s)
    {
        if (double.IsNaN(s) || s < 0)
        {
            s = 0;
        }

        var ts = TimeSpan.FromSeconds(s);
        return ts.TotalHours >= 1 ? $"{(int)ts.TotalHours}:{ts.Minutes:00}:{ts.Seconds:00}" : $"{ts.Minutes}:{ts.Seconds:00}";
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (!_showControls)
        {
            return;
        }

        if (PlayRect.Contains(e.Location))
        {
            TogglePlay();
            return;
        }

        if (StopRect.Contains(e.Location))
        {
            Stop();
            return;
        }

        if (Inflate(SeekRect).Contains(e.Location))
        {
            _scrubbing = true;
            SeekTo(e.X);
            return;
        }

        if (Inflate(VolRect).Contains(e.Location))
        {
            SetVolumeFromX(e.X);
            return;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_scrubbing)
        {
            SeekTo(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _scrubbing = false;
    }

    private static Rectangle Inflate(Rectangle r) => Rectangle.Inflate(r, 4, 8);

    private void SeekTo(int x)
    {
        var seek = SeekRect;
        if (_duration <= 0 || seek.Width <= 0)
        {
            return;
        }

        double frac = Math.Clamp((x - seek.X) / (double)seek.Width, 0, 1);
        Position = frac * _duration;
        Invalidate();
    }

    private void SetVolumeFromX(int x)
    {
        var vr = VolRect;
        if (vr.Width <= 0)
        {
            return;
        }

        Muted = false;
        Volume = (int)Math.Round(Math.Clamp((x - vr.X) / (double)vr.Width, 0, 1) * 100);
    }

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _positionTimer.Stop();
            _positionTimer.Dispose();
            Close();
        }

        base.Dispose(disposing);
    }
}
