using System.ComponentModel;
using System.Drawing.Imaging;
using XUI.Editors;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Advanced icon/cursor group editor: frame strip (all sizes), pixel editing surface
/// (<see cref="XPixelCanvas"/>), palette + custom ink, cursor hotspot editing, image import
/// (generates every standard size), and .ico/.cur load/save. Frames are 32bpp ARGB;
/// saving writes PNG-compressed frames (valid for Vista+ icons/cursors).
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(IsCursor), nameof(AllowFrameEditing))]
[Description("Advanced icon/cursor group editor with frame strip, pixel canvas, palette and hotspot editing.")]
public class XIconEditor : XPanel
{
    private static readonly int[] StandardSizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];

    private static readonly Color[] PaletteColors =
    [
        Color.Black, Color.White, Color.Gray, Color.Silver,
        Color.Maroon, Color.Red, Color.Orange, Color.Yellow,
        Color.Lime, Color.Green, Color.Teal, Color.Cyan,
        Color.Navy, Color.Blue, Color.Purple, Color.Magenta,
    ];

    private readonly List<XIconFrame> _frames = [];
    private XIconFrame? _selected;
    private bool _isCursor;
    private bool _allowFrameEditing = true;
    private bool _loadingFrame;
    private bool _syncingHotspot;

    private readonly XPixelCanvas _canvas = new() { Dock = DockStyle.Fill };

    private readonly XFlowLayoutPanel _stripFlow = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        BackColor = Color.Transparent
    };

    private readonly List<XButton> _toolButtons = [];
    private readonly XButton _hotspotToolButton;

    private readonly XButton _inkButton = new()
    {
        Size = new Size(28, 28),
        Margin = new Padding(0, 2, 6, 0)
    };

    private readonly XLabel _zoomLabel = new()
    {
        AutoSize = true,
        Text = "Zoom 8x"
    };

    private readonly XLabel _hotLabel = new()
    {
        AutoSize = true,
        Text = "Hotspot X:",
        Visible = false,
        Margin = new Padding(8, 6, 2, 0)
    };

    private readonly XLabel _hotYLabel = new()
    {
        AutoSize = true,
        Text = "Y:",
        Visible = false,
        Margin = new Padding(6, 6, 2, 0)
    };

    private readonly XNumericUpDown _hotX = new()
    {
        Width = 64,
        Maximum = 65535,
        Visible = false,
        Margin = new Padding(0, 4, 0, 0)
    };

    private readonly XNumericUpDown _hotY = new()
    {
        Width = 64,
        Maximum = 65535,
        Visible = false,
        Margin = new Padding(0, 4, 0, 0)
    };

    private readonly XButton _importButton = new()
    {
        Text = "Import image…",
        Size = new Size(110, 28)
    };

    private readonly XButton _addFrameButton = new()
    {
        Text = "Add frame",
        Size = new Size(86, 28)
    };

    private readonly XButton _duplicateButton = new()
    {
        Text = "Duplicate",
        Size = new Size(84, 28)
    };

    private readonly XButton _removeButton = new()
    {
        Text = "Remove",
        Size = new Size(76, 28)
    };

    public event EventHandler? FramesChanged;
    public event EventHandler? SelectedFrameChanged;
    public event EventHandler? Edited;

    public XIconEditor()
    {
        Padding = Padding.Empty;
        BorderWidth = 0;
        CornerRadius = 0;
        TransparentFill = true;

        // ---- top tool bar ----
        var topBar = new XPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var topFlow = new XFlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            WrapContents = false
        };
        topBar.Controls.Add(topFlow);

        foreach (var (label, tool) in new[]
        {
            ("Pencil", XPixelTool.Pencil), ("Eraser", XPixelTool.Eraser), ("Fill", XPixelTool.Fill),
            ("Pick", XPixelTool.Eyedropper), ("Line", XPixelTool.Line), ("Rect", XPixelTool.Rectangle),
            ("Ellipse", XPixelTool.Ellipse),
        })
        {
            var b = new XButton
            {
                Text = label,
                Tag = tool,
                Size = new Size(62, 28),
                Margin = new Padding(0, 2, 4, 0)
            };
            b.Click += ToolButton_Click;
            _toolButtons.Add(b);
            topFlow.Controls.Add(b);
        }

        _hotspotToolButton = new XButton
        {
            Text = "Hotspot",
            Tag = XPixelTool.Hotspot,
            Size = new Size(72, 28),
            Margin = new Padding(0, 2, 4, 0),
            Enabled = false
        };
        _hotspotToolButton.Click += ToolButton_Click;
        _toolButtons.Add(_hotspotToolButton);
        topFlow.Controls.Add(_hotspotToolButton);

        var undo = new XButton
        {
            Text = "Undo",
            Size = new Size(58, 28),
            Margin = new Padding(8, 2, 4, 0)
        };
        undo.Click += Undo_Click;
        var redo = new XButton
        {
            Text = "Redo",
            Size = new Size(58, 28),
            Margin = new Padding(0, 2, 4, 0)
        };
        redo.Click += Redo_Click;
        var fit = new XButton
        {
            Text = "Fit",
            Size = new Size(52, 28),
            Margin = new Padding(0, 2, 4, 0)
        };
        fit.Click += Fit_Click;
        var zoomIn = new XButton
        {
            Text = "+",
            Size = new Size(32, 28),
            Margin = new Padding(0, 2, 2, 0)
        };
        zoomIn.Click += ZoomIn_Click;
        var zoomOut = new XButton
        {
            Text = "−",
            Size = new Size(32, 28),
            Margin = new Padding(0, 2, 6, 0)
        };
        zoomOut.Click += ZoomOut_Click;
        topFlow.Controls.AddRange([undo, redo, fit, zoomIn, zoomOut, _zoomLabel]);
        if (_toolButtons.Count > 0)
        {
            _toolButtons[0].Style = ButtonStyle.Primary;
        }

        // ---- frame strip (left) ----
        var stripPanel = new XPanel
        {
            Dock = DockStyle.Left,
            Width = 96,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        stripPanel.Controls.Add(_stripFlow);

        // ---- bottom bar: palette, ink, hotspot, frame actions ----
        var bottomBar = new XPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Padding = new Padding(6),
            BorderWidth = 0,
            CornerRadius = 0
        };
        var bottomFlow = new XFlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            WrapContents = false
        };
        bottomBar.Controls.Add(bottomFlow);

        var actionsPanel = new XPanel
        {
            Dock = DockStyle.Right,
            Width = 380,
            BorderWidth = 0,
            CornerRadius = 0,
            TransparentFill = true
        };
        var actionsFlow = new XFlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft
        };
        actionsPanel.Controls.Add(actionsFlow);
        _importButton.Click += Import_Click;
        _addFrameButton.Click += AddFrame_Click;
        _duplicateButton.Click += DuplicateFrame_Click;
        _removeButton.Click += RemoveFrame_Click;
        actionsFlow.Controls.AddRange([_removeButton, _duplicateButton, _addFrameButton, _importButton]);

        var inkLabel = new XLabel
        {
            AutoSize = true,
            Text = "Ink:",
            Margin = new Padding(0, 6, 4, 0)
        };
        _inkButton.Click += InkButton_Click;
        bottomFlow.Controls.Add(inkLabel);
        bottomFlow.Controls.Add(_inkButton);
        foreach (var c in PaletteColors)
        {
            var sw = new XButton
            {
                Size = new Size(20, 20),
                Margin = new Padding(0, 5, 2, 0),
                Tag = c
            };
            SetSwatch(sw, c);
            sw.Click += Swatch_Click;
            bottomFlow.Controls.Add(sw);
        }

        _hotX.ValueChanged += HotX_ValueChanged;
        _hotY.ValueChanged += HotY_ValueChanged;
        bottomFlow.Controls.Add(_hotLabel);
        bottomFlow.Controls.Add(_hotX);
        bottomFlow.Controls.Add(_hotYLabel);
        bottomFlow.Controls.Add(_hotY);

        // Docking order: fill canvas first, then the docked bars around it.
        Controls.Add(_canvas);
        Controls.Add(stripPanel);
        Controls.Add(topBar);
        Controls.Add(bottomBar);
        bottomBar.Controls.Add(actionsPanel);

        _canvas.Edited += Canvas_Edited;
        _canvas.SampledColor += Canvas_SampledColor;
        _canvas.HotspotChanged += Canvas_HotspotChanged;
        _canvas.ZoomChanged += Canvas_ZoomChanged;
        UpdateInkButton();
        _zoomLabel.Text = $"Zoom {_canvas.Zoom}x";
    }

    // ---------------------------------------------------------------- data

    /// <summary>
    /// All frames, in strip order. Mutate via <see cref="ReloadFrames"/>-friendly operations (<see cref="AddFrame(int)"/> etc.) or add directly then call <see cref="ReloadFrames"/>.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<XIconFrame> Frames => _frames;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XIconFrame? SelectedFrame
    {
        get => _selected;
        set => SelectFrame(value);
    }

    [Browsable(false)]
    public bool IsModified
 { get; private set; }

    [Category("Behavior"), DefaultValue(false), Description("Cursor group (hotspot editing). Icon groups: false.")]
    public bool IsCursor
    {
        get => _isCursor;
        set
        {
            if (_isCursor == value)
            {
                return;
            }

            _isCursor = value;
            _hotLabel.Visible = value;
            _hotX.Visible = value;
            _hotYLabel.Visible = value;
            _hotY.Visible = value;
            _hotspotToolButton.Enabled = value;
            _canvas.ShowHotspot = value;
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Allow adding, removing and importing frames (disable to edit a fixed frame set).")]
    public bool AllowFrameEditing
    {
        get => _allowFrameEditing;
        set
        {
            _allowFrameEditing = value;
            _importButton.Enabled = value;
            _addFrameButton.Enabled = value;
            _duplicateButton.Enabled = value;
            _removeButton.Enabled = value;
        }
    }

    /// <summary>
    /// Rebuilds the strip and selection after <see cref="Frames"/> was mutated directly.
    /// </summary>
    public void ReloadFrames()
    {
        if (_selected != null && !_frames.Contains(_selected))
        {
            _selected = null;
        }

        if (_selected == null && _frames.Count > 0)
        {
            SelectFrame(_frames[0]);
        }
        else
        {
            SyncHotspotUI();
            RebuildStrip();
        }

        FramesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SelectFrame(XIconFrame? frame)
    {
        if (_selected == frame)
        {
            RebuildStrip();
            return;
        }

        _selected = frame;
        _loadingFrame = true;
        if (frame != null)
        {
            _canvas.LoadBitmap(frame.Bitmap);
            _canvas.Hotspot = new Point(frame.HotX, frame.HotY);
            _hotX.Maximum = Math.Max(0, frame.Width - 1);
            _hotY.Maximum = Math.Max(0, frame.Height - 1);
        }

        _loadingFrame = false;
        _canvas.ShowHotspot = _isCursor;
        SyncHotspotUI();
        RebuildStrip();
        SelectedFrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public XIconFrame? AddFrame(int size)
    {
        if (!_allowFrameEditing)
        {
            return null;
        }

        var f = new XIconFrame(Math.Clamp(size, 1, 256));
        int idx = _frames.FindIndex(x => x.Width > size);
        if (idx < 0)
        {
            _frames.Add(f);
        }
        else
        {
            _frames.Insert(idx, f);
        }

        IsModified = true;
        FramesChanged?.Invoke(this, EventArgs.Empty);
        SelectFrame(f);
        return f;
    }

    public void RemoveFrame(XIconFrame frame)
    {
        if (!_allowFrameEditing || frame is null || !_frames.Remove(frame))
        {
            return;
        }

        if (_selected == frame)
        {
            _selected = null;
        }

        IsModified = true;
        FramesChanged?.Invoke(this, EventArgs.Empty);
        SelectFrame(_frames.FirstOrDefault());
    }

    public XIconFrame? DuplicateFrame(XIconFrame frame)
    {
        if (!_allowFrameEditing || frame is null)
        {
            return null;
        }

        var copy = frame.Clone();
        int idx = _frames.IndexOf(frame);
        _frames.Insert(idx + 1, copy);
        IsModified = true;
        FramesChanged?.Invoke(this, EventArgs.Empty);
        SelectFrame(copy);
        return copy;
    }

    /// <summary>
    /// Generates the standard size set (16…256) from one source image.
    /// </summary>
    public void LoadImageForAllSizes(Image source)
    {
        _frames.Clear();
        foreach (int size in StandardSizes)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                float scale = Math.Min((float)size / source.Width, (float)size / source.Height);
                int w = Math.Max(1, (int)Math.Round(source.Width * scale));
                int h = Math.Max(1, (int)Math.Round(source.Height * scale));
                g.DrawImage(source, (size - w) / 2, (size - h) / 2, w, h);
            }

            _frames.Add(new XIconFrame(bmp));
        }

        _selected = null;
        IsModified = true;
        FramesChanged?.Invoke(this, EventArgs.Empty);
        SelectFrame(_frames[0]);
    }

    // ---------------------------------------------------------------- ICO/CUR IO

    public void LoadFromFile(string path)
    {
        using var fs = File.OpenRead(path);
        LoadFromStream(fs);
    }

    public void LoadFromStream(Stream stream)
    {
        byte[] all;
        using (var ms = new MemoryStream())
        {
            stream.CopyTo(ms);
            all = ms.ToArray();
        }

        if (all.Length < 6)
        {
            throw new InvalidDataException("Not an icon/cursor file.");
        }

        ushort type = BitConverter.ToUInt16(all, 2);
        ushort count = BitConverter.ToUInt16(all, 4);
        if (type is not (1 or 2))
        {
            throw new InvalidDataException("Not an icon/cursor file.");
        }

        if (all.Length < 6 + count * 16)
        {
            throw new InvalidDataException("Truncated icon/cursor file.");
        }

        var frames = new List<XIconFrame>();
        for (int i = 0; i < count; i++)
        {
            int o = 6 + i * 16;
            int w = all[o] == 0 ? 256 : all[o];
            int h = all[o + 1] == 0 ? 256 : all[o + 1];
            ushort planes = BitConverter.ToUInt16(all, o + 4);
            ushort bits = BitConverter.ToUInt16(all, o + 6);
            int bytes = BitConverter.ToInt32(all, o + 8);
            int offset = BitConverter.ToInt32(all, o + 12);
            if (offset < 0 || bytes < 0 || offset + bytes > all.Length)
            {
                continue;
            }

            var bmp = DecodeFrame(all.AsSpan(offset, bytes));
            if (bmp is null)
            {
                continue;
            }

            var frame = new XIconFrame(bmp);
            if (type == 2)
            {
                frame.HotX = planes;
                frame.HotY = bits;
            }

            frames.Add(frame);
        }

        if (frames.Count == 0)
        {
            throw new InvalidDataException("No readable frames in this icon/cursor file.");
        }

        _frames.Clear();
        _frames.AddRange(frames);
        IsCursor = type == 2;
        _selected = null;
        IsModified = false;
        FramesChanged?.Invoke(this, EventArgs.Empty);
        SelectFrame(_frames[0]);
    }

    public byte[] ToBytes()
    {
        using var ms = new MemoryStream();
        SaveToStream(ms);
        return ms.ToArray();
    }

    public void SaveToFile(string path)
    {
        using var fs = File.Create(path);
        SaveToStream(fs);
    }

    public void SaveToStream(Stream stream)
    {
        var blobs = _frames.Select(f => EncodePng(f.Bitmap)).ToList();
        using var bw = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        bw.Write((ushort)0);
        bw.Write((ushort)(_isCursor ? 2 : 1));
        bw.Write((ushort)_frames.Count);
        int offset = 6 + _frames.Count * 16;
        for (int i = 0; i < _frames.Count; i++)
        {
            var f = _frames[i];
            bw.Write(f.Width >= 256 ? (byte)0 : (byte)f.Width);
            bw.Write(f.Height >= 256 ? (byte)0 : (byte)f.Height);
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write(_isCursor ? f.HotX : (ushort)1);
            bw.Write(_isCursor ? f.HotY : (ushort)32);
            bw.Write(blobs[i].Length);
            bw.Write(offset);
            offset += blobs[i].Length;
        }

        foreach (var blob in blobs)
        {
            bw.Write(blob);
        }

        bw.Flush();
        IsModified = false;
    }

    private static byte[] EncodePng(Bitmap bmp)
    {
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }

    private static Bitmap? DecodeFrame(ReadOnlySpan<byte> data)
    {
        // PNG-compressed frame.
        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
        {
            using var ms = new MemoryStream(data.ToArray());
            using var img = Image.FromStream(ms);
            return Clone32(img);
        }

        // DIB (BITMAPINFOHEADER + XOR + AND).
        if (data.Length < 40)
        {
            return null;
        }

        int headerSize = BitConverter.ToInt32(data[..4]);
        if (headerSize < 40 || data.Length < headerSize)
        {
            return null;
        }

        int w = BitConverter.ToInt32(data[4..8]);
        int h2 = Math.Abs(BitConverter.ToInt32(data[8..12]));
        int h = h2 / 2;
        ushort planes = BitConverter.ToUInt16(data[12..14]);
        ushort bits = BitConverter.ToUInt16(data[14..16]);
        uint compression = BitConverter.ToUInt32(data[16..20]);
        if (w <= 0 || h <= 0 || planes == 0)
        {
            return null;
        }

        if (bits == 32 && compression == 0)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var rect = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int srcStride = w * 4;
                bool anyAlpha = false;
                for (int y = 0; y < h && !anyAlpha; y++)
                {
                    int srcRow = headerSize + (h - 1 - y) * srcStride;
                    for (int x = 0; x < w; x++)
                    {
                        if (data[srcRow + x * 4 + 3] != 0)
                        {
                            anyAlpha = true;
                            break;
                        }
                    }
                }

                for (int y = 0; y < h; y++)
                {
                    int srcRow = headerSize + (h - 1 - y) * srcStride;
                    int dstRow = rect.Scan0.ToInt32() + y * rect.Stride;
                    for (int x = 0; x < w; x++)
                    {
                        System.Runtime.InteropServices.Marshal.WriteByte(dstRow + x * 4 + 0, data[srcRow + x * 4 + 0]);
                        System.Runtime.InteropServices.Marshal.WriteByte(dstRow + x * 4 + 1, data[srcRow + x * 4 + 1]);
                        System.Runtime.InteropServices.Marshal.WriteByte(dstRow + x * 4 + 2, data[srcRow + x * 4 + 2]);
                        System.Runtime.InteropServices.Marshal.WriteByte(
                            dstRow + x * 4 + 3,
                            anyAlpha ? data[srcRow + x * 4 + 3] : (byte)255);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(rect);
            }

            return bmp;
        }

        // General case: wrap the DIB in a BMP file (height halved, AND mask dropped) and let GDI+ decode it.
        uint colorsUsed = BitConverter.ToUInt32(data[32..36]);
        int colorCount = bits <= 8 ? (colorsUsed == 0 ? (1 << bits) : (int)colorsUsed) : 0;
        int paletteBytes = colorCount * 4;
        int stride = ((bits * w + 31) / 32) * 4;
        int xorBytes = stride * h;
        int dibTotal = headerSize + paletteBytes + xorBytes;
        if (data.Length < dibTotal)
        {
            return null;
        }

        var fileBytes = new byte[14 + dibTotal];
        fileBytes[0] = (byte)'B';
        fileBytes[1] = (byte)'M';
        BitConverter.GetBytes(fileBytes.Length).CopyTo(fileBytes, 2);
        BitConverter.GetBytes(14 + headerSize + paletteBytes).CopyTo(fileBytes, 10);
        data[..dibTotal].ToArray().CopyTo(fileBytes, 14);
        BitConverter.GetBytes(h).CopyTo(fileBytes, 14 + 8);
        using var fms = new MemoryStream(fileBytes);
        using var fimg = Image.FromStream(fms);
        return Clone32(fimg);
    }

    private static Bitmap Clone32(Image img)
    {
        var bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.DrawImage(img, 0, 0, img.Width, img.Height);
        }

        return bmp;
    }

    // ---------------------------------------------------------------- UI wiring

    private void ToolButton_Click(object? sender, EventArgs e)
    {
        if (sender is not XButton b || b.Tag is not XPixelTool tool)
        {
            return;
        }

        _canvas.Tool = tool;
        foreach (var other in _toolButtons)
        {
            other.Style = ReferenceEquals(other, b) ? ButtonStyle.Primary : ButtonStyle.Standard;
        }
    }

    private void Undo_Click(object? sender, EventArgs e) => _canvas.Undo();
    private void Redo_Click(object? sender, EventArgs e) => _canvas.Redo();
    private void Fit_Click(object? sender, EventArgs e) => _canvas.FitToView();
    private void ZoomIn_Click(object? sender, EventArgs e) => _canvas.Zoom *= 2;
    private void ZoomOut_Click(object? sender, EventArgs e) => _canvas.Zoom /= 2;

    private void InkButton_Click(object? sender, EventArgs e)
    {
        using var dlg = new ColorDialog
        {
            Color = _canvas.Ink,
            FullOpen = true
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _canvas.Ink = dlg.Color;
            UpdateInkButton();
        }
    }

    private void Swatch_Click(object? sender, EventArgs e)
    {
        if (sender is XButton b && b.Tag is Color c)
        {
            _canvas.Ink = c;
            UpdateInkButton();
        }
    }

    private void Import_Click(object? sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog { Filter = "Images|*.png;*.bmp;*.gif;*.jpg;*.jpeg;*.webp|All files|*.*" };
        if (dlg.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        using var img = Image.FromFile(dlg.FileName);
        LoadImageForAllSizes(img);
    }

    private void AddFrame_Click(object? sender, EventArgs e)
    {
        int size = StandardSizes.FirstOrDefault(s => _frames.All(f => f.Width != s), 32);
        AddFrame(size);
    }

    private void DuplicateFrame_Click(object? sender, EventArgs e)
    {
        if (_selected != null)
        {
            DuplicateFrame(_selected);
        }
    }

    private void RemoveFrame_Click(object? sender, EventArgs e)
    {
        if (_selected != null)
        {
            RemoveFrame(_selected);
        }
    }

    private void FrameThumb_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && sender is Control c && c.Tag is XIconFrame f)
        {
            SelectFrame(f);
        }
    }

    private void Canvas_Edited(object? sender, EventArgs e)
    {
        if (_loadingFrame || _selected == null || _canvas.Bitmap is null)
        {
            return;
        }

        _selected.Bitmap?.Dispose();
        _selected.Bitmap = _canvas.Snapshot();
        IsModified = true;
        RefreshThumb(_selected);
        Edited?.Invoke(this, EventArgs.Empty);
    }

    private void Canvas_SampledColor(object? sender, EventArgs e) => UpdateInkButton();

    private void Canvas_ZoomChanged(object? sender, EventArgs e) => _zoomLabel.Text = $"Zoom {_canvas.Zoom}x";

    private void Canvas_HotspotChanged(object? sender, EventArgs e)
    {
        if (_loadingFrame || _selected == null)
        {
            return;
        }

        _selected.HotX = (ushort)Math.Clamp(_canvas.Hotspot.X, 0, 65535);
        _selected.HotY = (ushort)Math.Clamp(_canvas.Hotspot.Y, 0, 65535);
        IsModified = true;
        SyncHotspotUI();
        Edited?.Invoke(this, EventArgs.Empty);
    }

    private void HotX_ValueChanged(object? sender, EventArgs e)
    {
        if (_syncingHotspot || _selected == null)
        {
            return;
        }

        _selected.HotX = (ushort)_hotX.Value;
        _canvas.Hotspot = new Point((int)_hotX.Value, _canvas.Hotspot.Y);
    }

    private void HotY_ValueChanged(object? sender, EventArgs e)
    {
        if (_syncingHotspot || _selected == null)
        {
            return;
        }

        _selected.HotY = (ushort)_hotY.Value;
        _canvas.Hotspot = new Point(_canvas.Hotspot.X, (int)_hotY.Value);
    }

    private void SyncHotspotUI()
    {
        _syncingHotspot = true;
        try
        {
            if (_selected != null)
            {
                _hotX.Value = _selected.HotX;
                _hotY.Value = _selected.HotY;
            }
        }
        finally
        {
            _syncingHotspot = false;
        }
    }

    private void UpdateInkButton()
    {
        var c = _canvas.Ink;
        _inkButton.FillColors.Normal = c;
        _inkButton.FillColors.Hover = c;
        _inkButton.FillColors.Pressed = c;
    }

    private static void SetSwatch(XButton b, Color c)
    {
        b.FillColors.Normal = c;
        b.FillColors.Hover = c;
        b.FillColors.Pressed = c;
    }

    private void RebuildStrip()
    {
        _stripFlow.SuspendLayout();
        try
        {
            foreach (Control c in _stripFlow.Controls.Cast<Control>().ToList())
            {
                _stripFlow.Controls.Remove(c);
                c.Dispose();
            }

            var accent = ThemeManager.Current.Accent;
            foreach (var frame in _frames)
            {
                bool sel = frame == _selected;
                var cell = new XPanel
                {
                    Width = 82,
                    Height = 72,
                    Margin = new Padding(0, 0, 0, 6),
                    CornerRadius = 4,
                    BorderWidth = sel ? 1 : 0,
                    BorderColor = accent,
                    Padding = new Padding(4),
                };
                var pic = new XPictureBox
                {
                    Dock = DockStyle.Top,
                    Height = 48,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = frame.Bitmap,
                    Tag = frame,
                    BorderWidth = 0,
                };
                pic.MouseDown += FrameThumb_MouseDown;
                var lbl = new XLabel
                {
                    Dock = DockStyle.Bottom,
                    Height = 16,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Text = $"{frame.Width}×{frame.Height}",
                    Tag = frame,
                };
                lbl.MouseDown += FrameThumb_MouseDown;
                cell.Controls.Add(lbl);
                cell.Controls.Add(pic);
                _stripFlow.Controls.Add(cell);
            }
        }
        finally
        {
            _stripFlow.ResumeLayout();
        }
    }

    private void RefreshThumb(XIconFrame frame)
    {
        foreach (Control c in _stripFlow.Controls)
        {
            foreach (Control inner in c.Controls)
            {
                if (inner is XPictureBox pic && inner.Tag == frame)
                {
                    pic.Image = frame.Bitmap;
                }
            }
        }
    }
}
