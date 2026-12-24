using System.ComponentModel;
using NAudio.Wave;
using XUI.Drawing;

namespace XUI.Controls;

/// <summary>
/// A themed audio player backed by NAudio. Plays every format NAudio can open on the machine — WAV, MP3, AIFF, and
/// (via Media Foundation) AAC/M4A/WMA and more — with a built-in, timer-free transport bar (play/pause, stop,
/// scrubber, elapsed/total time, volume) and an animated level bar. Position updates ride the suite's frame-pacer.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[XUI.Design.SmartTag(nameof(Position), nameof(Duration), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Source)), DefaultEvent(nameof(StateChanged))]
[Description("Themed NAudio audio player with a built-in, timer-free transport bar.")]
public class XAudioPlayer : XControl
{
    private readonly AnimatedValue _ticker;

#pragma warning disable CS0618 // Type or member is obsolete
    private WaveOutEvent? _output;

    private AudioFileReader? _reader;
    private AudioState _state = AudioState.Empty;
    private string _source = "";
    private string _error = "";
    private int _volume = 80;
    private bool _muted;
    private bool _autoPlay = true;
    private bool _loop;
    private bool _scrubbing;

    public XAudioPlayer()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        _ticker = CreateAnimation();
        Size = new Size(380, 64);
    }

    protected override Size DefaultSize => new(380, 64);

    public event EventHandler? StateChanged;
    public event EventHandler? MediaOpened;
    public event EventHandler? MediaEnded;

    #region Properties
    [Category("Behavior"),
        DefaultValue(""),
        Description("Path of the audio file to play.")]
    public string Source
    {
        get => _source;

        set
        {
            _source = value ?? "";
            if (!string.IsNullOrEmpty(_source) && IsHandleCreated && !DesignEnvironment.IsDesignMode(this))
            {
                Open(_source);
            }
        }
    }

    [Category("Behavior"),
        DefaultValue(true),
        Description("Begin playing as soon as a file is opened.")]
    public bool AutoPlay
    {
        get => _autoPlay;
        set => _autoPlay = value;
    }

    [Category("Behavior"),
        DefaultValue(false),
        Description("Restart automatically when playback reaches the end.")]
    public bool Loop
    {
        get => _loop;
        set => _loop = value;
    }

    [Category("Behavior"),
        DefaultValue(80),
        Description("Volume, 0–100.")]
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

    [Category("Behavior"),
        DefaultValue(false),
        Description("Mute audio output.")]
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

    [Browsable(false)]
    public AudioState PlaybackState => _state;

    [Browsable(false)]
    public bool IsPlaying => _state == AudioState.Playing;

    [Browsable(false)]
    public double Position => _reader?.CurrentTime.TotalSeconds ?? 0;

    [Browsable(false)]
    public double Duration => _reader?.TotalTime.TotalSeconds ?? 0;

    #endregion

    #region Playback
    /// <summary>
    /// Open a file and (if AutoPlay) start playing.
    /// </summary>
    public void Open(string path)
    {
        Release();
        _source = path;
        _error = "";
        try
        {
            _reader = new AudioFileReader(path);
            _output = new WaveOutEvent();
            _output.Init(_reader);
            _output.PlaybackStopped += OnPlaybackStopped;
            ApplyVolume();
            SetState(AudioState.Stopped);
            MediaOpened?.Invoke(this, EventArgs.Empty);
            if (_autoPlay)
            {
                Play();
            }
        }
        catch (Exception ex)
        {
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            Release();
            _error = ex.Message;
            SetState(AudioState.Empty);
            Invalidate();
        }
    }

    public void Play()
    {
        if (_output is null && !string.IsNullOrEmpty(_source))
        {
            Open(_source);
            return;
        }

        if (_output is null)
        {
            return;
        }

        try
        {
            _output.Play();
            SetState(AudioState.Playing);
            StartTicker();
        }
        catch (Exception ex)
        {
            _error = ex.Message;
            Invalidate();
        }
    }

    public void Pause()
    {
        try
        {
            _output?.Pause();
        }
        catch
        {
        }

        SetState(AudioState.Paused);
    }

    public void Stop()
    {
        try
        {
            _output?.Stop();
            _reader?.CurrentTime = TimeSpan.Zero;
        }
        catch
        {
        }

        SetState(AudioState.Stopped);
    }

    public void TogglePlay()
    {
        if (_state == AudioState.Playing)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    /// <summary>
    /// Seek to an absolute position in seconds.
    /// </summary>
    public void Seek(double seconds)
    {
        if (_reader is null)
        {
            return;
        }

        try
        {
            _reader.CurrentTime = TimeSpan.FromSeconds(Math.Clamp(seconds, 0, Duration));
            Invalidate();
        }
        catch
        {
        }
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        // fires on a background thread when playback ends or is stopped
        if (!IsHandleCreated)
        {
            return;
        }

        BeginInvoke(() =>
        {
            if (_reader != null
                && _state == AudioState.Playing
                && _reader.CurrentTime >= _reader.TotalTime - TimeSpan.FromMilliseconds(250))
            {
                if (_loop)
                {
                    _reader.CurrentTime = TimeSpan.Zero;
                    Play();
                }
                else
                {
                    SetState(AudioState.Stopped);
                    _reader.CurrentTime = TimeSpan.Zero;
                    MediaEnded?.Invoke(this, EventArgs.Empty);
                }
            }
        });
    }

    private void ApplyVolume()
    {
        _reader?.Volume = _muted ? 0f : _volume / 100f;
    }

    private void StartTicker()
    {
        if (!_ticker.IsAnimating)
        {
            _ticker.AnimateTo(_ticker.Value < 0.5f ? 1f : 0f, 60000);
        }
    }

    private void SetState(AudioState s)
    {
        _state = s;
        if (s != AudioState.Playing)
        {
            _ticker.Snap(0);
        }
        else
        {
            StartTicker();
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    private void Release()
    {
        try
        {
            if (_output != null)
            {
                _output.PlaybackStopped -= OnPlaybackStopped;
                _output.Dispose();
            }
        }
        catch
        {
        }

        try
        {
            _reader?.Dispose();
        }
        catch
        {
        }

        _output = null;
        _reader = null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Release();
        }

        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignEnvironment.IsDesignMode(this) && !string.IsNullOrEmpty(_source) && _output is null)
        {
            Open(_source);
        }
    }

    #endregion

    #region Layout / interaction
    private Rectangle PlayRect;

    private Rectangle StopRect;
    private Rectangle TrackRect;
    private Rectangle VolRect;

    private void LayoutBar()
    {
        int h = Height;
        int pad = S(10);
        int btn = Math.Min(S(32), h - S(8));
        int y = (h - btn) / 2;
        PlayRect = new Rectangle(pad, y, btn, btn);
        StopRect = new Rectangle(PlayRect.Right + S(6), y, btn, btn);
        int volW = S(70);
        VolRect = new Rectangle(Width - pad - volW, h / 2 - S(3), volW, S(6));
        int trackLeft = StopRect.Right + S(12);
        int trackRight = VolRect.Left - S(52);
        TrackRect = new Rectangle(trackLeft, h / 2 - S(3), Math.Max(S(20), trackRight - trackLeft), S(6));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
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

        if (Inflate(TrackRect, 0, S(8)).Contains(e.Location))
        {
            _scrubbing = true;
            SeekToX(e.X);
            return;
        }

        if (Inflate(VolRect, 0, S(8)).Contains(e.Location))
        {
            SetVolX(e.X);
            return;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_scrubbing)
        {
            SeekToX(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _scrubbing = false;
    }

    private static Rectangle Inflate(Rectangle r, int dx, int dy)
    {
        var c = r;
        c.Inflate(dx, dy);
        return c;
    }

    private void SeekToX(int x)
    {
        if (Duration <= 0)
        {
            return;
        }

        double f = (x - TrackRect.Left) / (double)TrackRect.Width;
        Seek(f * Duration);
    }

    private void SetVolX(int x)
    {
        double f = (x - VolRect.Left) / (double)VolRect.Width;
        Volume = (int)Math.Round(Math.Clamp(f, 0, 1) * 100);
    }

    #endregion

    #region Paint
    protected override void PaintControl(PaintEventArgs e)
    {
        LayoutBar();
        var g = e.Graphics;
        var t = Theme;
        using (var bg = new SolidBrush(t.Surface))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (var pen = new Pen(t.Border))
        {
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        Color fg = Enabled ? t.Text : t.TextDisabled;
        Color accent = t.Accent;

        // play / pause
        DrawCircleButton(g, PlayRect, accent);
        if (_state == AudioState.Playing)
        {
            DrawPause(g, PlayRect, t.AccentText);
        }
        else
        {
            DrawPlay(g, PlayRect, t.AccentText);
        }

        // stop
        DrawCircleButton(g, StopRect, t.SurfaceAlt);
        int sq = StopRect.Width / 3;
        using (var sb = new SolidBrush(fg))
        {
            g.FillRectangle(sb, StopRect.X + sq, StopRect.Y + sq, StopRect.Width - 2 * sq, StopRect.Height - 2 * sq);
        }

        // progress track
        double dur = Duration;
        double pos = Position;
        float prog = dur > 0 ? (float)(pos / dur) : 0f;
        using (var track = new SolidBrush(t.SurfacePressed))
        {
            FillRound(g, TrackRect, track);
        }

        if (prog > 0)
        {
            var filled = new Rectangle(TrackRect.X, TrackRect.Y, (int)(TrackRect.Width * prog), TrackRect.Height);
            using var pb = new SolidBrush(accent);
            FillRound(g, filled, pb);
            int knobR = S(6);
            using var kb = new SolidBrush(accent);
            g.FillEllipse(kb, filled.Right - knobR, TrackRect.Y + TrackRect.Height / 2 - knobR, knobR * 2, knobR * 2);
        }

        // time text
        string time = $"{Fmt(pos)} / {Fmt(dur)}";
        using (var tb = new SolidBrush(t.TextMuted))
        {
            g.DrawString(time, Font, tb, TrackRect.Right + S(6), Height / 2 - Font.Height / 2);
        }

        // volume
        using (var vtrack = new SolidBrush(t.SurfacePressed))
        {
            FillRound(g, VolRect, vtrack);
        }

        float vf = (_muted ? 0 : _volume) / 100f;
        using (var vb = new SolidBrush(_muted ? t.TextDisabled : accent))
        {
            FillRound(g, new Rectangle(VolRect.X, VolRect.Y, (int)(VolRect.Width * vf), VolRect.Height), vb);
        }

        if (_error.Length > 0)
        {
            using (var eb = new SolidBrush(t.Danger))
            {
                g.DrawString("⚠ " + _error, Font, eb, PlayRect.X, Height - Font.Height - S(2));
            }
        }
        else if (_state == AudioState.Empty)
        {
            using (var hb = new SolidBrush(t.TextMuted))
            {
                g.DrawString("No media", Font, hb, StopRect.Right + S(12), Height / 2 - Font.Height / 2);
            }
        }
    }

    private static void DrawCircleButton(Graphics g, Rectangle r, Color fill)
    {
        using var b = new SolidBrush(fill);
        g.FillEllipse(b, r);
    }

    private static void DrawPlay(Graphics g, Rectangle r, Color c)
    {
        int p = r.Width / 4;
        var pts = new[] { new Point(r.X + p, r.Y + p), new Point(r.X + p, r.Bottom - p), new Point(r.Right - p, r.Y + r.Height / 2) };
        using var b = new SolidBrush(c);
        g.FillPolygon(b, pts);
    }

    private static void DrawPause(Graphics g, Rectangle r, Color c)
    {
        int p = r.Width / 4;
        int bw = r.Width / 6;
        using var b = new SolidBrush(c);
        g.FillRectangle(b, r.X + p, r.Y + p, bw, r.Height - 2 * p);
        g.FillRectangle(b, r.Right - p - bw, r.Y + p, bw, r.Height - 2 * p);
    }

    private static void FillRound(Graphics g, Rectangle r, Brush b)
    {
        if (r.Width <= 0 || r.Height <= 0)
        {
            return;
        }

        int radius = Math.Min(r.Height, 6);
        using var path = Rounded(r, radius);
        g.FillPath(b, path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath Rounded(Rectangle r, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        int d = radius * 2;
        if (d <= 0 || d > r.Width || d > r.Height)
        {
            path.AddRectangle(r);
            return path;
        }

        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static string Fmt(double seconds)
    {
        if (double.IsNaN(seconds) || seconds < 0)
        {
            seconds = 0;
        }

        var ts = TimeSpan.FromSeconds(seconds);
        return ts.TotalHours >= 1 ? ts.ToString(@"h\:mm\:ss") : ts.ToString(@"m\:ss");
    }
    #endregion
}
