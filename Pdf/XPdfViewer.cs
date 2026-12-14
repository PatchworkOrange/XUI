using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Text;
using XUI.Controls;
using XUI.Design;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Pdf;

[ToolboxItem(true)]
[DefaultEvent("PageChanged")]
[DefaultProperty("ZoomMode")]
[Designer(typeof(XSmartTagDesigner))]
[SmartTag(new string[] { "ZoomMode", "ShowToolbar", "ShowThumbnails", "NightMode", "ShowOpenButton", "AllowAnnotations", "ShowAnnotationBar", "AllowFormFilling", "HighlightFormFields", "AnnotationAuthor" })]
[Description("PDF viewer with thumbnails, zoom, rotate, night mode and printing.")]
public partial class XPdfViewer : XControl
{
    private PdfViewerTool _tool = PdfViewerTool.Select;

    private bool _allowAnnotations = true;

    private bool _allowForms = true;

    private bool _highlightFields = true;

    private bool _annotBar;

    private Color _highlightColor = DefaultHighlight;

    private Color _penColor = DefaultPen;

    private Color _noteColor = DefaultNote;

    private Color _textColor = DefaultText;

    private float _penWidth = 2f;

    private float _freeTextSize = 14f;

    private string _author = "";

    private string? _filePath;

    private static readonly Color DefaultHighlight = Color.FromArgb(255, 230, 0);

    private static readonly Color DefaultPen = Color.FromArgb(220, 38, 38);

    private static readonly Color DefaultNote = Color.FromArgb(255, 200, 0);

    private static readonly Color DefaultText = Color.FromArgb(30, 30, 30);

    private static readonly (string Name, Color Color)[] s_palette = new (string, Color)[8]
    {
        ("Yellow", Color.FromArgb(255, 230, 0)),
        ("Green", Color.FromArgb(74, 222, 128)),
        ("Blue", Color.FromArgb(96, 165, 250)),
        ("Pink", Color.FromArgb(244, 114, 182)),
        ("Orange", Color.FromArgb(251, 146, 60)),
        ("Red", Color.FromArgb(220, 38, 38)),
        ("Purple", Color.FromArgb(147, 51, 234)),
        ("Black", Color.FromArgb(30, 30, 30))
    };

    private readonly Dictionary<int, IReadOnlyList<PdfAnnotation>> _annots = new Dictionary<int, IReadOnlyList<PdfAnnotation>>();

    private readonly HashSet<int> _annotPending = new HashSet<int>();

    private int _annotsVersion;

    private readonly HashSet<(int, int, int)> _stale = new HashSet<(int, int, int)>();

    private int _renderVersion;

    private IReadOnlyList<PdfFormField> _fields = Array.Empty<PdfFormField>();

    private PdfAnnotation? _selectedAnnot;

    private PdfAnnotation? _hotAnnot;

    private PdfAnnotation? _pressAnnot;

    private (PdfFormField Field, PdfFieldWidget Widget)? _hotField;

    private (PdfFormField Field, PdfFieldWidget Widget)? _focusField;

    private int _drawPage = -1;

    private readonly List<PointF> _drawPoints = new List<PointF>();

    private PointF _drawStart;

    private PointF _drawEnd;

    private bool _drawing;

    private readonly TextBox _editor = new TextBox
    {
        Visible = false,
        BorderStyle = BorderStyle.None
    };

    private EditKind _editKind;

    private PdfAnnotation? _editAnnot;

    private string _editOriginal = "";

    private bool _committing;

    private static readonly (string Key, string Glyph, string Tip, PdfViewerTool Tool)[] s_tools = new (string, string, string, PdfViewerTool)[11]
    {
        ("tool_select", "E8B0", "Select (Esc)", PdfViewerTool.Select),
        ("tool_highlight", "E7E6", "Highlight text", PdfViewerTool.Highlight),
        ("tool_underline", "E8DC", "Underline text", PdfViewerTool.Underline),
        ("tool_strike", "EDE0", "Strike out text", PdfViewerTool.StrikeOut),
        ("tool_note", "E90A", "Sticky note", PdfViewerTool.Note),
        ("tool_text", "E8D2", "Text box", PdfViewerTool.FreeText),
        ("tool_ink", "EE56", "Draw", PdfViewerTool.Ink),
        ("tool_rect", "E739", "Rectangle", PdfViewerTool.Rectangle),
        ("tool_ellipse", "EA3A", "Ellipse", PdfViewerTool.Ellipse),
        ("tool_stamp", "E73E", "Stamp (Approved, Draft, Confidential…)", PdfViewerTool.Stamp),
        ("tool_sign", "E929", "Signature", PdfViewerTool.Signature)
    };

    private XPdfDocument? _doc;

    private bool _ownsDoc;

    private bool _showToolbar = true;

    private bool _showThumbs = true;

    private bool _night;

    private bool _showOpen = true;

    private PdfZoomMode _zoomMode = PdfZoomMode.FitWidth;

    private float _zoom = 1f;

    private int _rotation;

    private readonly XScrollBar _vbar = new XScrollBar
    {
        Orientation = Orientation.Vertical
    };

    private readonly XScrollBar _hbar = new XScrollBar
    {
        Orientation = Orientation.Horizontal
    };

    private readonly XScrollBar _thumbBar = new XScrollBar
    {
        Orientation = Orientation.Vertical
    };

    private readonly TextBox _pageBox = new TextBox
    {
        BorderStyle = BorderStyle.None,
        TextAlign = HorizontalAlignment.Center
    };

    private int _scrollX;

    private int _scrollY;

    private int _thumbScroll;

    private int _currentPage;

    private List<RectangleF> _layout = new List<RectangleF>();

    private SizeF _content;

    private readonly Dictionary<(int Page, int Width, int Rot), Bitmap> _cache = new Dictionary<(int, int, int), Bitmap>();

    private readonly LinkedList<(int, int, int)> _lru = new LinkedList<(int, int, int)>();

    private readonly HashSet<(int, int, int)> _pending = new HashSet<(int, int, int)>();

    private CancellationTokenSource _generation = new CancellationTokenSource();

    private long _cacheBytes;

    private string _status = "";

    private string _fileName = "";

    private readonly List<(string Key, Rectangle Bounds, string Glyph, string Tip)> _buttons = new List<(string, Rectangle, string, string)>();

    private string? _hotButton;

    private int _hotThumb = -1;

    private bool _panning;

    private Point _panStart;

    private int _panX;

    private int _panY;

    private XToolTip? _tip;

    private const long CacheBudget = 167772160L;

    private static readonly float[] s_steps = new float[14]
    {
        0.1f, 0.25f, 0.33f, 0.5f, 0.67f, 0.75f, 1f, 1.25f, 1.5f, 2f,
        3f, 4f, 6f, 8f
    };

    private static readonly ImageAttributes s_invert = MakeInvert();

    private AnnotDrag _annotDrag;

    private PdfAnnotation? _dragAnnot;

    private int _dragHandle;

    private PointF _dragFrom;

    private RectangleF _dragBounds;

    private string _stampLabel = "APPROVED";

    private Bitmap? _signature;

    private (int Page, PointF Point)? _placeAt;

    private readonly Dictionary<int, PdfPageText> _texts = new Dictionary<int, PdfPageText>();

    private readonly Dictionary<int, IReadOnlyList<PdfLink>> _links = new Dictionary<int, IReadOnlyList<PdfLink>>();

    private readonly HashSet<int> _textPending = new HashSet<int>();

    private readonly HashSet<int> _linkPending = new HashSet<int>();

    private readonly XTextBox _find = new XTextBox
    {
        PlaceholderText = "Find in document",
        ShowClearButton = true
    };

    private bool _findOpen;

    private bool _matchCase;

    private bool _wholeWord;

    private bool _searching;

    private bool _syncingFind;

    private IReadOnlyList<PdfSearchResult> _hits = Array.Empty<PdfSearchResult>();

    private int _hitIndex = -1;

    private CancellationTokenSource? _searchCts;

    private (int Page, int Index)? _selAnchor;

    private (int Page, int Index)? _selEnd;

    private bool _selecting;

    private bool _selectArmed;

    private Point _downAt;

    private PdfLink? _hotLink;

    private PdfLink? _pressedLink;

    private IReadOnlyList<PdfOutlineItem> _outline = Array.Empty<PdfOutlineItem>();

    private readonly HashSet<PdfOutlineItem> _expanded = new HashSet<PdfOutlineItem>(ReferenceEqualityComparer.Instance);

    private bool _outlineMode;

    private int _outlineScroll;

    private int _hotOutline = -1;

    private readonly List<(PdfOutlineItem Item, int Level)> _outlineRows = new List<(PdfOutlineItem, int)>();

    [Category("Annotations")]
    [DefaultValue(PdfViewerTool.Select)]
    [Description("What a click or drag on a page does.")]
    public PdfViewerTool Tool
    {
        get
        {
            return _tool;
        }
        set
        {
            if (!_allowAnnotations)
            {
                value = PdfViewerTool.Select;
            }

            if (_tool != value)
            {
                CommitEditor();
                _tool = value;
                if (value != PdfViewerTool.Select)
                {
                    SelectAnnotation(null);
                }

                Invalidate();
                ToolChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    [Category("Annotations")]
    [DefaultValue(true)]
    [Description("Lets the user add, recolor and delete annotations.")]
    public bool AllowAnnotations
    {
        get
        {
            return _allowAnnotations;
        }
        set
        {
            _allowAnnotations = value;
            if (!value)
            {
                Tool = PdfViewerTool.Select;
                _annotBar = false;
            }

            Relayout(keepPage: true);
        }
    }

    [Category("Annotations")]
    [DefaultValue(true)]
    [Description("Lets the user fill in the document's form fields.")]
    public bool AllowFormFilling
    {
        get
        {
            return _allowForms;
        }
        set
        {
            _allowForms = value;
            CommitEditor();
            Invalidate();
        }
    }

    [Category("Annotations")]
    [DefaultValue(true)]
    [Description("Tints fillable form fields so they're easy to find.")]
    public bool HighlightFormFields
    {
        get
        {
            return _highlightFields;
        }
        set
        {
            _highlightFields = value;
            Invalidate();
        }
    }

    [Category("Annotations")]
    [DefaultValue(false)]
    [Description("Shows the annotation toolbar (tools, color, undo, save).")]
    public bool ShowAnnotationBar
    {
        get
        {
            return _annotBar;
        }
        set
        {
            _annotBar = value && _allowAnnotations;
            if (!_annotBar)
            {
                Tool = PdfViewerTool.Select;
            }

            Relayout(keepPage: true);
        }
    }

    [Category("Annotations")]
    public Color HighlightColor
    {
        get
        {
            return _highlightColor;
        }
        set
        {
            _highlightColor = value;
            Invalidate();
        }
    }

    [Category("Annotations")]
    [Description("Ink, rectangles, ellipses, underline and strikeout.")]
    public Color PenColor
    {
        get
        {
            return _penColor;
        }
        set
        {
            _penColor = value;
            Invalidate();
        }
    }

    [Category("Annotations")]
    public Color NoteColor
    {
        get
        {
            return _noteColor;
        }
        set
        {
            _noteColor = value;
            Invalidate();
        }
    }

    [Category("Annotations")]
    [Description("Text boxes typed on the page.")]
    public Color TextColor
    {
        get
        {
            return _textColor;
        }
        set
        {
            _textColor = value;
            Invalidate();
        }
    }

    [Category("Annotations")]
    [DefaultValue(2f)]
    [Description("Pen width in DIPs (ink and shapes).")]
    public float PenWidth
    {
        get
        {
            return _penWidth;
        }
        set
        {
            _penWidth = Math.Clamp(value, 0.5f, 24f);
        }
    }

    [Category("Annotations")]
    [DefaultValue(14f)]
    [Description("Font size in points for text boxes.")]
    public float FreeTextFontSize
    {
        get
        {
            return _freeTextSize;
        }
        set
        {
            _freeTextSize = Math.Clamp(value, 6f, 72f);
        }
    }

    [Category("Annotations")]
    [DefaultValue("")]
    [Description("Author written into new annotations. Empty = the Windows user name.")]
    public string AnnotationAuthor
    {
        get
        {
            return _author;
        }
        set
        {
            _author = value ?? "";
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PdfAnnotation? SelectedAnnotation
    {
        get
        {
            return _selectedAnnot;
        }
        set
        {
            SelectAnnotation(value);
        }
    }

    [Browsable(false)]
    public IReadOnlyList<PdfFormField> FormFields => _fields;

    [Browsable(false)]
    public bool IsModified => _doc?.IsModified ?? false;

    [Browsable(false)]
    public bool CanUndo => _doc?.CanUndo ?? false;

    [Browsable(false)]
    public bool CanRedo => _doc?.CanRedo ?? false;

    [Browsable(false)]
    public string? FilePath => _filePath;

    private string Author => (_author.Length > 0) ? _author : Environment.UserName;

    private bool IsMarkupTool
    {
        get
        {
            PdfViewerTool tool = _tool;
            if ((uint)(tool - 1) <= 3u)
            {
                return true;
            }

            return false;
        }
    }

    private int AnnotBarH => (_annotBar && _allowAnnotations && _doc != null) ? S(40) : 0;

    protected override Size DefaultSize => new Size(640, 520);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XPdfDocument? Document => _doc;

    [Browsable(false)]
    public int PageCount => _doc?.PageCount ?? 0;

    [Browsable(false)]
    public string FileName => _fileName;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CurrentPage
    {
        get
        {
            return _currentPage;
        }
        set
        {
            GoToPage(value);
        }
    }

    [Category("Behavior")]
    [DefaultValue(PdfZoomMode.FitWidth)]
    public PdfZoomMode ZoomMode
    {
        get
        {
            return _zoomMode;
        }
        set
        {
            _zoomMode = value;
            Relayout(keepPage: true);
        }
    }

    [Category("Behavior")]
    [DefaultValue(1f)]
    public float Zoom
    {
        get
        {
            return _zoom;
        }
        set
        {
            _zoomMode = PdfZoomMode.Custom;
            SetZoom(value, null);
        }
    }

    [Category("Behavior")]
    [DefaultValue(0)]
    [Description("Clockwise rotation: 0, 90, 180 or 270.")]
    public int Rotation
    {
        get
        {
            return _rotation;
        }
        set
        {
            _rotation = (value / 90 % 4 + 4) % 4 * 90;
            Relayout(keepPage: true);
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowToolbar
    {
        get
        {
            return _showToolbar;
        }
        set
        {
            _showToolbar = value;
            Relayout(keepPage: true);
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowThumbnails
    {
        get
        {
            return _showThumbs;
        }
        set
        {
            _showThumbs = value;
            Relayout(keepPage: true);
        }
    }

    [Category("Appearance")]
    [DefaultValue(false)]
    [Description("Inverted pages for reading in the dark.")]
    public bool NightMode
    {
        get
        {
            return _night;
        }
        set
        {
            _night = value;
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DefaultValue(true)]
    public bool ShowOpenButton
    {
        get
        {
            return _showOpen;
        }
        set
        {
            _showOpen = value;
            Relayout(keepPage: true);
        }
    }

    private int ToolbarH => (_showToolbar ? S(44) : 0) + ((_findOpen && _doc != null) ? S(40) : 0) + AnnotBarH;

    private int ThumbW => (_showThumbs && _doc != null) ? S(150) : 0;

    private int BarW => S(12);

    private Rectangle View => Rectangle.FromLTRB(ThumbW, ToolbarH, Width - (_vbar.Visible ? BarW : 0), Height - (_hbar.Visible ? BarW : 0));

    private float Dpi => (float)DeviceDpi / 96f;

    private int Gap => S(16);

    private bool Swapped
    {
        get
        {
            int rotation = _rotation;
            return rotation == 90 || rotation == 270;
        }
    }

    private int ThumbWidthPx => S(108);

    public static IReadOnlyList<string> StandardStamps { get; } = new string[10] {
        "APPROVED",
        "REVIEWED",
        "FINAL",
        "COMPLETED",
        "REJECTED",
        "VOID",
        "CONFIDENTIAL",
        "DRAFT",
        "FOR COMMENT",
        "NOT APPROVED" };

    [Category("Annotations")]
    [DefaultValue("APPROVED")]
    [Description("The text the stamp tool puts down (\"APPROVED\", \"DRAFT\", or your own).")]
    public string StampLabel
    {
        get
        {
            return _stampLabel;
        }
        set
        {
            _stampLabel = (string.IsNullOrWhiteSpace(value) ? "APPROVED" : value.Trim());
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? Signature
    {
        get
        {
            return _signature;
        }
        set
        {
            _signature = value;
            Invalidate();
        }
    }

    [Browsable(false)]
    public IReadOnlyList<PdfSearchResult> SearchResults => _hits;

    [Browsable(false)]
    public int CurrentSearchResult => _hitIndex;

    [Browsable(false)]
    public IReadOnlyList<PdfOutlineItem> Outline => _outline;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowOutline
    {
        get
        {
            return _outlineMode;
        }
        set
        {
            _outlineMode = value && _outline.Count > 0;
            Relayout(keepPage: true);
        }
    }

    [Browsable(false)]
    public bool HasSelection
    {
        get
        {
            int result;
            if (_selAnchor.HasValue && _selEnd.HasValue)
            {
                (int, int)? selAnchor = _selAnchor;
                (int, int)? selEnd = _selEnd;
                bool hasValue = selAnchor.HasValue;
                if (hasValue != selEnd.HasValue)
                {
                    result = 1;
                }
                else if (!hasValue)
                {
                    result = 0;
                }
                else
                {
                    (int, int) valueOrDefault = selAnchor.GetValueOrDefault();
                    (int, int) valueOrDefault2 = selEnd.GetValueOrDefault();
                    result = ((valueOrDefault.Item1 != valueOrDefault2.Item1 || valueOrDefault.Item2 != valueOrDefault2.Item2) ? 1 : 0);
                }
            }
            else
            {
                result = 0;
            }

            return (byte)result != 0;
        }
    }

    private int SideHeaderH => (ThumbW > 0 && _outline.Count > 0) ? S(40) : 0;

    private int OutlineRowH => S(30);

    private int OutlineTop => ToolbarH + SideHeaderH;

    public event EventHandler? ToolChanged;

    public event EventHandler? SelectedAnnotationChanged;

    public event EventHandler<PdfDocumentChangedEventArgs>? DocumentChanged;

    public event EventHandler? DocumentLoaded;

    public event EventHandler? PageChanged;

    public event EventHandler? ZoomChanged;

    public event EventHandler<PdfPasswordEventArgs>? PasswordRequested;

    public event EventHandler<ThreadExceptionEventArgs>? LoadFailed;

    public event EventHandler? SearchCompleted;

    public event EventHandler? SelectionChanged;

    public event EventHandler<PdfLinkEventArgs>? LinkClicked;

    private bool ShouldSerializeHighlightColor()
    {
        return _highlightColor != DefaultHighlight;
    }

    private void ResetHighlightColor()
    {
        HighlightColor = DefaultHighlight;
    }

    private bool ShouldSerializePenColor()
    {
        return _penColor != DefaultPen;
    }

    private void ResetPenColor()
    {
        PenColor = DefaultPen;
    }

    private bool ShouldSerializeNoteColor()
    {
        return _noteColor != DefaultNote;
    }

    private void ResetNoteColor()
    {
        NoteColor = DefaultNote;
    }

    private bool ShouldSerializeTextColor()
    {
        return _textColor != DefaultText;
    }

    private void ResetTextColor()
    {
        TextColor = DefaultText;
    }

    public async Task UndoAsync()
    {
        CommitEditor();
        if (_doc != null)
        {
            await Guard(_doc.UndoAsync);
        }
    }

    public async Task RedoAsync()
    {
        CommitEditor();
        if (_doc != null)
        {
            await Guard(_doc.RedoAsync);
        }
    }

    public async Task<bool> SaveAsync()
    {
        CommitEditor();
        if (_doc == null)
        {
            return false;
        }

        if (_filePath == null)
        {
            return await SaveWithDialogAsync();
        }

        await SaveAsAsync(_filePath);
        return true;
    }

    public async Task SaveAsAsync(string path)
    {
        CommitEditor();
        if (_doc != null)
        {
            await _doc.SaveAsync(path);
            _filePath = path;
            _fileName = Path.GetFileName(path);
            Invalidate();
        }
    }

    public async Task<bool> SaveWithDialogAsync()
    {
        if (_doc == null)
        {
            return false;
        }

        using SaveFileDialog d = new SaveFileDialog
        {
            Filter = "PDF documents|*.pdf",
            FileName = ((_fileName.Length > 0) ? _fileName : "document.pdf"),
            OverwritePrompt = true
        };
        if (d.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return false;
        }

        await SaveAsAsync(d.FileName);
        return true;
    }

    public async Task MarkSelectionAsync(PdfAnnotationKind kind)
    {
        bool flag = _doc == null || !HasSelection;
        bool flag2 = flag;
        if (!flag2)
        {
            bool flag3 = (uint)kind <= 3u;
            flag2 = !flag3;
        }

        if (flag2)
        {
            return;
        }

        ((int, int), (int, int)) tuple = Ordered();
        (int Page, int Index) a = tuple.Item1;
        (int Page, int Index) b = tuple.Item2;
        List<PdfAnnotation> list = new List<PdfAnnotation>();
        var (p, _) = a;
        for (; p <= b.Page; p++)
        {
            if (_texts.TryGetValue(p, out PdfPageText text))
            {
                int start = ((p == a.Page) ? a.Index : 0);
                int end = ((p == b.Page) ? b.Index : text.Text.Length);
                List<RectangleF> quads = MergeLines(text.RangeBounds(start, end - start));
                if (quads.Count != 0)
                {
                    Color color = ((kind == PdfAnnotationKind.Highlight) ? _highlightColor : _penColor);
                    list.Add(new PdfAnnotation
                    {
                        Kind = kind,
                        Page = p,
                        Quads = quads,
                        Bounds = quads.Aggregate(RectangleF.Union),
                        Color = color,
                        Author = Author,
                        Contents = text.Text.Substring(start, end - start).Replace('\n', ' ').Trim()
                    });
                    text = null;
                }
            }
        }

        ClearSelection();
        if (list.Count > 0)
        {
            await Guard(() => _doc.AddAnnotationsAsync(list));
        }
    }

    public async Task DeleteSelectedAnnotationAsync()
    {
        PdfAnnotation a = default;
        int num;
        if (_doc != null)
        {
            a = _selectedAnnot;
            num = (((object)a == null || !a.IsEditable) ? 1 : 0);
        }
        else
        {
            num = 1;
        }

        if (num == 0)
        {
            SelectAnnotation(null);
            await Guard(() => _doc.RemoveAnnotationAsync(a));
        }
    }

    public void FocusField(string name)
    {
        PdfFormField pdfFormField = _fields.FirstOrDefault((PdfFormField x) => x.Name == name);
        if (!(pdfFormField == null) && pdfFormField.Widgets.Count != 0 && pdfFormField.IsFillable && _allowForms)
        {
            PdfFieldWidget pdfFieldWidget = pdfFormField.Widgets[0];
            _focusField = (pdfFormField, pdfFieldWidget);
            ScrollIntoView(pdfFieldWidget.Page, pdfFieldWidget.Bounds);
            if (pdfFormField.Kind == PdfFieldKind.Text || pdfFormField.IsEditable)
            {
                OpenFieldEditor(pdfFormField, pdfFieldWidget);
                return;
            }

            Focus();
            Invalidate();
        }
    }

    public IReadOnlyList<PdfAnnotation> GetPageAnnotations(int page)
    {
        IReadOnlyList<PdfAnnotation> result;
        if (!_annots.TryGetValue(page, out IReadOnlyList<PdfAnnotation> value))
        {
            IReadOnlyList<PdfAnnotation> readOnlyList = Array.Empty<PdfAnnotation>();
            result = readOnlyList;
        }
        else
        {
            result = value;
        }

        return result;
    }

    private void HookDocument(XPdfDocument? doc, bool attach)
    {
        if (doc != null)
        {
            if (attach)
            {
                doc.Changed += OnDocumentChanged;
                LoadFields();
            }
            else
            {
                doc.Changed -= OnDocumentChanged;
            }
        }
    }

    private void ResetAnnotationState()
    {
        CancelEditor();
        _annots.Clear();
        _annotPending.Clear();
        _stale.Clear();
        _fields = Array.Empty<PdfFormField>();
        _selectedAnnot = (_hotAnnot = (_pressAnnot = null));
        _hotField = (_focusField = null);
        _drawing = false;
        _drawPoints.Clear();
    }

    private void OnDocumentChanged(object? sender, PdfDocumentChangedEventArgs e)
    {
        if (InvokeRequired)
        {
            BeginInvokeSafe(() =>
            {
                OnDocumentChanged(sender, e);
            });
        }
        else
        {
            if (sender != _doc)
            {
                return;
            }

            IReadOnlyCollection<int> readOnlyCollection = e.Pages ?? Enumerable.Range(0, PageCount).ToList();
            foreach (var key in _cache.Keys)
            {
                if (readOnlyCollection.Contains(key.Page))
                {
                    _stale.Add(key);
                }
            }

            _renderVersion++;
            _pending.Clear();
            _annotsVersion++;
            foreach (int item in readOnlyCollection)
            {
                _annots.Remove(item);
                _annotPending.Remove(item);
            }

            LoadFields();
            Invalidate();
            DocumentChanged?.Invoke(this, e);
        }
    }

    private async void LoadFields()
    {
        XPdfDocument doc = _doc;
        if (doc == null)
        {
            return;
        }

        IReadOnlyList<PdfFormField> fields = await doc.GetFormFieldsAsync();
        if (_doc == doc)
        {
            _fields = fields;
            (PdfFormField, PdfFieldWidget)? focusField = _focusField;
            (PdfFormField Field, PdfFieldWidget Widget) ff = default;
            int num;
            if (focusField.HasValue)
            {
                ff = focusField.GetValueOrDefault();
                num = 1;
            }
            else
            {
                num = 0;
            }

            if (num != 0)
            {
                _focusField = Find(ff.Field.Name, ff.Widget);
            }

            Invalidate();
        }
    }

    private (PdfFormField, PdfFieldWidget)? Find(string name, PdfFieldWidget w)
    {
        PdfFormField pdfFormField = _fields.FirstOrDefault((PdfFormField x) => x.Name == name);
        PdfFieldWidget pdfFieldWidget = pdfFormField?.Widgets.FirstOrDefault((PdfFieldWidget x) => x.Page == w.Page
            && x.Bounds == w.Bounds);
        return (pdfFormField != null && pdfFieldWidget != null)
            ? new (PdfFormField, PdfFieldWidget)?((pdfFormField, pdfFieldWidget))
            : (((PdfFormField, PdfFieldWidget)?)null);
    }

    private void EnsureAnnots(int page)
    {
        if (_doc == null || _annots.ContainsKey(page) || !_annotPending.Add(page))
        {
            return;
        }

        XPdfDocument doc = _doc;
        int version = _annotsVersion;
        doc.GetAnnotationsAsync(page).ContinueWith((Task<IReadOnlyList<PdfAnnotation>> t) =>
        {
            if (t.Status == TaskStatus.RanToCompletion)
            {
                BeginInvokeSafe(() =>
                {
                    _annotPending.Remove(page);
                    if (_doc == doc)
                    {
                        if (version != _annotsVersion)
                        {
                            Invalidate();
                        }
                        else
                        {
                            _annots[page] = t.Result;
                            PdfAnnotation sel = _selectedAnnot;
                            if ((object)sel != null && sel.Page == page)
                            {
                                _selectedAnnot = t.Result.FirstOrDefault((PdfAnnotation a) => a.Ref?.Num == sel.Ref?.Num);
                            }

                            Invalidate();
                        }
                    }
                });
            }
        }, TaskScheduler.Default);
    }

    private async Task Guard(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex) when ((ex is InvalidOperationException
            || ex is NotSupportedException
            || ex is ArgumentException
            || ex is IOException
            || ex is UnauthorizedAccessException
            || ex is KeyNotFoundException)
            ? true
            : false)
        {
            _status = ex.Message;
            Invalidate();
        }
    }

    private PdfAnnotation? AnnotationAt(Point p)
    {
        (int, PointF)? tuple = PagePoint(p, nearest: false);
        if (tuple.HasValue)
        {
            (int Page, PointF Point) pp = tuple.GetValueOrDefault();
            if (_annots.TryGetValue(pp.Page, out IReadOnlyList<PdfAnnotation> value))
            {
                float num = 4f / Math.Max(0.1f, PageScale(pp.Page));
                for (int num2 = value.Count - 1; num2 >= 0; num2--)
                {
                    PdfAnnotation pdfAnnotation = value[num2];
                    if (pdfAnnotation.IsEditable)
                    {
                        switch (pdfAnnotation.Kind)
                        {
                            case PdfAnnotationKind.Highlight:
                            case PdfAnnotationKind.Underline:
                            case PdfAnnotationKind.StrikeOut:
                            case PdfAnnotationKind.Squiggly:
                                {
                                    IReadOnlyList<RectangleF> source;
                                    if (pdfAnnotation.Quads.Count <= 0)
                                    {
                                        IReadOnlyList<RectangleF> readOnlyList = (new RectangleF[] { pdfAnnotation.Bounds });
                                        source = readOnlyList;
                                    }
                                    else
                                    {
                                        source = pdfAnnotation.Quads;
                                    }

                                    if (source.Any((RectangleF q) => q.Contains(pp.Point)))
                                    {
                                        return pdfAnnotation;
                                    }

                                    break;
                                }

                            case PdfAnnotationKind.Ink:
                            case PdfAnnotationKind.Line:
                                foreach (IReadOnlyList<PointF> path in pdfAnnotation.Paths)
                                {
                                    for (int i = 0; i < path.Count; i++)
                                    {
                                        if (DistToSegment(
                                            pp.Point,
                                            path[i],
                                            path[Math.Min(i + 1, path.Count - 1)]) <= pdfAnnotation.LineWidth / 2f + num)
                                        {
                                            return pdfAnnotation;
                                        }
                                    }
                                }

                                break;
                            case PdfAnnotationKind.Rectangle:
                            case PdfAnnotationKind.Ellipse:
                                {
                                    RectangleF rectangleF = RectangleF.Inflate(pdfAnnotation.Bounds, num, num);
                                    RectangleF rectangleF2 = RectangleF.Inflate(
                                        pdfAnnotation.Bounds,
                                        0f - pdfAnnotation.LineWidth - num,
                                        0f - pdfAnnotation.LineWidth - num);
                                    if (rectangleF.Contains(pp.Point)
                                        && (rectangleF2.Width <= 0f || rectangleF2.Height <= 0f || !rectangleF2.Contains(pp.Point)))
                                    {
                                        return pdfAnnotation;
                                    }

                                    break;
                                }

                            default:
                                if (RectangleF.Inflate(pdfAnnotation.Bounds, num, num).Contains(pp.Point))
                                {
                                    return pdfAnnotation;
                                }

                                break;
                        }
                    }
                }

                return null;
            }
        }

        return null;
    }

    private static float DistToSegment(PointF p, PointF a, PointF b)
    {
        float num = b.X - a.X;
        float num2 = b.Y - a.Y;
        float num3 = num * num + num2 * num2;
        float num4 = ((num3 < 1E-06f) ? 0f : Math.Clamp(((p.X - a.X) * num + (p.Y - a.Y) * num2) / num3, 0f, 1f));
        float num5 = a.X + num4 * num - p.X;
        float num6 = a.Y + num4 * num2 - p.Y;
        return MathF.Sqrt(num5 * num5 + num6 * num6);
    }

    private (PdfFormField Field, PdfFieldWidget Widget)? FieldAt(Point p)
    {
        if (_allowForms)
        {
            (int, PointF)? tuple = PagePoint(p, nearest: false);
            (int, PointF) valueOrDefault = default;
            int num;
            if (tuple.HasValue)
            {
                valueOrDefault = tuple.GetValueOrDefault();
                num = 1;
            }
            else
            {
                num = 0;
            }

            if (num != 0)
            {
                foreach (PdfFormField field in _fields)
                {
                    foreach (PdfFieldWidget widget in field.Widgets)
                    {
                        if (widget.Page == valueOrDefault.Item1 && widget.Bounds.Contains(valueOrDefault.Item2))
                        {
                            return (field, widget);
                        }
                    }
                }

                return null;
            }
        }

        return null;
    }

    private float PageScale(int page)
    {
        return (page >= 0 && page < _layout.Count) ? (PageRect(page).Width / DisplaySize(page).Width) : 1f;
    }

    private static List<RectangleF> MergeLines(List<RectangleF> rects)
    {
        List<RectangleF> list = new List<RectangleF>();
        foreach (RectangleF r in rects.Where((RectangleF rectangleF) => rectangleF.Width > 0f && rectangleF.Height > 0f))
        {
            int num = list.FindIndex((RectangleF l) => Math.Abs((l.Top + l.Bottom) / 2f - (r.Top + r.Bottom) / 2f) < Math.Min(
                l.Height,
                r.Height) / 2f);
            if (num >= 0)
            {
                list[num] = RectangleF.Union(list[num], r);
            }
            else
            {
                list.Add(r);
            }
        }

        return list;
    }

    private bool AnnotMouseMove(MouseEventArgs e)
    {
        if (_doc == null)
        {
            return false;
        }

        if (DragMouseMove(e))
        {
            return true;
        }

        TrackPlacement(e);
        if (_drawing)
        {
            (int, PointF)? tuple = PagePoint(e.Location, nearest: true);
            if (tuple.HasValue)
            {
                (int, PointF) valueOrDefault = tuple.GetValueOrDefault();
                if (valueOrDefault.Item1 == _drawPage)
                {
                    PointF pointF = ClampToPage(valueOrDefault.Item1, valueOrDefault.Item2);
                    if (_tool == PdfViewerTool.Ink)
                    {
                        List<PointF> drawPoints = _drawPoints;
                        PointF pointF2 = drawPoints[drawPoints.Count - 1];
                        float num = 1.5f / Math.Max(0.1f, PageScale(valueOrDefault.Item1));
                        if (Math.Abs(pointF.X - pointF2.X) + Math.Abs(pointF.Y - pointF2.Y) >= num)
                        {
                            _drawPoints.Add(pointF);
                        }
                    }

                    _drawEnd = pointF;
                    Invalidate();
                }
            }

            return true;
        }

        if (!View.Contains(e.Location))
        {
            SetHot(null, null);
            return false;
        }

        if (_tool != PdfViewerTool.Select)
        {
            if (IsMarkupTool)
            {
                Cursor = Cursors.IBeam;
                return !_selectArmed && !_selecting;
            }

            Cursor = Cursors.Cross;
            return true;
        }

        int num2 = HandleAt(e.Location);
        if (num2 >= 0)
        {
            Cursor = ((num2 == 0 || num2 == 3) ? Cursors.SizeNWSE : Cursors.SizeNESW);
            return true;
        }

        (PdfFormField, PdfFieldWidget)? field = FieldAt(e.Location);
        PdfAnnotation pdfAnnotation = ((!field.HasValue) ? AnnotationAt(e.Location) : null);
        SetHot(pdfAnnotation, field);
        if (field.HasValue)
        {
            (PdfFormField, PdfFieldWidget) valueOrDefault2 = field.GetValueOrDefault();
            if (valueOrDefault2.Item1.IsFillable)
            {
                Cursor = ((valueOrDefault2.Item1.Kind == PdfFieldKind.Text || valueOrDefault2.Item1.IsEditable)
                    ? Cursors.IBeam
                    : Cursors.Hand);
                return true;
            }
        }

        if (pdfAnnotation != null && !pdfAnnotation.IsTextMarkup)
        {
            Cursor = Cursors.Hand;
            return true;
        }

        return false;
    }

    private void SetHot(PdfAnnotation? annot, (PdfFormField, PdfFieldWidget)? field)
    {
        if ((object)annot == _hotAnnot && object.Equals(field, _hotField))
        {
            return;
        }

        _hotAnnot = annot;
        _hotField = field;
        Invalidate();
        Point point = PointToClient(Control.MousePosition);
        if ((object)annot != null)
        {
            if ((annot.Contents.Length > 0 || annot.Author.Length > 0) && annot.Kind != PdfAnnotationKind.FreeText)
            {
                string text;
                if (annot.Author.Length <= 0)
                {
                    text = "";
                }
                else
                {
                    string author = annot.Author;
                    DateTime? modified = annot.Modified;
                    string text2;
                    if (modified.HasValue)
                    {
                        DateTime valueOrDefault = modified.GetValueOrDefault();
                        text2 = $" · {valueOrDefault:g}";
                    }
                    else
                    {
                        text2 = "";
                    }

                    text = author + text2 + "\n";
                }

                string text3 = text + annot.Contents;
                (_tip ?? (_tip = new XToolTip())).ShowAt(text3.Trim(), this, new Point(point.X + S(14), point.Y + S(18)), 6000);
                return;
            }
        }

        if (field.HasValue)
        {
            (PdfFormField, PdfFieldWidget) valueOrDefault2 = field.GetValueOrDefault();
            if (valueOrDefault2.Item1.ToolTip.Length > 0)
            {
                (_tip ?? (_tip = new XToolTip())).ShowAt(
                    valueOrDefault2.Item1.ToolTip,
                    this,
                    new Point(point.X + S(14), point.Y + S(18)),
                    4000);
                return;
            }
        }

        if (_hotLink == null)
        {
            _tip?.Hide(this);
        }
    }

    private PointF ClampToPage(int page, PointF p)
    {
        SizeF sizeF = _doc.PageSizes[page];
        return new PointF(Math.Clamp(p.X, 0f, sizeF.Width), Math.Clamp(p.Y, 0f, sizeF.Height));
    }

    private bool AnnotMouseDown(MouseEventArgs e)
    {
        if (_doc == null || !View.Contains(e.Location))
        {
            return false;
        }

        CommitEditor();
        (int, PointF)? tuple = PagePoint(e.Location, nearest: false);
        if (tuple.HasValue)
        {
            (int, PointF) valueOrDefault = tuple.GetValueOrDefault();
            if (true)
            {
                switch (_tool)
                {
                    case PdfViewerTool.Select:
                        {
                            int num3 = HandleAt(e.Location);
                            if (num3 >= 0 && _selectedAnnot != null)
                            {
                                ArmDrag(_selectedAnnot, valueOrDefault.Item2, num3);
                                return true;
                            }

                            (PdfFormField, PdfFieldWidget)? tuple3 = FieldAt(e.Location);
                            if (tuple3.HasValue)
                            {
                                (PdfFormField, PdfFieldWidget) valueOrDefault2 = tuple3.GetValueOrDefault();
                                if (true)
                                {
                                    SelectAnnotation(null);
                                    if (valueOrDefault2.Item1.IsFillable)
                                    {
                                        ActivateField(valueOrDefault2.Item1, valueOrDefault2.Item2);
                                        return true;
                                    }

                                    return false;
                                }
                            }

                            _focusField = null;
                            PdfAnnotation pdfAnnotation = AnnotationAt(e.Location);
                            if (pdfAnnotation != null && !pdfAnnotation.IsTextMarkup)
                            {
                                SelectAnnotation(pdfAnnotation);
                                if (e.Clicks >= 2)
                                {
                                    PdfAnnotationKind kind = pdfAnnotation.Kind;
                                    if (kind == PdfAnnotationKind.Note || kind == PdfAnnotationKind.FreeText)
                                    {
                                        OpenAnnotationEditor(pdfAnnotation);
                                        goto IL_0209;
                                    }
                                }

                                if (pdfAnnotation.IsMovable && e.Button == MouseButtons.Left)
                                {
                                    ArmDrag(pdfAnnotation, valueOrDefault.Item2, -1);
                                }

                                goto IL_0209;
                            }

                            _pressAnnot = pdfAnnotation;
                            if (pdfAnnotation == null)
                            {
                                SelectAnnotation(null);
                            }

                            return false;
                        }

                    case PdfViewerTool.Highlight:
                    case PdfViewerTool.Underline:
                    case PdfViewerTool.StrikeOut:
                    case PdfViewerTool.Squiggly:
                        {
                            if (!_texts.TryGetValue(valueOrDefault.Item1, out PdfPageText value))
                            {
                                EnsureText(valueOrDefault.Item1);
                                return true;
                            }

                            int num2 = value.HitTest(valueOrDefault.Item2);
                            if (num2 < 0)
                            {
                                return true;
                            }

                            _selAnchor = (_selEnd = (valueOrDefault.Item1, num2));
                            _selectArmed = true;
                            _downAt = e.Location;
                            Capture = true;
                            Invalidate();
                            return true;
                        }

                    case PdfViewerTool.Note:
                        {
                            float num = 26f;
                            PointF pointF = ClampToPage(valueOrDefault.Item1, valueOrDefault.Item2);
                            SizeF sizeF = _doc.PageSizes[valueOrDefault.Item1];
                            RectangleF bounds = new RectangleF(
                                Math.Min(pointF.X, sizeF.Width - num),
                                Math.Min(pointF.Y, sizeF.Height - num),
                                num,
                                num);
                            OpenAnnotationEditor(new PdfAnnotation
                            {
                                Kind = PdfAnnotationKind.Note,
                                Page = valueOrDefault.Item1,
                                Bounds = bounds,
                                Color = _noteColor,
                                Author = Author
                            });
                            return true;
                        }

                    default:
                        {
                            _drawing = true;
                            (_drawPage, _) = valueOrDefault;
                            _drawPoints.Clear();
                            _drawStart = (_drawEnd = ClampToPage(valueOrDefault.Item1, valueOrDefault.Item2));
                            _drawPoints.Add(_drawStart);
                            Capture = true;
                            return true;
                        }

                    IL_0209:
                        return true;
                }
            }
        }

        if (_tool == PdfViewerTool.Select)
        {
            SelectAnnotation(null);
        }

        return false;
    }

    private void AnnotMouseUp(MouseEventArgs e)
    {
        if (_doc == null || DragMouseUp())
        {
            return;
        }

        if (_drawing)
        {
            _drawing = false;
            Capture = false;
            int page = _drawPage;
            RectangleF r = RectangleF.FromLTRB(
                Math.Min(_drawStart.X, _drawEnd.X),
                Math.Min(_drawStart.Y, _drawEnd.Y),
                Math.Max(_drawStart.X, _drawEnd.X),
                Math.Max(_drawStart.Y, _drawEnd.Y));
            switch (_tool)
            {
                case PdfViewerTool.Ink:
                    if (_drawPoints.Count > 0)
                    {
                        List<PointF> path = _drawPoints.ToList();
                        Guard(() => _doc.AddAnnotationAsync(new PdfAnnotation
                        {
                            Kind = PdfAnnotationKind.Ink,
                            Page = page,
                            Paths = new IReadOnlyList<PointF>[] { path },
                            Color = _penColor,
                            LineWidth = _penWidth,
                            Author = Author
                        }));
                    }

                    break;
                case PdfViewerTool.Rectangle:
                case PdfViewerTool.Ellipse:
                    if (r.Width >= 4f && r.Height >= 4f)
                    {
                        Guard(() => _doc.AddAnnotationAsync(new PdfAnnotation
                        {
                            Kind = ((_tool == PdfViewerTool.Rectangle) ? PdfAnnotationKind.Rectangle : PdfAnnotationKind.Ellipse),
                            Page = page,
                            Bounds = r,
                            Color = _penColor,
                            LineWidth = _penWidth,
                            Author = Author
                        }));
                    }

                    break;
                case PdfViewerTool.Stamp:
                case PdfViewerTool.Signature:
                    PlaceAt(page, r, _drawStart);
                    break;
                case PdfViewerTool.FreeText:
                    if (r.Width < 20f || r.Height < 12f)
                    {
                        SizeF sizeF = _doc.PageSizes[page];
                        r = new RectangleF(
                            Math.Min(_drawStart.X, sizeF.Width - 240f),
                            Math.Min(_drawStart.Y, sizeF.Height - 48f),
                            240f,
                            Math.Max(32f, _freeTextSize * 96f / 72f * 2.4f));
                    }

                    OpenAnnotationEditor(new PdfAnnotation
                    {
                        Kind = PdfAnnotationKind.FreeText,
                        Page = page,
                        Bounds = r,
                        Color = _textColor,
                        FontSize = _freeTextSize,
                        Author = Author
                    });
                    break;
            }

            _drawPoints.Clear();
            Invalidate();
            return;
        }

        if (IsMarkupTool && HasSelection)
        {
            PdfViewerTool tool = _tool;
            if (1 == 0)
            {
            }

            PdfAnnotationKind pdfAnnotationKind = tool switch
            {
                PdfViewerTool.Underline => PdfAnnotationKind.Underline,
                PdfViewerTool.StrikeOut => PdfAnnotationKind.StrikeOut,
                PdfViewerTool.Squiggly => PdfAnnotationKind.Squiggly,
                _ => PdfAnnotationKind.Highlight,
            };
            if (1 == 0)
            {
            }

            PdfAnnotationKind kind = pdfAnnotationKind;
            MarkSelectionAsync(kind);
            return;
        }

        PdfAnnotation pressAnnot = _pressAnnot;
        if ((object)pressAnnot != null)
        {
            _pressAnnot = null;
            if (Math.Abs(e.X - _downAt.X) < 4
                && Math.Abs(e.Y - _downAt.Y) < 4
                && !HasSelection
                && (object)AnnotationAt(e.Location) == pressAnnot)
            {
                SelectAnnotation(pressAnnot);
            }
        }
    }

    private void SelectAnnotation(PdfAnnotation? a)
    {
        if ((object)a != _selectedAnnot)
        {
            _selectedAnnot = a;
            Invalidate();
            SelectedAnnotationChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool AnnotContextMenu(Point at)
    {
        if (_doc != null && _tool == PdfViewerTool.Select)
        {
            PdfAnnotation a = AnnotationAt(at);
            if ((object)a != null)
            {
                SelectAnnotation(a);
                XContextMenuStrip menu = new XContextMenuStrip();
                PdfAnnotationKind kind = a.Kind;
                if (kind == PdfAnnotationKind.Note || kind == PdfAnnotationKind.FreeText)
                {
                    menu.Items.Add(new ToolStripMenuItem((a.Kind == PdfAnnotationKind.Note)
                        ? "Edit note…"
                        : "Edit text…", null, (object? _, EventArgs _) =>
                    {
                        OpenAnnotationEditor(a);
                    }));
                }
                else
                {
                    menu.Items.Add(new ToolStripMenuItem("Add a comment…", null, (object? _, EventArgs _) =>
                    {
                        OpenAnnotationEditor(a);
                    }));
                }

                ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem("Color");
                List<Image> swatches = new List<Image>();
                (string, Color)[] array = s_palette;
                for (int num = 0; num < array.Length; num++)
                {
                    (string, Color) tuple = array[num];
                    string item = tuple.Item1;
                    Color item2 = tuple.Item2;
                    Bitmap bitmap = Swatch(item2);
                    swatches.Add(bitmap);
                    Color c = item2;
                    toolStripMenuItem.DropDownItems.Add(new ToolStripMenuItem(item, bitmap, (object? _, EventArgs _) =>
                    {
                        Guard(() => _doc.UpdateAnnotationAsync(a with
                        {
                            Color = c
                        }));
                    })
                    {
                        Checked = (a.Color.ToArgb() == item2.ToArgb())
                    });
                }

                menu.Items.Add(toolStripMenuItem);
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add(new ToolStripMenuItem("Delete", null, (object? _, EventArgs _) =>
                {
                    DeleteSelectedAnnotationAsync();
                })
                {
                    ShortcutKeyDisplayString = "Del"
                });
                menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
                {
                    BeginInvoke(() =>
                    {
                        menu.Dispose();
                        foreach (Image item3 in swatches)
                        {
                            item3.Dispose();
                        }
                    });
                };
                menu.Show(this, at);
                return true;
            }
        }

        return false;
    }

    private Bitmap Swatch(Color c)
    {
        Bitmap bitmap = new Bitmap(S(16), S(16));
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using SolidBrush brush = new SolidBrush(c);
        graphics.FillEllipse(brush, 1, 1, bitmap.Width - 3, bitmap.Height - 3);
        using Pen pen = new Pen(Color.FromArgb(90, 0, 0, 0));
        graphics.DrawEllipse(pen, 1, 1, bitmap.Width - 3, bitmap.Height - 3);
        return bitmap;
    }

    private void ActivateField(PdfFormField f, PdfFieldWidget w)
    {
        if (_doc == null || !f.IsFillable)
        {
            return;
        }

        _focusField = (f, w);
        Invalidate();
        switch (f.Kind)
        {
            case PdfFieldKind.CheckBox:
                Guard(() =>
                {
                    XPdfDocument? doc = _doc;
                    string name = f.Name;
                    string value = ((f.IsChecked && f.Value == ((w.OnState.Length > 0) ? w.OnState : "Yes"))
                        ? "Off"
                        : ((w.OnState.Length > 0) ? w.OnState : "Yes"));
                    return doc.SetFieldValueAsync(name, value);
                });
                return;
            case PdfFieldKind.RadioButton:
                if (f.Value != w.OnState)
                {
                    Guard(() => _doc.SetFieldValueAsync(f.Name, w.OnState));
                }

                return;
            case PdfFieldKind.ComboBox:
                if (f.IsEditable)
                {
                    break;
                }

                goto case PdfFieldKind.ListBox;
            case PdfFieldKind.ListBox:
                ShowChoiceMenu(f, w);
                return;
        }

        OpenFieldEditor(f, w);
    }

    private void ShowChoiceMenu(PdfFormField f, PdfFieldWidget w)
    {
        if (_doc == null)
        {
            return;
        }

        RectangleF rectangleF = PageToScreen(w.Page, PageRect(w.Page), w.Bounds);
        XContextMenuStrip menu = new XContextMenuStrip();
        for (int i = 0; i < f.Options.Count; i++)
        {
            string export = ((i < f.ExportValues.Count) ? f.ExportValues[i] : f.Options[i]);
            menu.Items.Add(new ToolStripMenuItem(f.Options[i], null, (object? _, EventArgs _) =>
            {
                if (export != f.Value)
                {
                    Guard(() => _doc.SetFieldValueAsync(f.Name, export));
                }
            })
            {
                Checked = (export == f.Value)
            });
        }

        if (f.Options.Count == 0)
        {
            menu.Items.Add(new ToolStripMenuItem("(no choices)")
            {
                Enabled = false
            });
        }

        menu.MinimumSize = new Size((int)rectangleF.Width, 0);
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, new Point((int)rectangleF.Left, (int)rectangleF.Bottom));
    }

    private IEnumerable<(PdfFormField Field, PdfFieldWidget Widget)> TabOrder()
    {
        return from x in _fields
            .Where((PdfFormField f) => f.IsFillable)
            .SelectMany((PdfFormField f) => f.Widgets.Select((PdfFieldWidget w) => (f: f, w: w)))
               group x by (x.f.Kind == PdfFieldKind.RadioButton) ? x.f.Name : (x.f.Name + "|" + x.w.Bounds) into g
               select g.First() into x
               orderby x.w.Page, Math.Round(x.w.Bounds.Top / 4f), x.w.Bounds.Left
               select x;
    }

    private void MoveFieldFocus(bool back)
    {
        List<(PdfFormField, PdfFieldWidget)> list = TabOrder().ToList();
        if (list.Count == 0)
        {
            return;
        }

        (PdfFormField, PdfFieldWidget)? focusField = _focusField;
        int num;
        if (focusField.HasValue)
        {
            (PdfFormField Field, PdfFieldWidget Widget) cur = focusField.GetValueOrDefault();
            num = list.FindIndex(((PdfFormField Field, PdfFieldWidget Widget) x) => x.Field.Name == cur.Field.Name
                && (x.Widget == cur.Widget || x.Field.Kind == PdfFieldKind.RadioButton));
        }
        else
        {
            num = -1;
        }

        int num2 = num;
        num2 = ((num2 >= 0) ? ((num2 + ((!back) ? 1 : (-1)) + list.Count) % list.Count) : (back ? (list.Count - 1) : 0));
        (PdfFormField, PdfFieldWidget) tuple = list[num2];
        PdfFormField item = tuple.Item1;
        PdfFieldWidget item2 = tuple.Item2;
        _focusField = (item, item2);
        ScrollIntoView(item2.Page, item2.Bounds);
        if (item.Kind == PdfFieldKind.Text || item.IsEditable)
        {
            OpenFieldEditor(item, item2);
            return;
        }

        Focus();
        Invalidate();
    }

    private void InitAnnotations()
    {
        _editor.KeyDown += (object? _, KeyEventArgs e) =>
        {
            Keys keyData = e.KeyData;
            Keys keys = keyData;
            if (keys <= Keys.Return)
            {
                if (keys != Keys.Tab)
                {
                    if (keys != Keys.Return || _editor.Multiline)
                    {
                        return;
                    }

                    goto IL_0062;
                }
            }
            else
            {
                if (keys == Keys.Escape)
                {
                    CancelEditor();
                    Focus();
                    e.SuppressKeyPress = true;
                    return;
                }

                if (keys != (Keys.Tab | Keys.Shift))
                {
                    if (keys != (Keys.Return | Keys.Control))
                    {
                        return;
                    }

                    goto IL_0062;
                }
            }

            if (_editKind == EditKind.Field)
            {
                CommitEditor();
                MoveFieldFocus(e.Shift);
                e.SuppressKeyPress = true;
            }

            return;
        IL_0062:
            CommitEditor();
            Focus();
            e.SuppressKeyPress = true;
        };
        _editor.PreviewKeyDown += (object? _, PreviewKeyDownEventArgs e) =>
        {
            if (e.KeyCode == Keys.Tab && _editKind == EditKind.Field)
            {
                e.IsInputKey = true;
            }
        };
        _editor.LostFocus += (object? _, EventArgs _) =>
        {
            if (!_committing)
            {
                BeginInvokeSafe(CommitEditor);
            }
        };
        Controls.Add(_editor);
        ThemedScrollBars.Attach(_editor);
    }

    private void OpenFieldEditor(PdfFormField f, PdfFieldWidget w)
    {
        CommitEditor();
        _editKind = EditKind.Field;
        _focusField = (f, w);
        _editAnnot = null;
        _editOriginal = ((f.Kind == PdfFieldKind.ComboBox) ? DisplayOf(f) : f.Value);
        _editor.Multiline = f.IsMultiline;
        _editor.WordWrap = true;
        _editor.ScrollBars = ScrollBars.None;
        _editor.UseSystemPasswordChar = f.IsPassword;
        _editor.MaxLength = ((f.MaxLength > 0) ? f.MaxLength : 32767);
        _editor.TextAlign = f.Alignment;
        _editor.BorderStyle = BorderStyle.None;
        _editor.BackColor = Color.White;
        _editor.ForeColor = Color.Black;
        _editor.Text = _editOriginal;
        ShowEditor();
        _editor.SelectAll();
    }

    private static string DisplayOf(PdfFormField f)
    {
        int num = f.ExportValues.ToList().IndexOf(f.Value);
        return (num >= 0 && num < f.Options.Count) ? f.Options[num] : f.Value;
    }

    private void OpenAnnotationEditor(PdfAnnotation a)
    {
        CommitEditor();
        _editKind = ((a.Kind == PdfAnnotationKind.FreeText) ? EditKind.FreeText : EditKind.Note);
        _editAnnot = a;
        _editOriginal = a.Contents;
        _editor.Multiline = true;
        _editor.WordWrap = true;
        _editor.UseSystemPasswordChar = false;
        _editor.MaxLength = 32767;
        _editor.TextAlign = HorizontalAlignment.Left;
        if (_editKind == EditKind.FreeText)
        {
            _editor.BorderStyle = BorderStyle.None;
            _editor.BackColor = Color.White;
            _editor.ForeColor = a.Color;
            _editor.ScrollBars = ScrollBars.None;
        }
        else
        {
            _editor.BorderStyle = BorderStyle.FixedSingle;
            _editor.BackColor = ColorUtil.Blend(Color.White, a.Color, 0.18f);
            _editor.ForeColor = Color.FromArgb(30, 30, 30);
            _editor.ScrollBars = ScrollBars.Vertical;
        }

        _editor.Text = a.Contents;
        ShowEditor();
        _editor.SelectionStart = _editor.TextLength;
    }

    private void ShowEditor()
    {
        if (!PositionEditor())
        {
            (int, RectangleF)? tuple = EditorTarget();
            if (tuple.HasValue)
            {
                (int, RectangleF) valueOrDefault = tuple.GetValueOrDefault();
                if (true)
                {
                    ScrollIntoView(valueOrDefault.Item1, valueOrDefault.Item2);
                }
            }

            PositionEditor();
        }

        _editor.Visible = true;
        _editor.BringToFront();
        _editor.Focus();
        Invalidate();
    }

    private (int Page, RectangleF Bounds)? EditorTarget()
    {
        EditKind editKind = _editKind;
        if (1 == 0)
        {
        }

        (int, RectangleF)? result;
        if (editKind != EditKind.Field)
        {
            if ((uint)(editKind - 2) > 1u || !(_editAnnot != null))
            {
                goto IL_008b;
            }

            result = (_editAnnot.Page, _editAnnot.Bounds);
        }
        else
        {
            (PdfFormField, PdfFieldWidget)? focusField = _focusField;
            if (!focusField.HasValue)
            {
                goto IL_008b;
            }

            (PdfFormField, PdfFieldWidget) valueOrDefault = focusField.GetValueOrDefault();
            result = (valueOrDefault.Item2.Page, valueOrDefault.Item2.Bounds);
        }

        goto IL_0098;
    IL_0098:
        if (1 == 0)
        {
        }

        return result;
    IL_008b:
        result = null;
        goto IL_0098;
    }

    private bool PositionEditor()
    {
        if (_editKind != EditKind.None)
        {
            (int, RectangleF)? tuple = EditorTarget();
            if (tuple.HasValue)
            {
                (int, RectangleF) valueOrDefault = tuple.GetValueOrDefault();
                if (valueOrDefault.Item1 < _layout.Count)
                {
                    RectangleF screenPage = PageRect(valueOrDefault.Item1);
                    RectangleF rectangleF = PageToScreen(valueOrDefault.Item1, screenPage, valueOrDefault.Item2);
                    float num = PageScale(valueOrDefault.Item1);
                    Rectangle rectangle;
                    float num5;
                    if (_editKind == EditKind.Note)
                    {
                        int num2 = S(240);
                        int num3 = S(120);
                        int num4 = (int)rectangleF.Right + S(6);
                        if (num4 + num2 > View.Right)
                        {
                            num4 = (int)rectangleF.Left - S(6) - num2;
                        }

                        rectangle = new Rectangle(
                            Math.Max(View.Left, num4),
                            (int)Math.Clamp(rectangleF.Top, View.Top, Math.Max(View.Top, View.Bottom - num3)),
                            num2,
                            num3);
                        num5 = Font.Size * (float)DeviceDpi / 72f;
                    }
                    else if (_editKind == EditKind.FreeText)
                    {
                        rectangle = Rectangle.Round(rectangleF);
                        num5 = _editAnnot.FontSize * 96f / 72f * num;
                    }
                    else
                    {
                        PdfFormField item = _focusField.Value.Field;
                        int num6 = Math.Max(1, (int)(2f * num));
                        rectangle = Rectangle.Round(RectangleF.Inflate(rectangleF, -num6, -num6));
                        float val = ((item.FontSize > 0f)
                            ? (item.FontSize * 96f / 72f * num)
                            : Math.Min(16f * num, rectangleF.Height * 0.62f));
                        num5 = Math.Max(6f, val);
                        if (!item.IsMultiline)
                        {
                            int num7 = (int)Math.Ceiling(num5 * 1.25f);
                            rectangle = new Rectangle(
                                rectangle.X,
                                rectangle.Y + Math.Max(0, (rectangle.Height - num7) / 2),
                                rectangle.Width,
                                Math.Min(rectangle.Height, num7));
                        }
                    }

                    if (!View.Contains(Rectangle.Inflate(rectangle, -1, -1)) && !View.IntersectsWith(rectangle))
                    {
                        return false;
                    }

                    if (_editor.Font.Size != num5 || _editor.Font.Unit != GraphicsUnit.Pixel)
                    {
                        Font font = _editor.Font;
                        _editor.Font = new Font(
                            (_editKind == EditKind.Note) ? Font.FontFamily : new FontFamily("Arial"),
                            Math.Max(6f, num5),
                            GraphicsUnit.Pixel);
                        if (font != Font)
                        {
                            font.Dispose();
                        }
                    }

                    if (_editor.Bounds != rectangle)
                    {
                        _editor.Bounds = rectangle;
                    }

                    return true;
                }
            }
        }

        return false;
    }

    private void CancelEditor()
    {
        if (_editKind != EditKind.None)
        {
            _committing = true;
            _editKind = EditKind.None;
            _editAnnot = null;
            _editor.Visible = false;
            _committing = false;
            Invalidate();
        }
    }

    private void CommitEditor()
    {
        if (_editKind == EditKind.None || _committing || _doc == null)
        {
            if (_doc == null)
            {
                CancelEditor();
            }

            return;
        }

        _committing = true;
        EditKind editKind = _editKind;
        string text = _editor.Text;
        PdfAnnotation annot = _editAnnot;
        (PdfFormField, PdfFieldWidget)? focusField = _focusField;
        _editKind = EditKind.None;
        _editAnnot = null;
        bool focused = _editor.Focused;
        _editor.Visible = false;
        if (focused)
        {
            Focus();
        }

        _committing = false;
        Invalidate();
        if (text == _editOriginal)
        {
            PdfAnnotation pdfAnnotation = annot;
            if ((object)pdfAnnotation == null || pdfAnnotation.IsInDocument)
            {
                return;
            }
        }

        XPdfDocument doc = _doc;
        switch (editKind)
        {
            case EditKind.Field:
                {
                    if (!focusField.HasValue)
                    {
                        break;
                    }

                    (PdfFormField Field, PdfFieldWidget Widget) valueOrDefault = focusField.GetValueOrDefault();
                    string value = text;
                    if (valueOrDefault.Field.Kind == PdfFieldKind.ComboBox)
                    {
                        int num = valueOrDefault.Field.Options.ToList().IndexOf(text);
                        if (num >= 0 && num < valueOrDefault.Field.ExportValues.Count)
                        {
                            value = valueOrDefault.Field.ExportValues[num];
                        }
                    }

                    Guard(() => doc.SetFieldValueAsync(valueOrDefault.Field.Name, value));
                    break;
                }

            case EditKind.Note:
            case EditKind.FreeText:
                if (!(annot != null))
                {
                    break;
                }

                if (!annot.IsInDocument)
                {
                    if (text.Trim().Length != 0)
                    {
                        Guard(() => doc.AddAnnotationAsync(annot with
                        {
                            Contents = text
                        }));
                    }
                }
                else
                {
                    Guard(() => doc.UpdateAnnotationAsync(annot with
                    {
                        Contents = text
                    }));
                }

                break;
        }
    }

    private bool AnnotKeyDown(KeyEventArgs e)
    {
        if (_doc == null)
        {
            return false;
        }

        if (NudgeKey(e))
        {
            return true;
        }

        Keys keyData = e.KeyData;
        Keys keys = keyData;
        int num;
        if (keys <= (Keys.Tab | Keys.Shift))
        {
            if (keys <= Keys.Escape)
            {
                if (keys == Keys.Tab)
                {
                    goto IL_01bf;
                }

                if (keys == Keys.Return)
                {
                    num = 6;
                    goto IL_01f6;
                }

                if (keys == Keys.Escape)
                {
                    if (_tool != PdfViewerTool.Select)
                    {
                        Tool = PdfViewerTool.Select;
                        return true;
                    }

                    if (_selectedAnnot != null)
                    {
                        SelectAnnotation(null);
                        return true;
                    }

                    if (_focusField.HasValue)
                    {
                        _focusField = null;
                        Invalidate();
                        return true;
                    }
                }
            }
            else
            {
                if (keys == Keys.Space)
                {
                    num = 8;
                    goto IL_01f6;
                }

                if (keys != Keys.Delete)
                {
                    if (keys == (Keys.Tab | Keys.Shift))
                    {
                        goto IL_01bf;
                    }
                }
                else if (_selectedAnnot != null)
                {
                    DeleteSelectedAnnotationAsync();
                    return true;
                }
            }
        }
        else
        {
            switch (keys)
            {
                case Keys.Z | Keys.Control:
                    UndoAsync();
                    return true;
                case Keys.Y | Keys.Control:
                case Keys.Z | Keys.Shift | Keys.Control:
                    RedoAsync();
                    return true;
                case Keys.S | Keys.Control:
                    SaveAsync();
                    return true;
                case Keys.S | Keys.Shift | Keys.Control:
                    SaveWithDialogAsync();
                    return true;
                case Keys.E | Keys.Control:
                    if (!_allowAnnotations)
                    {
                        break;
                    }

                    ShowAnnotationBar = !_annotBar;
                    return true;
            }
        }

        goto IL_0276;
    IL_0276:
        return false;
    IL_01f6:
        (PdfFormField, PdfFieldWidget)? focusField = _focusField;
        (PdfFormField, PdfFieldWidget) valueOrDefault = default;
        PdfAnnotation selectedAnnot;
        bool flag;
        if (focusField.HasValue)
        {
            valueOrDefault = focusField.GetValueOrDefault();
        }
        else
        {
            if (num == 6)
            {
                selectedAnnot = _selectedAnnot;
                if ((object)selectedAnnot != null)
                {
                    PdfAnnotationKind kind = selectedAnnot.Kind;
                    if ((uint)(kind - 4) <= 1u)
                    {
                        flag = true;
                        goto IL_0263;
                    }
                }

                flag = false;
                goto IL_0263;
            }

            if (num == 8)
            {
                goto IL_0276;
            }
        }

        ActivateField(valueOrDefault.Item1, valueOrDefault.Item2);
        return true;
    IL_01bf:
        if (!_allowForms || _fields.Count <= 0)
        {
            goto IL_0276;
        }

        MoveFieldFocus(e.Shift);
        return true;
    IL_0263:
        if (!flag)
        {
            goto IL_0276;
        }

        OpenAnnotationEditor(selectedAnnot);
        return true;
    }

    private void PaintAnnotationOverlay(Graphics g, int page, RectangleF screenPage)
    {
        EnsureAnnots(page);
        XTheme theme = XControl.Theme;
        GraphicsState gstate = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float num = screenPage.Width / DisplaySize(page).Width;
        if (_allowForms && _fields.Count > 0)
        {
            using SolidBrush solidBrush = new SolidBrush(Color.FromArgb(_night ? 50 : 38, 40, 110, 230));
            using SolidBrush solidBrush2 = new SolidBrush(Color.FromArgb(_night ? 80 : 64, 40, 110, 230));
            using Pen pen = new Pen(Color.FromArgb(200, 220, 38, 38), 1f);
            foreach (PdfFormField field in _fields)
            {
                if (!field.IsFillable)
                {
                    continue;
                }

                foreach (PdfFieldWidget widget in field.Widgets)
                {
                    if (widget.Page != page)
                    {
                        continue;
                    }

                    RectangleF rect = PageToScreen(page, screenPage, widget.Bounds);
                    (PdfFormField, PdfFieldWidget)? hotField = _hotField;
                    int num2;
                    if (hotField.HasValue)
                    {
                        (PdfFormField, PdfFieldWidget) valueOrDefault = hotField.GetValueOrDefault();
                        if (valueOrDefault.Item1.Name == field.Name)
                        {
                            num2 = ((valueOrDefault.Item2 == widget) ? 1 : 0);
                            goto IL_01b5;
                        }
                    }

                    num2 = 0;
                    goto IL_01b5;
                IL_01b5:
                    bool flag = (byte)num2 != 0;
                    if (_editKind == EditKind.Field)
                    {
                        hotField = _focusField;
                        if (hotField.HasValue)
                        {
                            (PdfFormField, PdfFieldWidget) valueOrDefault2 = hotField.GetValueOrDefault();
                            if (valueOrDefault2.Item1.Name == field.Name && valueOrDefault2.Item2 == widget)
                            {
                                g.FillRectangle(Brushes.White, rect);
                                goto IL_0241;
                            }
                        }
                    }

                    if (_highlightFields | flag)
                    {
                        g.FillRectangle(flag ? solidBrush2 : solidBrush, rect);
                    }

                    goto IL_0241;
                IL_0241:
                    if (field.IsRequired && _highlightFields)
                    {
                        PdfFieldKind kind = field.Kind;
                        if ((kind == PdfFieldKind.Text || kind == PdfFieldKind.ComboBox || kind == PdfFieldKind.ListBox)
                            && field.Value.Length == 0)
                        {
                            g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                        }
                    }

                    hotField = _focusField;
                    if (!hotField.HasValue)
                    {
                        continue;
                    }

                    (PdfFormField, PdfFieldWidget) valueOrDefault3 = hotField.GetValueOrDefault();
                    if (valueOrDefault3.Item1.Name == field.Name
                        && (valueOrDefault3.Item2 == widget || (field.Kind == PdfFieldKind.RadioButton && valueOrDefault3.Item2 == widget)))
                    {
                        using Pen pen2 = new Pen(theme.Accent, Math.Max(1.5f, S(1.5f)));
                        RectangleF rectangleF = RectangleF.Inflate(rect, S(2), S(2));
                        g.DrawRectangle(pen2, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height);
                    }
                }
            }
        }

        PdfAnnotation hotAnnot = _hotAnnot;
        if ((object)hotAnnot != null && hotAnnot.Page == page && (object)hotAnnot != _selectedAnnot && _tool == PdfViewerTool.Select)
        {
            RectangleF rectangleF2 = RectangleF.Inflate(PageToScreen(page, screenPage, hotAnnot.Bounds), S(2), S(2));
            using Pen pen3 = new Pen(ColorUtil.WithAlpha(theme.Accent, 140), 1f);
            g.DrawRectangle(pen3, rectangleF2.X, rectangleF2.Y, rectangleF2.Width, rectangleF2.Height);
        }

        PdfAnnotation selectedAnnot = _selectedAnnot;
        if ((object)selectedAnnot != null && selectedAnnot.Page == page)
        {
            RectangleF rectangleF3 = RectangleF.Inflate(PageToScreen(page, screenPage, selectedAnnot.Bounds), S(3), S(3));
            using Pen pen4 = new Pen(theme.Accent, Math.Max(1f, S(1.5f)))
            {
                DashStyle = DashStyle.Dash
            };
            g.DrawRectangle(pen4, rectangleF3.X, rectangleF3.Y, rectangleF3.Width, rectangleF3.Height);
            using SolidBrush brush = new SolidBrush(theme.Accent);
            float num3 = S(6);
            PointF[] array = new PointF[4]
            {
                new PointF(rectangleF3.Left, rectangleF3.Top),
                new PointF(rectangleF3.Right, rectangleF3.Top),
                new PointF(rectangleF3.Left, rectangleF3.Bottom),
                new PointF(rectangleF3.Right, rectangleF3.Bottom)
            };
            for (int i = 0; i < array.Length; i++)
            {
                PointF pointF = array[i];
                g.FillRectangle(brush, pointF.X - num3 / 2f, pointF.Y - num3 / 2f, num3, num3);
            }
        }

        if (_editKind == EditKind.Note)
        {
            PdfAnnotation editAnnot = _editAnnot;
            if ((object)editAnnot != null && !editAnnot.IsInDocument && editAnnot.Page == page)
            {
                RectangleF rectangleF4 = PageToScreen(page, screenPage, editAnnot.Bounds);
                using (new SolidBrush(editAnnot.Color))
                {
                    Painter.FillShape(g, editAnnot.Color, rectangleF4, S(3f), CornerShape);
                    GlyphPainter.Draw(g, "E90A", Rectangle.Round(rectangleF4), Color.FromArgb(40, 40, 40), rectangleF4.Height * 0.6f);
                }
            }
        }

        if (_drawing && _drawPage == page)
        {
            using Pen pen5 = new Pen((_tool == PdfViewerTool.FreeText) ? theme.Accent : _penColor, Math.Max(1f, _penWidth * num))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            PointF pointF2 = PagePointToScreen(page, screenPage, _drawStart);
            PointF pointF3 = PagePointToScreen(page, screenPage, _drawEnd);
            RectangleF rect2 = RectangleF.FromLTRB(
                Math.Min(pointF2.X, pointF3.X),
                Math.Min(pointF2.Y, pointF3.Y),
                Math.Max(pointF2.X, pointF3.X),
                Math.Max(pointF2.Y, pointF3.Y));
            switch (_tool)
            {
                case PdfViewerTool.Ink:
                    if (_drawPoints.Count > 1)
                    {
                        g.DrawLines(pen5, _drawPoints.Select((PointF p) => PagePointToScreen(page, screenPage, p)).ToArray());
                    }

                    break;
                case PdfViewerTool.Rectangle:
                    g.DrawRectangle(pen5, rect2.X, rect2.Y, rect2.Width, rect2.Height);
                    break;
                case PdfViewerTool.Ellipse:
                    g.DrawEllipse(pen5, rect2);
                    break;
                case PdfViewerTool.FreeText:
                case PdfViewerTool.Stamp:
                case PdfViewerTool.Signature:
                    pen5.Width = 1f;
                    pen5.DashStyle = DashStyle.Dash;
                    pen5.Color = theme.Accent;
                    g.DrawRectangle(pen5, rect2.X, rect2.Y, rect2.Width, rect2.Height);
                    break;
            }
        }

        PaintPlacementAndDrag(g, page, screenPage);
        g.Restore(gstate);
    }

    private void LayoutAnnotBar()
    {
        if (AnnotBarH == 0)
        {
            return;
        }

        int y = (_showToolbar ? S(44) : 0) + (_findOpen ? S(40) : 0) + S(5);
        int num = S(8);
        int num2 = S(30);
        (string, string, string, PdfViewerTool)[] array = s_tools;
        for (int i = 0; i < array.Length; i++)
        {
            var (text, item, item2, _) = array[i];
            _buttons.Add((text, new Rectangle(num, y, num2, num2), item, item2));
            num += num2 + S(2);
            if (text == "tool_select")
            {
                num += S(8);
            }
        }

        num += S(8);
        _buttons.Add(("annot_color", new Rectangle(num, y, S(44), num2), "", "Color for the current tool"));
        num += S(44) + S(10);
        _buttons.Add(("annot_delete", new Rectangle(num, y, num2, num2), "E74D", "Delete the selected annotation (Del)"));
        int num3 = Width - S(8);
        (string, string, string)[] array2 = new (string, string, string)[3]
        {
            ("save", "E74E", "Save (Ctrl+S)"),
            ("redo", "E7A6", "Redo (Ctrl+Y)"),
            ("undo", "E7A7", "Undo (Ctrl+Z)")
        };
        for (int j = 0; j < array2.Length; j++)
        {
            (string, string, string) tuple2 = array2[j];
            string item3 = tuple2.Item1;
            string item4 = tuple2.Item2;
            string item5 = tuple2.Item3;
            num3 -= num2;
            _buttons.Add((item3, new Rectangle(num3, y, num2, num2), item4, item5));
            num3 -= S(2) + ((item3 == "save") ? S(8) : 0);
        }
    }

    private Color ToolColor(PdfViewerTool tool)
    {
        if (1 == 0)
        {
        }

        Color result = tool switch
        {
            PdfViewerTool.Highlight => _highlightColor,
            PdfViewerTool.Note => _noteColor,
            PdfViewerTool.FreeText => _textColor,
            _ => _penColor,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private void SetToolColor(PdfViewerTool tool, Color c)
    {
        switch (tool)
        {
            case PdfViewerTool.Highlight:
                HighlightColor = c;
                break;
            case PdfViewerTool.Note:
                NoteColor = c;
                break;
            case PdfViewerTool.FreeText:
                TextColor = c;
                break;
            default:
                PenColor = c;
                break;
        }
    }

    private bool AnnotButtonEnabled(string key)
    {
        if (1 == 0)
        {
        }

        bool result = key switch
        {
            "undo" => CanUndo,
            "redo" => CanRedo,
            "save" => _doc != null,
            "annot_delete" => _selectedAnnot?.IsEditable ?? false,
            _ => true,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private bool AnnotButtonActive(string key)
    {
        return (key == "annotate" && _annotBar)
            || s_tools.Any(((string Key, string Glyph, string Tip, PdfViewerTool Tool) x) => x.Key == key && x.Tool == _tool);
    }

    private bool PaintAnnotButton(Graphics g, XTheme t, string key, Rectangle r)
    {
        if (key != "annot_color")
        {
            return false;
        }

        if (_hotButton == key)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), r, S(4f), CornerShape);
        }

        PdfViewerTool pdfViewerTool = ((_tool != PdfViewerTool.Select || !(_selectedAnnot != null)) ? _tool : PdfViewerTool.Select);
        PdfAnnotation selectedAnnot = _selectedAnnot;
        Color color = (((object)selectedAnnot != null && _tool == PdfViewerTool.Select)
            ? selectedAnnot.Color
            : ToolColor((pdfViewerTool == PdfViewerTool.Select) ? PdfViewerTool.Highlight : pdfViewerTool));
        Rectangle rect = new Rectangle(r.Left + S(6), r.Top + (r.Height - S(16)) / 2, S(16), S(16));
        GraphicsState gstate = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush brush = new SolidBrush(color))
        {
            g.FillEllipse(brush, rect);
        }

        using (Pen pen = new Pen(ColorUtil.WithAlpha(t.Text, 90)))
        {
            g.DrawEllipse(pen, rect);
        }

        g.Restore(gstate);
        Painter.Chevron(g, t.TextMuted, new RectangleF(r.Right - S(16), r.Top, S(12), r.Height), S(7f), ArrowDirection.Down, S(1.3f));
        return true;
    }

    private bool AnnotToolbarClick(string key)
    {
        if (key == "tool_stamp" || key == "tool_sign")
        {
            (string, Rectangle, string, string) tuple = _buttons.FirstOrDefault(((string Key, Rectangle Bounds, string Glyph, string Tip) b) => b.Key == key);
            if (tuple.Item1 != null)
            {
                if ((key == "tool_stamp" && _tool == PdfViewerTool.Stamp) || (key == "tool_sign" && _tool == PdfViewerTool.Signature))
                {
                    Tool = PdfViewerTool.Select;
                }
                else if (key == "tool_stamp")
                {
                    ShowStampMenu(tuple.Item2);
                }
                else
                {
                    ShowSignatureMenu(tuple.Item2);
                }

                return true;
            }
        }

        (string, string, string, PdfViewerTool) tuple2 = s_tools.FirstOrDefault(((string Key, string Glyph, string Tip, PdfViewerTool Tool) x) => x.Key == key);
        if (tuple2.Item1 != null)
        {
            if (HasSelection)
            {
                PdfViewerTool item = tuple2.Item4;
                if (item == PdfViewerTool.Highlight || item == PdfViewerTool.Underline || item == PdfViewerTool.StrikeOut)
                {
                    PdfViewerTool item2 = tuple2.Item4;
                    if (1 == 0)
                    {
                    }

                    PdfAnnotationKind kind = item2 switch
                    {
                        PdfViewerTool.Underline => PdfAnnotationKind.Underline,
                        PdfViewerTool.StrikeOut => PdfAnnotationKind.StrikeOut,
                        _ => PdfAnnotationKind.Highlight,
                    };
                    if (1 == 0)
                    {
                    }

                    MarkSelectionAsync(kind);
                    return true;
                }
            }

            Tool = ((_tool != tuple2.Item4) ? tuple2.Item4 : PdfViewerTool.Select);
            return true;
        }

        switch (key)
        {
            case "annotate":
                ShowAnnotationBar = !_annotBar;
                return true;
            case "undo":
                UndoAsync();
                return true;
            case "redo":
                RedoAsync();
                return true;
            case "save":
                SaveAsync();
                return true;
            case "annot_delete":
                DeleteSelectedAnnotationAsync();
                return true;
            case "annot_color":
                {
                    Rectangle item3 = _buttons.First(((string Key, Rectangle Bounds, string Glyph, string Tip) b) => b.Key == key).Bounds;
                    XContextMenuStrip menu = new XContextMenuStrip();
                    List<Image> swatches = new List<Image>();
                    PdfAnnotation selectedAnnot = _selectedAnnot;
                    PdfAnnotation target = (((object)selectedAnnot != null && selectedAnnot.IsEditable && _tool == PdfViewerTool.Select)
                        ? selectedAnnot
                        : null);
                    Color color = target?.Color ?? ToolColor((_tool == PdfViewerTool.Select) ? PdfViewerTool.Highlight : _tool);
                    (string, Color)[] array = s_palette;
                    for (int num = 0; num < array.Length; num++)
                    {
                        (string, Color) tuple3 = array[num];
                        string item4 = tuple3.Item1;
                        Color item5 = tuple3.Item2;
                        Bitmap bitmap = Swatch(item5);
                        swatches.Add(bitmap);
                        Color c = item5;
                        menu.Items.Add(new ToolStripMenuItem(item4, bitmap, (object? _, EventArgs _) =>
                        {
                            if (target != null && _doc != null)
                            {
                                Guard(() => _doc.UpdateAnnotationAsync(target with
                                {
                                    Color = c
                                }));
                            }
                            else
                            {
                                SetToolColor((_tool == PdfViewerTool.Select) ? PdfViewerTool.Highlight : _tool, c);
                            }

                            Invalidate();
                        })
                        {
                            Checked = (color.ToArgb() == item5.ToArgb())
                        });
                    }

                    PdfViewerTool item = _tool;
                    if (item == PdfViewerTool.Ink || item == PdfViewerTool.Rectangle || item == PdfViewerTool.Ellipse)
                    {
                        menu.Items.Add(new ToolStripSeparator());
                        float[] array2 = new float[4] { 1f, 2f, 4f, 8f };
                        foreach (float num3 in array2)
                        {
                            float ww = num3;
                            menu.Items.Add(new ToolStripMenuItem($"{num3:0} px pen", null, (object? _, EventArgs _) =>
                            {
                                PenWidth = ww;
                            })
                            {
                                Checked = (Math.Abs(_penWidth - num3) < 0.01f)
                            });
                        }
                    }

                    menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
                    {
                        BeginInvoke(() =>
                        {
                            menu.Dispose();
                            foreach (Image item6 in swatches)
                            {
                                item6.Dispose();
                            }
                        });
                    };
                    menu.Show(this, new Point(item3.Left, item3.Bottom));
                    return true;
                }

            default:
                return false;
        }
    }

    public XPdfViewer()
    {
        SetStyle(ControlStyles.Selectable, value: true);
        AllowDrop = true;
        _vbar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _scrollY = _vbar.Value;
            OnScrolled();
        };
        _hbar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _scrollX = _hbar.Value;
            OnScrolled();
        };
        _thumbBar.Scroll += (object? _, ScrollEventArgs _) =>
        {
            _thumbScroll = _thumbBar.Value;
            Invalidate();
        };
        _vbar.Cursor = (_hbar.Cursor = (_thumbBar.Cursor = Cursors.Default));
        _pageBox.KeyDown += (object? _, KeyEventArgs e) =>
        {
            if (e.KeyCode == Keys.Return)
            {
                if (int.TryParse(_pageBox.Text, out var result))
                {
                    GoToPage(result - 1);
                }

                Focus();
                e.SuppressKeyPress = true;
            }
        };
        _pageBox.LostFocus += (object? _, EventArgs _) =>
        {
            SyncPageBox();
        };
        Controls.AddRange(_vbar, _hbar, _thumbBar, _pageBox);
        AnimationDuration = 0;
        InitText();
        InitAnnotations();
        ApplyTheme();
    }

    public async Task<bool> LoadFileAsync(string path, string? password = null)
    {
        byte[] data;
        try
        {
            data = await File.ReadAllBytesAsync(path);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Fail(ex);
            return false;
        }

        bool ok = await LoadAsync(data, Path.GetFileName(path), password);
        if (ok)
        {
            _filePath = path;
        }

        return ok;
    }

    public async Task<bool> LoadAsync(byte[] data, string name = "", string? password = null)
    {
        _status = "Opening…";
        Invalidate();
        _filePath = null;
        while (true)
        {
            try
            {
                SetDocument(await XPdfDocument.LoadAsync(data, password, name), owns: true);
                return true;
            }
            catch (PdfPasswordException ex)
            {
                PdfPasswordException pe = ex;
                bool wrong = pe.WrongPassword;
                PdfPasswordEventArgs args = new PdfPasswordEventArgs(name, wrong);
                if (PasswordRequested != null)
                {
                    PasswordRequested(this, args);
                }
                else
                {
                    string p = PromptPassword(name, wrong, out var cancel);
                    args.Password = ((p != null && !cancel) ? p : null);
                }

                if (args.Cancel || args.Password == null)
                {
                    _status = "This document is protected by a password.";
                    Invalidate();
                    return false;
                }

                password = args.Password;
            }
            catch (Exception ex2) when (!(ex2 is OutOfMemoryException))
            {
                Fail(ex2);
                return false;
            }
        }
    }

    public void SetDocument(XPdfDocument? doc, bool owns = false)
    {
        CloseDocument();
        _doc = doc;
        HookDocument(doc, attach: true);
        _ownsDoc = owns;
        _fileName = doc?.Name ?? "";
        _status = "";
        _currentPage = 0;
        _scrollX = (_scrollY = (_thumbScroll = 0));
        Relayout(keepPage: false);
        SyncPageBox();
        if (doc != null)
        {
            LoadOutline();
            DocumentLoaded?.Invoke(this, EventArgs.Empty);
        }
    }

    public void CloseDocument()
    {
        _generation.Cancel();
        _generation = new CancellationTokenSource();
        foreach (Bitmap value in _cache.Values)
        {
            value.Dispose();
        }

        _cache.Clear();
        _lru.Clear();
        _pending.Clear();
        _cacheBytes = 0L;
        ResetTextState();
        HookDocument(_doc, attach: false);
        ResetAnnotationState();
        if (_ownsDoc)
        {
            _doc?.Dispose();
        }

        _doc = null;
        _layout = new List<RectangleF>();
        Invalidate();
    }

    private void Fail(Exception ex)
    {
        _status = "Couldn't open this document: " + ex.Message;
        Invalidate();
        LoadFailed?.Invoke(this, new ThreadExceptionEventArgs(ex));
    }

    private string? PromptPassword(string name, bool wrong, out bool cancel)
    {
        using PdfPasswordForm form = new PdfPasswordForm(name, wrong);
        cancel = form.ShowDialog(FindForm()) != DialogResult.OK;
        return cancel ? null : form.Password;
    }

    public async void OpenWithDialog()
    {
        using OpenFileDialog d = new OpenFileDialog
        {
            Filter = "PDF documents|*.pdf|All files|*.*"
        };
        if (d.ShowDialog(FindForm()) == DialogResult.OK)
        {
            await LoadFileAsync(d.FileName);
        }
    }

    private SizeF DisplaySize(int page)
    {
        SizeF sizeF = _doc.PageSizes[page];
        return Swapped ? new SizeF(sizeF.Height, sizeF.Width) : sizeF;
    }

    private float FitZoom(PdfZoomMode mode)
    {
        if (_doc == null || _doc.PageCount == 0)
        {
            return 1f;
        }

        int num = Width - ThumbW - BarW - Gap * 2;
        int num2 = Height - ToolbarH - Gap * 2;
        float num3 = Enumerable.Range(0, _doc.PageCount).Max((int i) => DisplaySize(i).Width);
        float value = (float)num / (num3 * Dpi);
        if (mode == PdfZoomMode.FitWidth)
        {
            return Math.Clamp(value, 0.1f, 8f);
        }

        SizeF sizeF = DisplaySize(Math.Clamp(_currentPage, 0, _doc.PageCount - 1));
        return Math.Clamp(Math.Min((float)num / (sizeF.Width * Dpi), (float)num2 / (sizeF.Height * Dpi)), 0.1f, 8f);
    }

    private void Relayout(bool keepPage)
    {
        int currentPage = _currentPage;
        float num = 0f;
        if (keepPage && _layout.Count > currentPage)
        {
            num = ((float)_scrollY - _layout[currentPage].Top) / Math.Max(1f, _layout[currentPage].Height);
        }

        if (_zoomMode != PdfZoomMode.Custom)
        {
            _zoom = FitZoom(_zoomMode);
        }

        BuildLayout();
        LayoutChrome();
        if (keepPage && _layout.Count > currentPage)
        {
            _scrollY = (int)(_layout[currentPage].Top + num * _layout[currentPage].Height);
        }

        UpdateScroll();
        Invalidate();
    }

    private void BuildLayout()
    {
        _layout = new List<RectangleF>();
        if (_doc == null)
        {
            _content = SizeF.Empty;
            return;
        }

        float num = Gap;
        float num2 = 0f;
        for (int i = 0; i < _doc.PageCount; i++)
        {
            SizeF sizeF = DisplaySize(i);
            float num3 = sizeF.Width * _zoom * Dpi;
            float num4 = sizeF.Height * _zoom * Dpi;
            _layout.Add(new RectangleF(0f, num, num3, num4));
            num += num4 + (float)Gap;
            num2 = Math.Max(num2, num3);
        }

        _content = new SizeF(num2 + (float)(Gap * 2), num);
    }

    private void UpdateScroll()
    {
        if (_doc == null)
        {
            XScrollBar vbar = _vbar;
            XScrollBar hbar = _hbar;
            bool flag = (_thumbBar.Visible = false);
            bool visible = (hbar.Visible = flag);
            vbar.Visible = visible;
            return;
        }

        int num = Width - ThumbW;
        int num2 = Height - ToolbarH;
        bool flag4 = _content.Height > (float)num2;
        bool flag5 = _content.Width > (float)(num - (flag4 ? BarW : 0));
        if (flag5 && !flag4)
        {
            flag4 = _content.Height > (float)(num2 - BarW);
        }

        _vbar.Visible = flag4;
        _hbar.Visible = flag5;
        Rectangle view = View;
        _vbar.SetBounds(Width - BarW, ToolbarH, BarW, view.Height);
        _hbar.SetBounds(ThumbW, Height - BarW, view.Width, BarW);
        _vbar.Maximum = (int)_content.Height;
        _vbar.LargeChange = Math.Max(1, view.Height);
        _vbar.SmallChange = S(40);
        _hbar.Maximum = (int)_content.Width;
        _hbar.LargeChange = Math.Max(1, view.Width);
        _hbar.SmallChange = S(40);
        _scrollY = (flag4 ? Math.Clamp(_scrollY, 0, Math.Max(0, (int)_content.Height - view.Height)) : 0);
        _scrollX = (flag5 ? Math.Clamp(_scrollX, 0, Math.Max(0, (int)_content.Width - view.Width)) : 0);
        _vbar.Value = _scrollY;
        _hbar.Value = _scrollX;
        int num3 = ThumbContentHeight();
        int num4 = ToolbarH + SideHeaderH;
        _thumbBar.Visible = ThumbW > 0 && !_outlineMode && num3 > Height - num4;
        _thumbBar.SetBounds(ThumbW - S(10), num4, S(10), Math.Max(0, Height - num4));
        _thumbBar.Maximum = num3;
        _thumbBar.LargeChange = Math.Max(1, Height - num4);
        _thumbScroll = Math.Clamp(_thumbScroll, 0, Math.Max(0, num3 - (Height - num4)));
        _thumbBar.Value = _thumbScroll;
        UpdateCurrentPage();
        if (_editKind != EditKind.None && !PositionEditor())
        {
            CommitEditor();
        }
    }

    private RectangleF PageRect(int i)
    {
        Rectangle view = View;
        RectangleF rectangleF = _layout[i];
        float num = Math.Max(Gap, ((float)view.Width - rectangleF.Width) / 2f);
        if (_content.Width > (float)view.Width)
        {
            num = (float)Gap + (_content.Width - (float)(Gap * 2) - rectangleF.Width) / 2f;
        }

        return new RectangleF(
            (float)view.Left + num - (float)_scrollX,
            (float)view.Top + rectangleF.Top - (float)_scrollY,
            rectangleF.Width,
            rectangleF.Height);
    }

    private void OnScrolled()
    {
        UpdateCurrentPage();
        Invalidate();
    }

    private void UpdateCurrentPage()
    {
        if (_layout.Count != 0)
        {
            float probe = (float)_scrollY + (float)(Height - ToolbarH) * 0.3f;
            int num = _layout.FindIndex((RectangleF r) => r.Bottom + (float)Gap > probe);
            if (num < 0)
            {
                num = _layout.Count - 1;
            }

            if (num != _currentPage)
            {
                _currentPage = num;
                SyncPageBox();
                EnsureThumbVisible(num);
                PageChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public void GoToPage(int index)
    {
        if (_layout.Count != 0)
        {
            index = Math.Clamp(index, 0, _layout.Count - 1);
            _scrollY = (int)(_layout[index].Top - (float)Gap);
            UpdateScroll();
            if (_currentPage != index)
            {
                _currentPage = index;
                SyncPageBox();
                EnsureThumbVisible(index);
                PageChanged?.Invoke(this, EventArgs.Empty);
            }

            Invalidate();
        }
    }

    public void NextPage()
    {
        GoToPage(_currentPage + 1);
    }

    public void PreviousPage()
    {
        GoToPage(_currentPage - 1);
    }

    public void ZoomIn()
    {
        _zoomMode = PdfZoomMode.Custom;
        SetZoom(s_steps.FirstOrDefault((float z) => z > _zoom + 0.01f, 8f), null);
    }

    public void ZoomOut()
    {
        _zoomMode = PdfZoomMode.Custom;
        SetZoom(s_steps.LastOrDefault((float z) => z < _zoom - 0.01f, 0.1f), null);
    }

    private void SetZoom(float zoom, Point? anchor)
    {
        zoom = Math.Clamp(zoom, 0.1f, 8f);
        if (_doc == null)
        {
            _zoom = zoom;
            return;
        }

        Rectangle view = View;
        Point point = anchor ?? new Point(view.Left + view.Width / 2, view.Top + view.Height / 2);
        float num = point.X - view.Left + _scrollX;
        float num2 = point.Y - view.Top + _scrollY;
        float num3 = zoom / _zoom;
        _zoom = zoom;
        BuildLayout();
        LayoutChrome();
        _scrollX = (int)(num * num3 - (float)(point.X - view.Left));
        _scrollY = (int)(num2 * num3 - (float)(point.Y - view.Top));
        UpdateScroll();
        _generation.Cancel();
        _generation = new CancellationTokenSource();
        _pending.Clear();
        Invalidate();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout(keepPage: true);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout(keepPage: true);
    }

    private void LayoutChrome()
    {
        _buttons.Clear();
        if (!_showToolbar)
        {
            _pageBox.Visible = false;
            return;
        }

        int x = S(8);
        int y = S(8);
        int b = S(30);
        if (_showOpen)
        {
            Btn("open", "E8E5", "Open (Ctrl+O)");
            Sep();
        }

        Btn("thumbs", "E700", "Thumbnails");
        Sep();
        Btn("prev", "E70E", "Previous page (PageUp)");
        Btn("next", "E70D", "Next page (PageDown)");
        _pageBox.Visible = _doc != null;
        _pageBox.SetBounds(x + S(4), y + (b - _pageBox.PreferredHeight) / 2, S(40), _pageBox.PreferredHeight);
        x += S(48) + TextRenderer.MeasureText($"/ {Math.Max(1, PageCount)}", Font).Width + S(8);
        _buttons.Add(("pagecount", new Rectangle(
            x - TextRenderer.MeasureText($"/ {Math.Max(1, PageCount)}", Font).Width - S(8),
            y,
            TextRenderer.MeasureText($"/ {Math.Max(1, PageCount)}", Font).Width,
            b), "", ""));
        Sep();
        Btn("zoomout", "E71F", "Zoom out (Ctrl+-)");
        int num = S(92);
        _buttons.Add(("zoom", new Rectangle(x, y, num, b), "", "Zoom"));
        x += num + S(2);
        Btn("zoomin", "E8A3", "Zoom in (Ctrl++)");
        Sep();
        Btn("rotate", "E7AD", "Rotate (Ctrl+R)");
        int num2 = Width - S(8);
        List<(string, string, string)> list = new List<(string, string, string)>
        {
            ("print", "E749", "Print (Ctrl+P)"),
            ("night", "E708", "Night mode"),
            ("find", "E721", "Find (Ctrl+F)")
        };
        if (_allowAnnotations)
        {
            list.Add(("annotate", "E70F", "Annotate and fill in (Ctrl+E)"));
        }

        foreach (var item4 in list)
        {
            string item = item4.Item1;
            string item2 = item4.Item2;
            string item3 = item4.Item3;
            num2 -= b;
            _buttons.Add((item, new Rectangle(num2, y, b, b), item2, item3));
            num2 -= S(2);
        }

        LayoutChromeText();
        void Btn(string key, string glyph, string tip)
        {
            _buttons.Add((key, new Rectangle(x, y, b, b), glyph, tip));
            x += b + S(2);
        }

        void Sep()
        {
            x += S(10);
        }
    }

    private void LayoutChromeText()
    {
        int unused = 0;
        LayoutFindBar(ref unused);
        LayoutAnnotBar();
    }

    private void SyncPageBox()
    {
        if (!_pageBox.Focused)
        {
            _pageBox.Text = ((PageCount > 0) ? (_currentPage + 1).ToString() : "");
        }

        Invalidate(new Rectangle(0, 0, Width, ToolbarH));
    }

    private void ApplyTheme()
    {
        XTheme theme = XControl.Theme;
        _pageBox.BackColor = theme.InputBack;
        _pageBox.ForeColor = theme.Text;
        Invalidate();
    }

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        ApplyTheme();
    }

    private Bitmap? Cached(int page, int width, int rot)
    {
        if (!_cache.TryGetValue((page, width, rot), out Bitmap value) || _stale.Contains((page, width, rot)))
        {
            return null;
        }

        _lru.Remove((page, width, rot));
        _lru.AddFirst((page, width, rot));
        return value;
    }

    private Bitmap? AnyCached(int page, int rot, int wanted)
    {
        return (from kv in _cache
                where kv.Key.Page == page && kv.Key.Rot == rot
                orderby Math.Abs(kv.Key.Width - wanted)
                select kv.Value).FirstOrDefault();
    }

    private void Request(int page, int width, int rot, bool thumbnail)
    {
        (int page, int width, int rot) key = (page: page, width: width, rot: rot);
        if (_doc == null || (_cache.ContainsKey(key) && !_stale.Contains(key)) || !_pending.Add(key))
        {
            return;
        }

        XPdfDocument doc = _doc;
        int version = _renderVersion;
        CancellationToken cancel = (thumbnail ? CancellationToken.None : _generation.Token);
        SizeF sizeF = doc.PageSizes[page];
        int widthPx = ((rot == 90 || rot == 270) ? ((int)Math.Round((float)width * sizeF.Width / Math.Max(1f, sizeF.Height))) : width);
        doc.RenderPageAsync(page, widthPx, Color.White, cancel).ContinueWith((Task<Bitmap> t) =>
        {
            if (t.Status != TaskStatus.RanToCompletion)
            {
                BeginInvokeSafe(() =>
                {
                    _pending.Remove(key);
                });
            }
            else
            {
                Bitmap bmp = t.Result;
                if (rot != 0)
                {
                    Bitmap bitmap = bmp;
                    if (1 == 0)
                    {
                    }

                    RotateFlipType rotateFlipType = rot switch
                    {
                        90 => RotateFlipType.Rotate90FlipNone,
                        180 => RotateFlipType.Rotate180FlipNone,
                        _ => RotateFlipType.Rotate270FlipNone,
                    };
                    if (1 == 0)
                    {
                    }

                    bitmap.RotateFlip(rotateFlipType);
                }

                BeginInvokeSafe(() =>
                {
                    _pending.Remove(key);
                    if (_doc != doc || version != _renderVersion)
                    {
                        bmp.Dispose();
                        Invalidate();
                    }
                    else
                    {
                        AddToCache(key, bmp);
                        Invalidate();
                    }
                });
            }
        }, TaskScheduler.Default);
    }

    private void BeginInvokeSafe(Action a)
    {
        if (IsHandleCreated && !IsDisposed)
        {
            try
            {
                BeginInvoke(a);
            }
            catch (InvalidOperationException)
            {
            }
        }
    }

    private void AddToCache((int, int, int) key, Bitmap bmp)
    {
        if (_cache.Remove(key, out Bitmap value))
        {
            _cacheBytes -= (long)value.Width * (long)value.Height * 4;
            value.Dispose();
            _lru.Remove(key);
        }

        _cache[key] = bmp;
        _stale.Remove(key);
        _lru.AddFirst(key);
        _cacheBytes += (long)bmp.Width * (long)bmp.Height * 4;
        while (_cacheBytes > 167772160 && _lru.Count > 1)
        {
            (int, int, int) value2 = _lru.Last.Value;
            _lru.RemoveLast();
            if (_cache.Remove(value2, out Bitmap value3))
            {
                _cacheBytes -= (long)value3.Width * (long)value3.Height * 4;
                value3.Dispose();
            }
        }
    }

    private static ImageAttributes MakeInvert()
    {
        ImageAttributes imageAttributes = new ImageAttributes();
        imageAttributes.SetColorMatrix(new ColorMatrix(new float[5][]
        {
            new float[5] { 0.505824f, -0.374176f, -0.374176f, 0f, 0f },
            new float[5] { -1.258752f, -0.37875202f, -1.258752f, 0f, 0f },
            new float[5] { -0.127072f, -0.127072f, 0.752928f, 0f, 0f },
            new float[5] { 0f, 0f, 0f, 1f, 0f },
            new float[5] { 0.94f, 0.94f, 0.94f, 0f, 1f }
        }));
        return imageAttributes;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        Color color = (theme.IsDark ? ColorUtil.Darken(theme.Window, 0.25f) : ColorUtil.Blend(theme.Window, theme.Text, 0.1f));
        using (SolidBrush brush = new SolidBrush(color))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        if (_showToolbar)
        {
            PaintToolbar(graphics, theme);
        }

        if (_doc == null)
        {
            Rectangle rectangle = Rectangle.FromLTRB(0, ToolbarH, Width, Height);
            GlyphPainter.Draw(
                graphics,
                "E8A5",
                new Rectangle(rectangle.Left, rectangle.Top + rectangle.Height / 2 - S(60), rectangle.Width, S(48)),
                theme.TextMuted,
                S(36f));
            Graphics dc = graphics;
            string? text;
            if (_status.Length > 0)
            {
                text = _status;
            }
            else
            {
                text = (DesignMode ? "XPdfViewer" : ("Drop a PDF here" + (_showOpen ? " or click Open" : "")));
            }

            TextRenderer.DrawText(
                dc,
                text,
                Font,
                new Rectangle(
                    rectangle.Left + S(20),
                    rectangle.Top + rectangle.Height / 2 - S(4),
                    rectangle.Width - S(40),
                    Font.Height * 3),
                theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
            return;
        }

        if (ThumbW > 0)
        {
            PaintThumbnails(graphics, theme);
        }

        Rectangle view = View;
        GraphicsState gstate = graphics.Save();
        graphics.SetClip(view);
        graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
        for (int i = 0; i < _layout.Count; i++)
        {
            RectangleF rectangleF = PageRect(i);
            if (rectangleF.Bottom < (float)(view.Top - S(200)))
            {
                continue;
            }

            if (rectangleF.Top > (float)(view.Bottom + S(200)))
            {
                break;
            }

            bool flag = rectangleF.Bottom >= (float)view.Top && rectangleF.Top <= (float)view.Bottom;
            int num = (int)Math.Round(rectangleF.Width);
            using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(theme.IsDark ? 120 : 40, 0, 0, 0)))
            {
                graphics.FillRectangle(brush2, rectangleF.X + (float)S(1), rectangleF.Y + (float)S(3), rectangleF.Width, rectangleF.Height);
            }

            Bitmap bitmap = Cached(i, num, _rotation);
            if (bitmap == null)
            {
                Request(i, num, _rotation, thumbnail: false);
                bitmap = AnyCached(i, _rotation, num);
            }

            Rectangle rectangle2 = Rectangle.Round(rectangleF);
            if (bitmap != null)
            {
                if (_night)
                {
                    graphics.DrawImage(bitmap, rectangle2, 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel, s_invert);
                }
                else if (bitmap.Width == rectangle2.Width && bitmap.Height == rectangle2.Height)
                {
                    graphics.DrawImage(bitmap, rectangle2, 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel);
                }
                else
                {
                    graphics.DrawImage(bitmap, rectangle2);
                }
            }
            else
            {
                using SolidBrush brush3 = new SolidBrush(_night ? Color.FromArgb(30, 30, 30) : Color.White);
                graphics.FillRectangle(brush3, rectangle2);
                if (flag)
                {
                    TextRenderer.DrawText(
                        graphics,
                        $"Page {i + 1}",
                        Font,
                        rectangle2,
                        Color.FromArgb(150, 150, 150),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }

            if (flag)
            {
                PaintPageOverlay(graphics, i, rectangleF);
            }
        }

        graphics.Restore(gstate);
        if (_status.Length > 0)
        {
            TextRenderer.DrawText(
                graphics,
                _status,
                Font,
                new Rectangle(view.Left, view.Bottom - S(30), view.Width, S(24)),
                theme.TextMuted,
                TextFormatFlags.HorizontalCenter);
        }
    }

    private void PaintToolbar(Graphics g, XTheme t)
    {
        Rectangle rect = new Rectangle(0, 0, Width, ToolbarH);
        using (SolidBrush brush = new SolidBrush(t.IsDark ? t.Window : t.Surface))
        {
            g.FillRectangle(brush, rect);
        }

        using (Pen pen = new Pen(ColorUtil.WithAlpha(t.Text, 30)))
        {
            g.DrawLine(pen, 0, rect.Bottom - 1, Width, rect.Bottom - 1);
        }

        bool flag = _doc != null;
        foreach (var button in _buttons)
        {
            string item = button.Key;
            Rectangle item2 = button.Bounds;
            string item3 = button.Glyph;
            bool flag2 = item == "open";
            bool flag3 = flag2;
            if (!flag3)
            {
                bool flag4 = flag;
                bool flag5 = flag4;
                if (flag5)
                {
                    if (1 == 0)
                    {
                    }

                    bool flag6;
                    if (item == "prev")
                    {
                        flag6 = _currentPage > 0;
                    }
                    else
                    {
                        flag6 = ((!(item == "next")) ? AnnotButtonEnabled(item) : (_currentPage < PageCount - 1));
                    }

                    if (1 == 0)
                    {
                    }

                    flag5 = flag6;
                }

                flag3 = flag5;
            }

            bool flag7 = flag3;
            bool flag8 = (item == "night" && _night)
                || (item == "thumbs" && _showThumbs)
                || (item == "find" && _findOpen)
                || AnnotButtonActive(item);
            if (PaintSpecialButton(g, t, item, item2))
            {
                continue;
            }

            if (item == "pagecount")
            {
                if (flag)
                {
                    TextRenderer.DrawText(g, $"/ {PageCount}", Font, item2, t.TextMuted, TextFormatFlags.VerticalCenter);
                }
            }
            else if (item == "zoom")
            {
                if ((_hotButton == item) & flag7)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), item2, S(4f), CornerShape);
                }

                PdfZoomMode zoomMode = _zoomMode;
                if (1 == 0)
                {
                }

                string text = zoomMode switch
                {
                    PdfZoomMode.FitWidth => "Fit width",
                    PdfZoomMode.FitPage => "Fit page",
                    _ => $"{Math.Round(_zoom * 100f)}%",
                };
                if (1 == 0)
                {
                }

                string text2 = text;
                TextRenderer.DrawText(
                    g,
                    text2,
                    Font,
                    Rectangle.FromLTRB(item2.Left + S(6), item2.Top, item2.Right - S(16), item2.Bottom),
                    flag7 ? t.Text : t.TextDisabled,
                    TextFormatFlags.VerticalCenter);
                Painter.Chevron(
                    g,
                    t.TextMuted,
                    new RectangleF(item2.Right - S(16), item2.Top, S(12), item2.Height),
                    S(7f),
                    ArrowDirection.Down,
                    S(1.3f));
            }
            else
            {
                if (flag8)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 60), item2, S(4f), CornerShape);
                }
                else if ((_hotButton == item) & flag7)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), item2, S(4f), CornerShape);
                }

                GlyphPainter.Draw(g, item3, item2, flag7 ? t.Text : t.TextDisabled, S(15f));
            }
        }

        if (flag && _pageBox.Visible)
        {
            Rectangle rectangle = Rectangle.Inflate(_pageBox.Bounds, S(4), S(4));
            Painter.FillShape(g, t.InputBack, rectangle, S(4f), CornerShape);
            Painter.DrawShape(
                g,
                _pageBox.Focused ? t.BorderFocused : t.InputBorder,
                1f,
                new RectangleF((float)rectangle.X + 0.5f, (float)rectangle.Y + 0.5f, rectangle.Width - 1, rectangle.Height - 1),
                S(4f),
                CornerShape);
        }

        if (!flag || _fileName.Length <= 0)
        {
            return;
        }

        int num = (from b in _buttons
                   where b.Key == "rotate"
                   select b.Bounds.Right).DefaultIfEmpty(0).Max() + S(16);
        int num2 = (from b in _buttons.Where(((string Key, Rectangle Bounds, string Glyph, string Tip) b) =>
            {
                switch (b.Key)
                {
                    case "night":
                    case "find":
                    case "print":
                    case "annotate":
                        return true;
                    default:
                        return false;
                }
            })
                    select b.Bounds.Left).DefaultIfEmpty(Width).Min() - S(16);
        if (num2 - num > S(60))
        {
            TextRenderer.DrawText(
                g,
                _fileName,
                Font,
                Rectangle.FromLTRB(num, 0, num2, _showToolbar ? S(44) : 0),
                t.TextMuted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    private int ThumbSlot(int i)
    {
        return ThumbHeight(i) + S(34);
    }

    private int ThumbHeight(int i)
    {
        SizeF sizeF = DisplaySize(i);
        return (int)((float)ThumbWidthPx * sizeF.Height / Math.Max(1f, sizeF.Width));
    }

    private int ThumbContentHeight()
    {
        if (_doc == null)
        {
            return 0;
        }

        int num = S(10);
        for (int i = 0; i < _doc.PageCount; i++)
        {
            num += ThumbSlot(i);
        }

        return num;
    }

    private Rectangle ThumbRect(int i)
    {
        int num = ToolbarH + SideHeaderH + S(10) - _thumbScroll;
        for (int j = 0; j < i; j++)
        {
            num += ThumbSlot(j);
        }

        return new Rectangle((ThumbW - S(10) - ThumbWidthPx) / 2, num, ThumbWidthPx, ThumbHeight(i));
    }

    private void PaintThumbnails(Graphics g, XTheme t)
    {
        Rectangle rect = new Rectangle(0, ToolbarH, ThumbW, Height - ToolbarH);
        using (SolidBrush brush = new SolidBrush(t.IsDark ? ColorUtil.Darken(t.Window, 0.1f) : t.Surface))
        {
            g.FillRectangle(brush, rect);
        }

        using (Pen pen = new Pen(ColorUtil.WithAlpha(t.Text, 30)))
        {
            g.DrawLine(pen, rect.Right - 1, rect.Top, rect.Right - 1, rect.Bottom);
        }

        if (PaintSideHeader(g, t))
        {
            return;
        }

        rect = Rectangle.FromLTRB(0, ToolbarH + SideHeaderH, ThumbW, Height);
        GraphicsState gstate = g.Save();
        g.SetClip(rect);
        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        int num = ToolbarH + SideHeaderH + S(10) - _thumbScroll;
        for (int i = 0; i < _doc.PageCount; i++)
        {
            int num2 = ThumbHeight(i);
            Rectangle rectangle = new Rectangle((ThumbW - S(10) - ThumbWidthPx) / 2, num, ThumbWidthPx, num2);
            num += ThumbSlot(i);
            if (rectangle.Bottom < rect.Top)
            {
                continue;
            }

            if (rectangle.Top > rect.Bottom)
            {
                break;
            }

            bool flag = i == _currentPage;
            if (flag)
            {
                Color color = ColorUtil.WithAlpha(t.Accent, 50);
                Rectangle rectangle2 = Rectangle.Inflate(rectangle, S(6), S(6));
                rectangle2.Height = num2 + S(30);
                Painter.FillShape(g, color, rectangle2, S(6f), CornerShape);
            }
            else if (i == _hotThumb)
            {
                Color color2 = ColorUtil.WithAlpha(t.Text, 16);
                Rectangle rectangle2 = Rectangle.Inflate(rectangle, S(6), S(6));
                rectangle2.Height = num2 + S(30);
                Painter.FillShape(g, color2, rectangle2, S(6f), CornerShape);
            }

            Bitmap bitmap = Cached(i, ThumbWidthPx, _rotation);
            if (bitmap == null)
            {
                Request(i, ThumbWidthPx, _rotation, thumbnail: true);
                bitmap = AnyCached(i, _rotation, ThumbWidthPx);
            }

            if (bitmap != null)
            {
                if (_night)
                {
                    g.DrawImage(bitmap, rectangle, 0, 0, bitmap.Width, bitmap.Height, GraphicsUnit.Pixel, s_invert);
                }
                else
                {
                    g.DrawImage(bitmap, rectangle);
                }
            }
            else
            {
                using SolidBrush brush2 = new SolidBrush(_night ? Color.FromArgb(30, 30, 30) : Color.White);
                g.FillRectangle(brush2, rectangle);
            }

            using (Pen pen2 = new Pen(flag ? t.Accent : ColorUtil.WithAlpha(t.Text, 40), flag ? S(2f) : 1f))
            {
                g.DrawRectangle(pen2, rectangle);
            }

            TextRenderer.DrawText(
                g,
                (i + 1).ToString(),
                Font,
                new Rectangle(rectangle.Left, rectangle.Bottom + S(4), rectangle.Width, Font.Height + S(2)),
                flag ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter);
        }

        g.Restore(gstate);
    }

    private void EnsureThumbVisible(int i)
    {
        if (ThumbW != 0 && _doc != null)
        {
            Rectangle rectangle = ThumbRect(i);
            int num = ToolbarH + SideHeaderH;
            int height = Height;
            if (rectangle.Top < num + S(8))
            {
                _thumbScroll -= num + S(8) - rectangle.Top;
            }
            else if (rectangle.Bottom + S(30) > height)
            {
                _thumbScroll += rectangle.Bottom + S(30) - height;
            }

            _thumbScroll = Math.Clamp(_thumbScroll, 0, Math.Max(0, ThumbContentHeight() - (Height - ToolbarH)));
            _thumbBar.Value = _thumbScroll;
        }
    }

    private string? ButtonAt(Point p)
    {
        return _buttons.FirstOrDefault(((string Key, Rectangle Bounds, string Glyph, string Tip) b) => b.Bounds.Contains(p)
            && b.Key != "pagecount").Key;
    }

    private int ThumbAt(Point p)
    {
        if (ThumbW == 0 || _doc == null || _outlineMode || p.X >= ThumbW - S(10) || p.Y < ToolbarH + SideHeaderH)
        {
            return -1;
        }

        for (int i = 0; i < _doc.PageCount; i++)
        {
            Rectangle rect = ThumbRect(i);
            Rectangle rectangle = Rectangle.Inflate(rect, S(6), S(6));
            rectangle.Height = rect.Height + S(30);
            Rectangle rectangle2 = rectangle;
            if (rectangle2.Contains(p))
            {
                return i;
            }

            if (rect.Top > Height)
            {
                break;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_panning)
        {
            _scrollX = _panX - (e.X - _panStart.X);
            _scrollY = _panY - (e.Y - _panStart.Y);
            UpdateScroll();
            Invalidate();
        }
        else
        {
            if (AnnotMouseMove(e) || TextMouseMove(e) || SidePaneMouseMove(e))
            {
                return;
            }

            string hot = ButtonAt(e.Location);
            if (hot != _hotButton)
            {
                _hotButton = hot;
                Invalidate(new Rectangle(0, 0, Width, ToolbarH));
                string item = _buttons.FirstOrDefault(((string Key, Rectangle Bounds, string Glyph, string Tip) b) => b.Key == hot).Tip;
                if (!string.IsNullOrEmpty(item))
                {
                    (_tip ?? (_tip = new XToolTip())).ShowAt(item, this, new Point(e.X + S(12), ToolbarH + S(4)), 2000);
                }
                else
                {
                    _tip?.Hide(this);
                }
            }

            int num = ThumbAt(e.Location);
            if (num != _hotThumb)
            {
                _hotThumb = num;
                Invalidate(new Rectangle(0, ToolbarH, ThumbW, Height));
            }

            XPdfViewer xPdfViewer = this;
            Cursor cursor;
            if (hot != null || num >= 0)
            {
                cursor = Cursors.Hand;
            }
            else
            {
                cursor = ((View.Contains(e.Location) && _doc != null) ? Cursors.Default : Cursors.Default);
            }

            xPdfViewer.Cursor = cursor;
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hotButton = null;
        _hotThumb = -1;
        _tip?.Hide(this);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        string text = ButtonAt(e.Location);
        if (text != null)
        {
            OnToolbarClick(text);
        }
        else
        {
            if (SidePaneMouseDown(e))
            {
                return;
            }

            int num = ThumbAt(e.Location);
            if (num >= 0)
            {
                GoToPage(num);
            }
            else if (!AnnotMouseDown(e) && !TextMouseDown(e) && _doc != null && View.Contains(e.Location))
            {
                if (e.Clicks >= 2)
                {
                    ZoomMode = ((_zoomMode == PdfZoomMode.FitWidth) ? PdfZoomMode.FitPage : PdfZoomMode.FitWidth);
                    return;
                }

                _panning = true;
                _panStart = e.Location;
                _panX = _scrollX;
                _panY = _scrollY;
                Capture = true;
                Cursor = Cursors.SizeAll;
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        TextMouseUp(e);
        AnnotMouseUp(e);
        if (e.Button == MouseButtons.Right && _doc != null && View.Contains(e.Location) && !AnnotContextMenu(e.Location))
        {
            ShowViewMenu(e.Location);
        }

        if (_panning)
        {
            _panning = false;
            Capture = false;
            Cursor = Cursors.Default;
        }
    }

    private void ShowViewMenu(Point at)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Copy", null, async (object? _, EventArgs _) =>
        {
            await CopyAsync();
        })
        {
            Enabled = HasSelection,
            ShortcutKeyDisplayString = "Ctrl+C"
        });
        menu.Items.Add(new ToolStripMenuItem("Select all", null, (object? _, EventArgs _) =>
        {
            SelectAll();
        })
        {
            ShortcutKeyDisplayString = "Ctrl+A"
        });
        menu.Items.Add(new ToolStripMenuItem("Find…", null, (object? _, EventArgs _) =>
        {
            ShowFindBar();
        })
        {
            ShortcutKeyDisplayString = "Ctrl+F"
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Copy page as image", null, (object? _, EventArgs _) =>
        {
            CopyCurrentPage();
        }));
        menu.Items.Add(new ToolStripMenuItem("Rotate", null, (object? _, EventArgs _) =>
        {
            Rotation = _rotation + 90;
        })
        {
            ShortcutKeyDisplayString = "Ctrl+R"
        });
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, at);
    }

    private void OnToolbarClick(string key)
    {
        switch (key)
        {
            case "open":
                OpenWithDialog();
                break;
            case "thumbs":
                ShowThumbnails = !_showThumbs;
                break;
            case "prev":
                PreviousPage();
                break;
            case "next":
                NextPage();
                break;
            case "zoomout":
                ZoomOut();
                break;
            case "zoomin":
                ZoomIn();
                break;
            case "rotate":
                Rotation = _rotation + 90;
                break;
            case "night":
                NightMode = !_night;
                break;
            case "print":
                Print();
                break;
            default:
                if (!TextToolbarClick(key))
                {
                    AnnotToolbarClick(key);
                }

                break;
            case "zoom":
                {
                    if (_doc == null)
                    {
                        break;
                    }

                    Rectangle item = _buttons.First(((string Key, Rectangle Bounds, string Glyph, string Tip) b) => b.Key == "zoom").Bounds;
                    XContextMenuStrip menu = new XContextMenuStrip();
                    menu.Items.Add(new ToolStripMenuItem("Fit width", null, (object? _, EventArgs _) =>
                    {
                        ZoomMode = PdfZoomMode.FitWidth;
                    })
                    {
                        Checked = (_zoomMode == PdfZoomMode.FitWidth)
                    });
                    menu.Items.Add(new ToolStripMenuItem("Fit page", null, (object? _, EventArgs _) =>
                    {
                        ZoomMode = PdfZoomMode.FitPage;
                    })
                    {
                        Checked = (_zoomMode == PdfZoomMode.FitPage)
                    });
                    menu.Items.Add(new ToolStripSeparator());
                    float[] array = new float[8] { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f, 3f, 4f };
                    foreach (float num2 in array)
                    {
                        float zz = num2;
                        menu.Items.Add(new ToolStripMenuItem($"{num2 * 100f:0}%", null, (object? _, EventArgs _) =>
                        {
                            Zoom = zz;
                        })
                        {
                            Checked = (_zoomMode == PdfZoomMode.Custom && Math.Abs(_zoom - num2) < 0.01f)
                        });
                    }

                    menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
                    {
                        BeginInvoke(menu.Dispose);
                    };
                    menu.Show(this, new Point(item.Left, item.Bottom));
                    break;
                }
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_doc == null || SidePaneWheel(e))
        {
            return;
        }

        if (ThumbW > 0 && e.X < ThumbW)
        {
            _thumbScroll = Math.Clamp(
                _thumbScroll - Math.Sign(e.Delta) * S(120),
                0,
                Math.Max(0, ThumbContentHeight() - (Height - ToolbarH)));
            _thumbBar.Value = _thumbScroll;
            Invalidate();
            return;
        }

        if (Control.ModifierKeys.HasFlag(Keys.Control))
        {
            _zoomMode = PdfZoomMode.Custom;
            SetZoom(_zoom * ((e.Delta > 0) ? 1.15f : 0.86956525f), e.Location);
            return;
        }

        if (Control.ModifierKeys.HasFlag(Keys.Shift))
        {
            _scrollX -= Math.Sign(e.Delta) * S(80);
        }
        else
        {
            _scrollY -= Math.Sign(e.Delta) * S(40) * Math.Max(1, SystemInformation.MouseWheelScrollLines);
        }

        UpdateScroll();
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData)
    {
        Keys keys = keyData & Keys.KeyCode;
        bool flag = ((keys == Keys.Tab || (uint)(keys - 33) <= 7u) ? true : false);
        return flag || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (AnnotKeyDown(e) || TextKeyDown(e))
        {
            e.Handled = true;
            return;
        }

        int num = Height - ToolbarH - S(40);
        switch (e.KeyData)
        {
            default:
                return;
            case Keys.Down:
                _scrollY += S(40);
                break;
            case Keys.Up:
                _scrollY -= S(40);
                break;
            case Keys.Right:
                _scrollX += S(40);
                break;
            case Keys.Left:
                _scrollX -= S(40);
                break;
            case Keys.Space:
            case Keys.Next:
                _scrollY += num;
                break;
            case Keys.Prior:
            case Keys.Space | Keys.Shift:
                _scrollY -= num;
                break;
            case Keys.Home:
            case Keys.Home | Keys.Control:
                GoToPage(0);
                return;
            case Keys.End:
            case Keys.End | Keys.Control:
                GoToPage(PageCount - 1);
                return;
            case Keys.Add | Keys.Control:
            case Keys.Oemplus | Keys.Control:
                ZoomIn();
                return;
            case Keys.Subtract | Keys.Control:
            case Keys.OemMinus | Keys.Control:
                ZoomOut();
                return;
            case Keys.D0 | Keys.Control:
            case Keys.NumPad0 | Keys.Control:
                ZoomMode = PdfZoomMode.FitWidth;
                return;
            case Keys.R | Keys.Control:
                Rotation = _rotation + 90;
                return;
            case Keys.R | Keys.Shift | Keys.Control:
                Rotation = _rotation - 90;
                return;
            case Keys.P | Keys.Control:
                Print();
                return;
            case Keys.O | Keys.Control:
                if (_showOpen)
                {
                    OpenWithDialog();
                }

                return;
        }

        UpdateScroll();
        Invalidate();
        e.Handled = true;
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] array
            && array.Length > 0
            && array[0].EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            e.Effect = DragDropEffects.Copy;
        }
    }

    protected override async void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        object obj = e.Data?.GetData(DataFormats.FileDrop);
        string[] f = obj as string[];
        if (f != null && f.Length > 0)
        {
            await LoadFileAsync(f[0]);
        }
    }

    public Bitmap RenderPage(int index, float dpi = 150f)
    {
        if (_doc == null)
        {
            throw new InvalidOperationException("No document is open.");
        }

        SizeF sizeF = _doc.PageSizes[index];
        Bitmap bitmap = _doc.RenderPage(index, (int)Math.Round(sizeF.Width * dpi / 96f));
        if (_rotation != 0)
        {
            Bitmap bitmap2 = bitmap;
            int rotation = _rotation;
            if (1 == 0)
            {
            }

            RotateFlipType rotateFlipType = rotation switch
            {
                90 => RotateFlipType.Rotate90FlipNone,
                180 => RotateFlipType.Rotate180FlipNone,
                _ => RotateFlipType.Rotate270FlipNone,
            };
            if (1 == 0)
            {
            }

            bitmap2.RotateFlip(rotateFlipType);
        }

        return bitmap;
    }

    public void SavePageAsImage(int index, string path, float dpi = 150f)
    {
        using Bitmap bitmap = RenderPage(index, dpi);
        string text = Path.GetExtension(path).ToLowerInvariant();
        bitmap.Save(path, (text == ".jpg" || text == ".jpeg") ? ImageFormat.Jpeg : ImageFormat.Png);
    }

    public void CopyCurrentPage()
    {
        if (_doc == null)
        {
            return;
        }

        using Bitmap image = RenderPage(_currentPage);
        Clipboard.SetImage(image);
    }

    public void Print()
    {
        if (_doc == null)
        {
            return;
        }

        using PrintDocument printDocument = new PrintDocument
        {
            DocumentName = ((_fileName.Length > 0) ? _fileName : "Document")
        };
        using PrintDialog printDialog = new PrintDialog
        {
            Document = printDocument,
            AllowSomePages = true,
            AllowCurrentPage = true,
            UseEXDialog = true
        };
        printDocument.PrinterSettings.MinimumPage = 1;
        printDocument.PrinterSettings.MaximumPage = PageCount;
        printDocument.PrinterSettings.FromPage = 1;
        printDocument.PrinterSettings.ToPage = PageCount;
        if (printDialog.ShowDialog(FindForm()) == DialogResult.OK)
        {
            PrintTo(printDocument);
        }
    }

    public void PrintTo(PrintDocument pd)
    {
        if (_doc == null)
        {
            return;
        }

        PrinterSettings printerSettings = pd.PrinterSettings;
        int num = 0;
        int to = PageCount - 1;
        if (printerSettings.PrintRange == PrintRange.SomePages)
        {
            num = Math.Clamp(printerSettings.FromPage - 1, 0, PageCount - 1);
            to = Math.Clamp(printerSettings.ToPage - 1, num, PageCount - 1);
        }
        else if (printerSettings.PrintRange == PrintRange.CurrentPage)
        {
            num = (to = _currentPage);
        }

        int next = num;
        pd.PrintPage += OnPage;
        try
        {
            pd.Print();
        }
        finally
        {
            pd.PrintPage -= OnPage;
        }

        void OnPage(object? s, PrintPageEventArgs e)
        {
            Rectangle marginBounds = e.MarginBounds;
            SizeF sizeF = _doc.PageSizes[next];
            bool flag = sizeF.Width > sizeF.Height;
            using Bitmap bitmap = _doc.RenderPage(next, (int)Math.Round(sizeF.Width * 200f / 96f));
            if (flag != marginBounds.Width > marginBounds.Height)
            {
                bitmap.RotateFlip(RotateFlipType.Rotate90FlipNone);
            }

            float num2 = Math.Min((float)marginBounds.Width / (float)bitmap.Width, (float)marginBounds.Height / (float)bitmap.Height);
            RectangleF rect = new RectangleF(
                (float)marginBounds.Left + ((float)marginBounds.Width - (float)bitmap.Width * num2) / 2f,
                (float)marginBounds.Top + ((float)marginBounds.Height - (float)bitmap.Height * num2) / 2f,
                (float)bitmap.Width * num2,
                (float)bitmap.Height * num2);
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(bitmap, rect);
            next++;
            e.HasMorePages = next <= to;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CloseDocument();
            _tip?.Dispose();
            _generation.Dispose();
        }

        base.Dispose(disposing);
    }

    public static Color StampColor(string label)
    {
        string text = label.ToUpperInvariant();
        if (text.Contains("NOT")
            || text.Contains("REJECT")
            || text.Contains("VOID")
            || text.Contains("CONFIDENTIAL")
            || text.Contains("SECRET"))
        {
            return Color.FromArgb(200, 30, 45);
        }

        if (text.Contains("APPROVED")
            || text.Contains("FINAL")
            || text.Contains("COMPLETE")
            || text.Contains("REVIEWED")
            || text.Contains("PAID"))
        {
            return Color.FromArgb(22, 140, 70);
        }

        return Color.FromArgb(37, 99, 200);
    }

    internal static SizeF StampSize(string label)
    {
        float value = (float)(PdfContent.Width(label, 26.0, bold: true) * 96.0 / 72.0) + 44f;
        return new SizeF(Math.Clamp(value, 120f, 420f), 62f);
    }

    public async Task<PdfAnnotation?> MoveAnnotationAsync(PdfAnnotation annotation, RectangleF bounds)
    {
        if (_doc == null || !annotation.IsMovable)
        {
            return null;
        }

        SizeF size = _doc.PageSizes[annotation.Page];
        bounds = new RectangleF(
            Math.Clamp(bounds.X, 0f - bounds.Width + 8f, size.Width - 8f),
            Math.Clamp(bounds.Y, 0f - bounds.Height + 8f, size.Height - 8f),
            bounds.Width,
            bounds.Height);
        PdfAnnotation result = null;
        await Guard(async () =>
        {
            result = await _doc.UpdateAnnotationAsync(annotation.Transformed(bounds));
        });
        return result;
    }

    public async Task<PdfAnnotation?> AddStampAsync(int page, PointF center, string? label = null, Color? color = null)
    {
        if (_doc == null)
        {
            return null;
        }

        if (label == null)
        {
            label = _stampLabel;
        }

        SizeF sz = StampSize(label);
        return await AddStampAsync(
            page,
            new RectangleF(center.X - sz.Width / 2f, center.Y - sz.Height / 2f, sz.Width, sz.Height),
            label,
            color);
    }

    public async Task<PdfAnnotation?> AddStampAsync(int page, RectangleF bounds, string label, Color? color = null)
    {
        if (_doc == null)
        {
            return null;
        }

        PdfAnnotation result = null;
        PdfAnnotation a = new PdfAnnotation
        {
            Kind = PdfAnnotationKind.Stamp,
            Page = page,
            Bounds = bounds,
            Label = label,
            Color = (color ?? StampColor(label)),
            Author = Author,
            Created = DateTime.Now
        };
        await Guard(async () =>
        {
            result = await _doc.AddAnnotationAsync(a);
        });
        return result;
    }

    public async Task<PdfAnnotation?> AddSignatureAsync(int page, RectangleF bounds, Bitmap? signature = null)
    {
        Bitmap img = signature ?? _signature;
        if (_doc == null || img == null)
        {
            return null;
        }

        float aspect = (float)img.Width / (float)Math.Max(1, img.Height);
        if (bounds.Width / Math.Max(1f, bounds.Height) > aspect)
        {
            float w = bounds.Height * aspect;
            bounds = new RectangleF(bounds.X + (bounds.Width - w) / 2f, bounds.Y, w, bounds.Height);
        }
        else
        {
            float h = bounds.Width / aspect;
            bounds = new RectangleF(bounds.X, bounds.Y + (bounds.Height - h) / 2f, bounds.Width, h);
        }

        PdfAnnotation result = null;
        PdfAnnotation a = new PdfAnnotation
        {
            Kind = PdfAnnotationKind.Stamp,
            Page = page,
            Bounds = bounds,
            Label = "Signature",
            Image = img,
            Color = Color.Black,
            Author = Author,
            Created = DateTime.Now,
            ShowDetail = false
        };
        await Guard(async () =>
        {
            result = await _doc.AddAnnotationAsync(a);
        });
        return result;
    }

    private SizeF SignatureSize()
    {
        if (_signature == null)
        {
            return new SizeF(180f, 60f);
        }

        float num = (float)_signature.Width / (float)Math.Max(1, _signature.Height);
        return (num >= 3f) ? new SizeF(200f, 200f / num) : new SizeF(70f * num, 70f);
    }

    public Bitmap? ShowSignatureDialog()
    {
        Bitmap bitmap = PdfSignatureDialog.Create(FindForm(), Font);
        if (bitmap != null)
        {
            _signature?.Dispose();
            _signature = bitmap;
        }

        return bitmap;
    }

    private RectangleF ScreenRectOf(PdfAnnotation a)
    {
        return PageToScreen(a.Page, PageRect(a.Page), a.Bounds);
    }

    private int HandleAt(Point p)
    {
        PdfAnnotation selectedAnnot = _selectedAnnot;
        if ((object)selectedAnnot == null || !selectedAnnot.IsResizable || _tool != PdfViewerTool.Select)
        {
            return -1;
        }

        RectangleF rectangleF = RectangleF.Inflate(ScreenRectOf(selectedAnnot), S(3), S(3));
        PointF[] array = new PointF[4]
        {
            new PointF(rectangleF.Left, rectangleF.Top),
            new PointF(rectangleF.Right, rectangleF.Top),
            new PointF(rectangleF.Left, rectangleF.Bottom),
            new PointF(rectangleF.Right, rectangleF.Bottom)
        };
        float num = S(6);
        for (int i = 0; i < 4; i++)
        {
            if (Math.Abs((float)p.X - array[i].X) <= num && Math.Abs((float)p.Y - array[i].Y) <= num)
            {
                return i;
            }
        }

        return -1;
    }

    private void ArmDrag(PdfAnnotation a, PointF pagePoint, int handle)
    {
        _dragAnnot = a;
        _dragHandle = handle;
        _dragFrom = pagePoint;
        _dragBounds = a.Bounds;
        _annotDrag = ((handle < 0) ? AnnotDrag.Armed : AnnotDrag.Resize);
        Capture = true;
    }

    private bool DragMouseMove(MouseEventArgs e)
    {
        if (_annotDrag != AnnotDrag.None)
        {
            PdfAnnotation dragAnnot = _dragAnnot;
            if ((object)dragAnnot != null)
            {
                (int, PointF)? tuple = PagePoint(e.Location, nearest: true);
                if (tuple.HasValue)
                {
                    (int, PointF) valueOrDefault = tuple.GetValueOrDefault();
                    if (valueOrDefault.Item1 == dragAnnot.Page)
                    {
                        float num = valueOrDefault.Item2.X - _dragFrom.X;
                        float num2 = valueOrDefault.Item2.Y - _dragFrom.Y;
                        if (_annotDrag == AnnotDrag.Armed)
                        {
                            float num3 = PageScale(dragAnnot.Page);
                            if (Math.Abs(num * num3) < (float)SystemInformation.DragSize.Width
                                && Math.Abs(num2 * num3) < (float)SystemInformation.DragSize.Height)
                            {
                                return true;
                            }

                            _annotDrag = AnnotDrag.Move;
                        }

                        RectangleF bounds = dragAnnot.Bounds;
                        if (_annotDrag == AnnotDrag.Move)
                        {
                            _dragBounds = new RectangleF(bounds.X + num, bounds.Y + num2, bounds.Width, bounds.Height);
                        }
                        else
                        {
                            float num4 = bounds.Left;
                            float num5 = bounds.Top;
                            float num6 = bounds.Right;
                            float num7 = bounds.Bottom;
                            int dragHandle = _dragHandle;
                            if (dragHandle == 0 || dragHandle == 2)
                            {
                                num4 += num;
                            }
                            else
                            {
                                num6 += num;
                            }

                            dragHandle = _dragHandle;
                            if (dragHandle == 0 || dragHandle == 1)
                            {
                                num5 += num2;
                            }
                            else
                            {
                                num7 += num2;
                            }

                            if (dragAnnot.Kind == PdfAnnotationKind.Stamp && !Control.ModifierKeys.HasFlag(Keys.Shift))
                            {
                                float num8 = bounds.Width / Math.Max(1f, bounds.Height);
                                float num9 = Math.Abs(num6 - num4);
                                float num10 = num9 / num8;
                                dragHandle = _dragHandle;
                                if (dragHandle == 0 || dragHandle == 1)
                                {
                                    num5 = num7 - num10 * (float)Math.Sign((num7 - num5 == 0f) ? 1f : (num7 - num5));
                                }
                                else
                                {
                                    num7 = num5 + num10;
                                }
                            }

                            _dragBounds = RectangleF.FromLTRB(
                                Math.Min(num4, num6),
                                Math.Min(num5, num7),
                                Math.Max(num4, num6),
                                Math.Max(num5, num7));
                            if (_dragBounds.Width < 8f)
                            {
                                _dragBounds.Width = 8f;
                            }

                            if (_dragBounds.Height < 8f)
                            {
                                _dragBounds.Height = 8f;
                            }
                        }

                        Cursor cursor;
                        if (_annotDrag != AnnotDrag.Move)
                        {
                            int dragHandle = _dragHandle;
                            cursor = ((dragHandle == 0 || dragHandle == 3) ? Cursors.SizeNWSE : Cursors.SizeNESW);
                        }
                        else
                        {
                            cursor = Cursors.SizeAll;
                        }

                        Cursor = cursor;
                        Invalidate();
                        return true;
                    }
                }

                return true;
            }
        }

        return false;
    }

    private bool DragMouseUp()
    {
        if (_annotDrag == AnnotDrag.None)
        {
            return false;
        }

        AnnotDrag annotDrag = _annotDrag;
        PdfAnnotation dragAnnot = _dragAnnot;
        RectangleF dragBounds = _dragBounds;
        _annotDrag = AnnotDrag.None;
        _dragAnnot = null;
        Capture = false;
        Cursor = Cursors.Default;
        Invalidate();
        if (dragAnnot != null && (annotDrag == AnnotDrag.Move || annotDrag == AnnotDrag.Resize) && dragBounds != dragAnnot.Bounds)
        {
            MoveAnnotationAsync(dragAnnot, dragBounds);
        }

        return true;
    }

    private bool NudgeKey(KeyEventArgs e)
    {
        PdfAnnotation selectedAnnot = _selectedAnnot;
        if ((object)selectedAnnot == null || !selectedAnnot.IsMovable || _tool != PdfViewerTool.Select || _editKind != EditKind.None)
        {
            return false;
        }

        float num = ((!e.Shift) ? 1 : 10);
        Keys keyCode = e.KeyCode;
        if (1 == 0)
        {
        }

        (float, float) tuple = keyCode switch
        {
            Keys.Left => (0f - num, 0f),
            Keys.Right => (num, 0f),
            Keys.Up => (0f, 0f - num),
            Keys.Down => (0f, num),
            _ => (0f, 0f),
        };
        if (1 == 0)
        {
        }

        var (num2, num3) = tuple;
        if (num2 == 0f && num3 == 0f)
        {
            return false;
        }

        MoveAnnotationAsync(
            selectedAnnot,
            new RectangleF(
                selectedAnnot.Bounds.X + num2,
                selectedAnnot.Bounds.Y + num3,
                selectedAnnot.Bounds.Width,
                selectedAnnot.Bounds.Height));
        return true;
    }

    private void TrackPlacement(MouseEventArgs e)
    {
        PdfViewerTool tool = _tool;
        (int, PointF)? tuple = (((tool == PdfViewerTool.Stamp || tool == PdfViewerTool.Signature) && !_drawing)
            ? PagePoint(e.Location, nearest: false)
            : (((int, PointF)?)null));
        if (!object.Equals(tuple, _placeAt))
        {
            _placeAt = tuple;
            Invalidate();
        }
    }

    private void PlaceAt(int page, RectangleF dragged, PointF click)
    {
        bool flag = dragged.Width >= 12f && dragged.Height >= 8f;
        if (_tool == PdfViewerTool.Stamp)
        {
            if (!flag)
            {
                AddStampAsync(page, click);
            }
            else
            {
                AddStampAsync(page, dragged, _stampLabel);
            }
        }
        else if (_signature != null || ShowSignatureDialog() != null)
        {
            SizeF sizeF = SignatureSize();
            AddSignatureAsync(
                page,
                flag ? dragged : new RectangleF(click.X - sizeF.Width / 2f, click.Y - sizeF.Height / 2f, sizeF.Width, sizeF.Height));
        }
    }

    private void PaintPlacementAndDrag(Graphics g, int page, RectangleF screenPage)
    {
        XTheme theme = XControl.Theme;
        AnnotDrag annotDrag = _annotDrag;
        if (annotDrag == AnnotDrag.Move || annotDrag == AnnotDrag.Resize)
        {
            PdfAnnotation dragAnnot = _dragAnnot;
            if ((object)dragAnnot != null && dragAnnot.Page == page)
            {
                RectangleF rect = PageToScreen(page, screenPage, _dragBounds);
                using (SolidBrush brush = new SolidBrush(ColorUtil.WithAlpha(theme.Accent, 40)))
                {
                    g.FillRectangle(brush, rect);
                }

                using Pen pen = new Pen(theme.Accent, Math.Max(1f, S(1.5f)))
                {
                    DashStyle = DashStyle.Dash
                };
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
            }
        }

        (int, PointF)? placeAt = _placeAt;
        if (!placeAt.HasValue)
        {
            return;
        }

        (int, PointF) valueOrDefault = placeAt.GetValueOrDefault();
        if (valueOrDefault.Item1 != page || _drawing)
        {
            return;
        }

        float num = screenPage.Width / DisplaySize(page).Width;
        if (_tool == PdfViewerTool.Stamp)
        {
            SizeF sizeF = StampSize(_stampLabel);
            RectangleF rectangleF = PageToScreen(
                page,
                screenPage,
                new RectangleF(
                    valueOrDefault.Item2.X - sizeF.Width / 2f,
                    valueOrDefault.Item2.Y - sizeF.Height / 2f,
                    sizeF.Width,
                    sizeF.Height));
            Color color = Color.FromArgb(150, StampColor(_stampLabel));
            using Pen pen2 = new Pen(color, Math.Max(1.5f, 2.4f * num));
            using GraphicsPath path = Painter.RoundRect(rectangleF, Math.Min(rectangleF.Height * 0.18f, 8f * num));
            g.DrawPath(pen2, path);
            using Font font = new Font("Segoe UI", Math.Max(6f, rectangleF.Height * 0.36f), FontStyle.Bold, GraphicsUnit.Pixel);
            TextRenderer.DrawText(
                g,
                _stampLabel,
                font,
                Rectangle.Round(rectangleF),
                color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            return;
        }

        if (_signature != null)
        {
            SizeF sizeF2 = SignatureSize();
            RectangleF value = PageToScreen(
                page,
                screenPage,
                new RectangleF(
                    valueOrDefault.Item2.X - sizeF2.Width / 2f,
                    valueOrDefault.Item2.Y - sizeF2.Height / 2f,
                    sizeF2.Width,
                    sizeF2.Height));
            ColorMatrix colorMatrix = new ColorMatrix
            {
                Matrix33 = 0.55f
            };
            using ImageAttributes imageAttributes = new ImageAttributes();
            imageAttributes.SetColorMatrix(colorMatrix);
            g.DrawImage(_signature, Rectangle.Round(value), 0, 0, _signature.Width, _signature.Height, GraphicsUnit.Pixel, imageAttributes);
        }
    }

    private void ShowStampMenu(Rectangle at)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        foreach (string standardStamp in StandardStamps)
        {
            string label = standardStamp;
            menu.Items.Add(new ToolStripMenuItem(label, null, (object? _, EventArgs _) =>
            {
                StampLabel = label;
                Tool = PdfViewerTool.Stamp;
            })
            {
                Checked = (_stampLabel == label && _tool == PdfViewerTool.Stamp),
                ForeColor = StampColor(label)
            });
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Custom text…", null, (object? _, EventArgs _) =>
        {
            string text = PromptText("Custom stamp", "Text on the stamp", StandardStamps.Contains(_stampLabel) ? "" : _stampLabel);
            if (!string.IsNullOrWhiteSpace(text))
            {
                StampLabel = text.ToUpperInvariant();
                Tool = PdfViewerTool.Stamp;
            }
        }));
        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, new Point(at.Left, at.Bottom));
    }

    private void ShowSignatureMenu(Rectangle at)
    {
        XContextMenuStrip menu = new XContextMenuStrip();
        if (_signature != null)
        {
            menu.Items.Add(new ToolStripMenuItem("Place my signature", null, (object? _, EventArgs _) =>
            {
                Tool = PdfViewerTool.Signature;
            }));
        }

        menu.Items.Add(new ToolStripMenuItem((_signature == null)
            ? "Create signature…"
            : "New signature…", null, (object? _, EventArgs _) =>
        {
            if (ShowSignatureDialog() != null)
            {
                Tool = PdfViewerTool.Signature;
            }
        }));
        if (_signature != null)
        {
            menu.Items.Add(new ToolStripMenuItem("Forget my signature", null, (object? _, EventArgs _) =>
            {
                Signature = null;
                if (_tool == PdfViewerTool.Signature)
                {
                    Tool = PdfViewerTool.Select;
                }
            }));
        }

        menu.Closed += (object? _, ToolStripDropDownClosedEventArgs _) =>
        {
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, new Point(at.Left, at.Bottom));
    }

    private string? PromptText(string title, string label, string initial)
    {
        using PdfTextPromptForm form = new PdfTextPromptForm(title, label, initial, Font);
        return form.ShowDialog(FindForm()) == DialogResult.OK ? form.Answer : null;
    }

    public void ShowFindBar()
    {
        if (_doc != null)
        {
            _findOpen = true;
            Relayout(keepPage: true);
            _find.Focus();
            _find.InnerTextBox.SelectAll();
        }
    }

    public void CloseFindBar()
    {
        _findOpen = false;
        _searchCts?.Cancel();
        _hits = Array.Empty<PdfSearchResult>();
        _hitIndex = -1;
        Relayout(keepPage: true);
        Focus();
    }

    public async Task FindAsync(string text, bool matchCase = false, bool wholeWord = false)
    {
        if (_find.Text != text)
        {
            _syncingFind = true;
            try
            {
                _find.Text = text;
            }
            finally
            {
                _syncingFind = false;
            }
        }

        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();
        CancellationToken token = _searchCts.Token;
        _matchCase = matchCase;
        _wholeWord = wholeWord;
        if (_doc == null || string.IsNullOrWhiteSpace(text))
        {
            _hits = Array.Empty<PdfSearchResult>();
            _hitIndex = -1;
            _searching = false;
            Invalidate();
            return;
        }

        _searching = true;
        Invalidate();
        try
        {
            IReadOnlyList<PdfSearchResult> hits = await _doc.SearchAsync(text, matchCase, wholeWord, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            _hits = hits;
            _hitIndex = -1;
            if (hits.Count > 0)
            {
                int i;
                for (i = 0; i < hits.Count && hits[i].Page < _currentPage; i++)
                {
                }

                GoToResult((i < hits.Count) ? i : 0);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                _searching = false;
                Invalidate();
            }
        }

        SearchCompleted?.Invoke(this, EventArgs.Empty);
    }

    public void FindNext()
    {
        if (_hits.Count > 0)
        {
            GoToResult((_hitIndex + 1) % _hits.Count);
        }
    }

    public void FindPrevious()
    {
        if (_hits.Count > 0)
        {
            GoToResult((_hitIndex - 1 + _hits.Count) % _hits.Count);
        }
    }

    private void GoToResult(int i)
    {
        _hitIndex = i;
        PdfSearchResult pdfSearchResult = _hits[i];
        if (pdfSearchResult.Bounds.Count > 0)
        {
            ScrollIntoView(pdfSearchResult.Page, pdfSearchResult.Bounds[0]);
        }
        else
        {
            GoToPage(pdfSearchResult.Page);
        }

        Invalidate();
    }

    public async Task<string> GetSelectedTextAsync()
    {
        if (!HasSelection || _doc == null)
        {
            return "";
        }

        ((int, int), (int, int)) tuple = Ordered();
        (int Page, int Index) a = tuple.Item1;
        (int Page, int Index) b = tuple.Item2;
        StringBuilder sb = new StringBuilder();
        var (p, _) = a;
        for (; p <= b.Page; p++)
        {
            PdfPageText t = await _doc.GetPageTextAsync(p);
            int start = ((p == a.Page) ? a.Index : 0);
            int end = ((p == b.Page) ? b.Index : t.Text.Length);
            if (end > start)
            {
                sb.Append(t.Text, start, Math.Min(end, t.Text.Length) - start);
            }

            if (p < b.Page)
            {
                sb.Append(Environment.NewLine);
            }
        }

        return sb.ToString().Replace("\n", Environment.NewLine).Replace("\r\r\n", "\r\n");
    }

    public async Task CopyAsync()
    {
        if (!HasSelection)
        {
            CopyCurrentPage();
            return;
        }

        string text = await GetSelectedTextAsync();
        if (text.Length > 0)
        {
            OnUi(() =>
            {
                Clipboard.SetText(text);
            });
        }
    }

    public async void SelectAll()
    {
        if (_doc == null || PageCount == 0)
        {
            return;
        }

        XPdfDocument doc = _doc;
        PdfPageText last = await _doc.GetPageTextAsync(PageCount - 1);
        OnUi(() =>
        {
            if (_doc == doc)
            {
                _texts[PageCount - 1] = last;
                _selAnchor = (0, 0);
                _selEnd = (PageCount - 1, last.Text.Length);
                for (int i = 0; i < PageCount; i++)
                {
                    EnsureText(i);
                }

                Invalidate();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    private void OnUi(Action a)
    {
        if (!InvokeRequired)
        {
            a();
        }
        else if (IsHandleCreated && !IsDisposed)
        {
            Invoke(a);
        }
    }

    public void ClearSelection()
    {
        if (_selAnchor.HasValue)
        {
            _selAnchor = (_selEnd = null);
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ScrollIntoView(int page, RectangleF pageRect)
    {
        if (_layout.Count > page)
        {
            GoToPage(page);
            RectangleF screenPage = PageRect(page);
            RectangleF rectangleF = PageToScreen(page, screenPage, pageRect);
            Rectangle view = View;
            if (rectangleF.Top < (float)(view.Top + S(40)) || rectangleF.Bottom > (float)(view.Bottom - S(40)))
            {
                _scrollY += (int)(rectangleF.Top - ((float)view.Top + (float)view.Height / 3f));
            }

            if (rectangleF.Left < (float)view.Left || rectangleF.Right > (float)view.Right)
            {
                _scrollX += (int)(rectangleF.Left - ((float)view.Left + (float)view.Width / 3f));
            }

            UpdateScroll();
            Invalidate();
        }
    }

    private RectangleF PageToScreen(int page, RectangleF screenPage, RectangleF r)
    {
        PointF pointF = PagePointToScreen(page, screenPage, new PointF(r.Left, r.Top));
        PointF pointF2 = PagePointToScreen(page, screenPage, new PointF(r.Right, r.Bottom));
        return RectangleF.FromLTRB(
            Math.Min(pointF.X, pointF2.X),
            Math.Min(pointF.Y, pointF2.Y),
            Math.Max(pointF.X, pointF2.X),
            Math.Max(pointF.Y, pointF2.Y));
    }

    private PointF PagePointToScreen(int page, RectangleF screenPage, PointF p)
    {
        SizeF sizeF = _doc.PageSizes[page];
        int rotation = _rotation;
        if (1 == 0)
        {
        }

        PointF pointF = rotation switch
        {
            90 => new PointF(sizeF.Height - p.Y, p.X),
            180 => new PointF(sizeF.Width - p.X, sizeF.Height - p.Y),
            270 => new PointF(p.Y, sizeF.Width - p.X),
            _ => p,
        };
        if (1 == 0)
        {
        }

        PointF pointF2 = pointF;
        float num = screenPage.Width / DisplaySize(page).Width;
        return new PointF(screenPage.Left + pointF2.X * num, screenPage.Top + pointF2.Y * num);
    }

    private PointF ScreenToPage(int page, RectangleF screenPage, Point s)
    {
        SizeF sizeF = _doc.PageSizes[page];
        float num = screenPage.Width / DisplaySize(page).Width;
        float num2 = ((float)s.X - screenPage.Left) / num;
        float num3 = ((float)s.Y - screenPage.Top) / num;
        int rotation = _rotation;
        if (1 == 0)
        {
        }

        PointF result = rotation switch
        {
            90 => new PointF(num3, sizeF.Height - num2),
            180 => new PointF(sizeF.Width - num2, sizeF.Height - num3),
            270 => new PointF(sizeF.Width - num3, num2),
            _ => new PointF(num2, num3),
        };
        if (1 == 0)
        {
        }

        return result;
    }

    private int PageAt(Point p, bool nearest)
    {
        int result = -1;
        float num = float.MaxValue;
        for (int i = 0; i < _layout.Count; i++)
        {
            RectangleF rectangleF = PageRect(i);
            if (rectangleF.Contains(p))
            {
                return i;
            }

            if (nearest)
            {
                float num2;
                if ((float)p.Y < rectangleF.Top)
                {
                    num2 = rectangleF.Top - (float)p.Y;
                }
                else
                {
                    num2 = (((float)p.Y > rectangleF.Bottom) ? ((float)p.Y - rectangleF.Bottom) : 0f);
                }

                if (num2 < num)
                {
                    num = num2;
                    result = i;
                }
            }
        }

        return result;
    }

    private void EnsureText(int page)
    {
        if (_doc == null || _texts.ContainsKey(page) || !_textPending.Add(page))
        {
            return;
        }

        XPdfDocument doc = _doc;
        doc.GetPageTextAsync(page).ContinueWith((Task<PdfPageText> t) =>
        {
            if (t.Status == TaskStatus.RanToCompletion)
            {
                BeginInvokeSafe(() =>
                {
                    _textPending.Remove(page);
                    if (_doc == doc)
                    {
                        _texts[page] = t.Result;
                        Invalidate();
                    }
                });
            }
        }, TaskScheduler.Default);
    }

    private void EnsureLinks(int page)
    {
        if (_doc == null || _links.ContainsKey(page) || !_linkPending.Add(page))
        {
            return;
        }

        XPdfDocument doc = _doc;
        doc.GetLinksAsync(page).ContinueWith((Task<IReadOnlyList<PdfLink>> t) =>
        {
            if (t.Status == TaskStatus.RanToCompletion)
            {
                BeginInvokeSafe(() =>
                {
                    _linkPending.Remove(page);
                    if (_doc == doc)
                    {
                        _links[page] = t.Result;
                    }
                });
            }
        }, TaskScheduler.Default);
    }

    private async void LoadOutline()
    {
        XPdfDocument doc = _doc;
        if (doc == null)
        {
            return;
        }

        IReadOnlyList<PdfOutlineItem> outline = await doc.GetOutlineAsync();
        if (_doc != doc)
        {
            return;
        }

        _outline = outline;
        foreach (PdfOutlineItem item in outline)
        {
            _expanded.Add(item);
        }

        Relayout(keepPage: true);
    }

    private void ResetTextState()
    {
        _texts.Clear();
        _links.Clear();
        _textPending.Clear();
        _linkPending.Clear();
        _searchCts?.Cancel();
        _hits = Array.Empty<PdfSearchResult>();
        _hitIndex = -1;
        _searching = false;
        _selAnchor = (_selEnd = null);
        _selecting = false;
        _hotLink = null;
        _outline = Array.Empty<PdfOutlineItem>();
        _expanded.Clear();
        _outlineMode = false;
        _outlineScroll = 0;
    }

    private void InitText()
    {
        _find.Visible = false;
        _find.TextChanged += async (object? _, EventArgs _) =>
        {
            if (!_syncingFind)
            {
                await FindAsync(_find.Text, _matchCase, _wholeWord);
            }
        };
        _find.KeyDown += (object? _, KeyEventArgs e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Return:
                case Keys.F3:
                    if (e.Shift)
                    {
                        FindPrevious();
                    }
                    else
                    {
                        FindNext();
                    }

                    e.SuppressKeyPress = true;
                    break;
                case Keys.Escape:
                    CloseFindBar();
                    e.SuppressKeyPress = true;
                    break;
            }
        };
        Controls.Add(_find);
    }

    private void LayoutFindBar(ref int unused)
    {
        _find.Visible = _findOpen && _doc != null;
        int y;
        int x;
        int b;
        if (_findOpen)
        {
            y = (_showToolbar ? S(44) : 0) + S(4);
            x = S(8);
            b = S(30);
            _find.SetBounds(x, y, S(260), S(32));
            x += S(268);
            Btn("find_prev", "E70E", "Previous match (Shift+Enter)");
            Btn("find_next", "E70D", "Next match (Enter)");
            x += S(6);
            Btn("find_case", "", "Match case", S(34));
            Btn("find_word", "", "Whole words", S(40));
            x += S(8);
            _buttons.Add(("find_status", new Rectangle(x, y + 1, S(160), b), "", ""));
            _buttons.Add(("find_close", new Rectangle(Width - S(8) - b, y + 1, b, b), "E711", "Close (Esc)"));
        }

        void Btn(string key, string glyph, string tip, int w = 0)
        {
            _buttons.Add((key, new Rectangle(x, y + 1, (w > 0) ? w : b, b), glyph, tip));
            x += ((w > 0) ? w : b) + S(2);
        }
    }

    private bool PaintSpecialButton(Graphics g, XTheme t, string key, Rectangle r)
    {
        if (PaintAnnotButton(g, t, key, r))
        {
            return true;
        }

        switch (key)
        {
            case "find_case":
            case "find_word":
                {
                    bool flag = ((key == "find_case") ? _matchCase : _wholeWord);
                    if (flag)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 60), r, S(4f), CornerShape);
                    }
                    else if (_hotButton == key)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), r, S(4f), CornerShape);
                    }

                    using (Font font = new Font(Font, (!(key == "find_case")) ? FontStyle.Underline : FontStyle.Regular))
                    {
                        TextRenderer.DrawText(
                            g,
                            (key == "find_case") ? "Aa" : "ab",
                            font,
                            r,
                            flag ? t.Text : t.TextMuted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }

                    return true;
                }

            case "find_status":
                {
                    string text;
                    if (_searching)
                    {
                        text = "Searching…";
                    }
                    else if (_find.Text.Trim().Length != 0)
                    {
                        text = ((_hits.Count == 0) ? "No results" : $"{_hitIndex + 1} of {_hits.Count}");
                    }
                    else
                    {
                        text = "";
                    }

                    TextRenderer.DrawText(
                        g,
                        text,
                        Font,
                        r,
                        (_hits.Count == 0 && !_searching && _find.Text.Trim().Length > 0) ? t.Danger : t.TextMuted,
                        TextFormatFlags.VerticalCenter);
                    return true;
                }

            default:
                return false;
        }
    }

    private bool TextToolbarClick(string key)
    {
        switch (key)
        {
            case "find":
                if (_findOpen)
                {
                    CloseFindBar();
                }
                else
                {
                    ShowFindBar();
                }

                return true;
            case "find_prev":
                FindPrevious();
                return true;
            case "find_next":
                FindNext();
                return true;
            case "find_case":
                FindAsync(_find.Text, !_matchCase, _wholeWord);
                return true;
            case "find_word":
                FindAsync(_find.Text, _matchCase, !_wholeWord);
                return true;
            case "find_close":
                CloseFindBar();
                return true;
            default:
                return false;
        }
    }

    private ((int Page, int Index) Start, (int Page, int Index) End) Ordered()
    {
        (int, int) value = _selAnchor.Value;
        (int, int) value2 = _selEnd.Value;
        return (value.Item1 < value2.Item1 || (value.Item1 == value2.Item1 && value.Item2 <= value2.Item2))
            ? (Start: value, End: value2)
            : (Start: value2, End: value);
    }

    private void PaintPageOverlay(Graphics g, int page, RectangleF screenPage)
    {
        EnsureText(page);
        EnsureLinks(page);
        XTheme theme = XControl.Theme;
        if (_hits.Count > 0)
        {
            using SolidBrush brush = new SolidBrush(Color.FromArgb(_night ? 90 : 110, 255, 196, 0));
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hits[i].Page != page)
                {
                    continue;
                }

                foreach (RectangleF bound in _hits[i].Bounds)
                {
                    RectangleF rect = PageToScreen(page, screenPage, bound);
                    rect.Inflate(1f, 1f);
                    if (i == _hitIndex)
                    {
                        using SolidBrush brush2 = new SolidBrush(Color.FromArgb(140, 255, 120, 0));
                        g.FillRectangle(brush2, rect);
                        using Pen pen = new Pen(Color.FromArgb(230, 230, 90, 0), Math.Max(1f, S(1.5f)));
                        g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
                    }
                    else
                    {
                        g.FillRectangle(brush, rect);
                    }
                }
            }
        }

        if (HasSelection && _texts.TryGetValue(page, out PdfPageText value))
        {
            ((int Page, int Index) Start, (int Page, int Index) End) tuple = Ordered();
            (int, int) item = tuple.Start;
            (int, int) item2 = tuple.End;
            if (page >= item.Item1 && page <= item2.Item1)
            {
                int num = ((page == item.Item1) ? item.Item2 : 0);
                int num2 = ((page == item2.Item1) ? item2.Item2 : value.Text.Length);
                using SolidBrush brush3 = new SolidBrush(ColorUtil.WithAlpha(theme.Accent, 90));
                foreach (RectangleF item3 in value.RangeBounds(num, num2 - num))
                {
                    g.FillRectangle(brush3, PageToScreen(page, screenPage, item3));
                }
            }
        }

        if (_hotLink != null && _links.TryGetValue(page, out IReadOnlyList<PdfLink> value2) && value2.Contains(_hotLink))
        {
            RectangleF rectangleF = PageToScreen(page, screenPage, _hotLink.Bounds);
            using Pen pen2 = new Pen(ColorUtil.WithAlpha(theme.Accent, 200), 1f);
            g.DrawRectangle(pen2, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height);
        }

        PaintAnnotationOverlay(g, page, screenPage);
    }

    private (int Page, PointF Point)? PagePoint(Point p, bool nearest)
    {
        int num = PageAt(p, nearest);
        if (num < 0)
        {
            return null;
        }

        return (num, ScreenToPage(num, PageRect(num), p));
    }

    private PdfLink? LinkAt(Point p)
    {
        (int, PointF)? tuple = PagePoint(p, nearest: false);
        if (tuple.HasValue)
        {
            (int Page, PointF Point) pp = tuple.GetValueOrDefault();
            if (_links.TryGetValue(pp.Page, out IReadOnlyList<PdfLink> value))
            {
                return value.LastOrDefault((PdfLink l) => RectangleF.Inflate(l.Bounds, 1f, 1f).Contains(pp.Point));
            }
        }

        return null;
    }

    private bool TextMouseMove(MouseEventArgs e)
    {
        if (_doc == null)
        {
            return false;
        }

        if (_selectArmed && !_selecting && (Math.Abs(e.X - _downAt.X) > 3 || Math.Abs(e.Y - _downAt.Y) > 3))
        {
            _selecting = true;
        }

        (int, PointF)? tuple;
        if (_selecting)
        {
            Rectangle view = View;
            if (e.Y > view.Bottom)
            {
                _scrollY += Math.Min(S(40), e.Y - view.Bottom);
                UpdateScroll();
            }
            else if (e.Y < view.Top)
            {
                _scrollY -= Math.Min(S(40), view.Top - e.Y);
                UpdateScroll();
            }

            tuple = PagePoint(e.Location, nearest: true);
            if (tuple.HasValue)
            {
                (int, PointF) valueOrDefault = tuple.GetValueOrDefault();
                if (_texts.TryGetValue(valueOrDefault.Item1, out PdfPageText value))
                {
                    int num = value.HitTest(valueOrDefault.Item2);
                    if (num >= 0)
                    {
                        _selEnd = (valueOrDefault.Item1, num);
                        Invalidate();
                    }
                }
            }

            Cursor = Cursors.IBeam;
            return true;
        }

        if (!View.Contains(e.Location))
        {
            if (_hotLink != null)
            {
                _hotLink = null;
                Invalidate();
            }

            return false;
        }

        PdfLink pdfLink = LinkAt(e.Location);
        if (pdfLink != _hotLink)
        {
            _hotLink = pdfLink;
            Invalidate();
            if (pdfLink != null)
            {
                (_tip ?? (_tip = new XToolTip())).ShowAt(
                    pdfLink.Uri ?? $"Go to page {pdfLink.Page + 1}",
                    this,
                    new Point(e.X + S(14), e.Y + S(18)),
                    3000);
            }
            else
            {
                _tip?.Hide(this);
            }
        }

        if (pdfLink != null)
        {
            Cursor = Cursors.Hand;
            return true;
        }

        tuple = PagePoint(e.Location, nearest: false);
        if (tuple.HasValue)
        {
            (int, PointF) valueOrDefault2 = tuple.GetValueOrDefault();
            if (_texts.TryGetValue(valueOrDefault2.Item1, out PdfPageText value2) && value2.IsOverText(valueOrDefault2.Item2))
            {
                Cursor = Cursors.IBeam;
                return true;
            }
        }

        return false;
    }

    private bool TextMouseDown(MouseEventArgs e)
    {
        if (_doc == null || !View.Contains(e.Location))
        {
            return false;
        }

        _downAt = e.Location;
        PdfLink pdfLink = LinkAt(e.Location);
        if ((object)pdfLink != null)
        {
            _pressedLink = pdfLink;
            return true;
        }

        (int, PointF)? tuple = PagePoint(e.Location, nearest: false);
        if (tuple.HasValue)
        {
            (int, PointF) valueOrDefault = tuple.GetValueOrDefault();
            if (_texts.TryGetValue(valueOrDefault.Item1, out PdfPageText value) && value.IsOverText(valueOrDefault.Item2))
            {
                int num = value.HitTest(valueOrDefault.Item2);
                if (e.Clicks == 2)
                {
                    (int Start, int Length) tuple2 = value.WordAt(Math.Max(0, num - ((num > 0 && num == value.Text.Length) ? 1 : 0)));
                    int item = tuple2.Start;
                    int item2 = tuple2.Length;
                    _selAnchor = (valueOrDefault.Item1, item);
                    _selEnd = (valueOrDefault.Item1, item + item2);
                    Invalidate();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    return true;
                }

                if (e.Clicks >= 3)
                {
                    int num2 = num;
                    int i = num;
                    while (num2 > 0 && value.Text[num2 - 1] != '\n')
                    {
                        num2--;
                    }

                    for (; i < value.Text.Length && value.Text[i] != '\n'; i++)
                    {
                    }

                    _selAnchor = (valueOrDefault.Item1, num2);
                    _selEnd = (valueOrDefault.Item1, i);
                    Invalidate();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    return true;
                }

                _selAnchor = (_selEnd = (valueOrDefault.Item1, num));
                _selectArmed = true;
                Capture = true;
                Invalidate();
                return true;
            }
        }

        ClearSelection();
        return false;
    }

    private void TextMouseUp(MouseEventArgs e)
    {
        PdfLink pressedLink = _pressedLink;
        if ((object)pressedLink != null)
        {
            _pressedLink = null;
            if (Math.Abs(e.X - _downAt.X) < 5 && Math.Abs(e.Y - _downAt.Y) < 5 && LinkAt(e.Location) == pressedLink)
            {
                FollowLink(pressedLink);
            }
        }

        if (_selectArmed || _selecting)
        {
            bool selecting = _selecting;
            _selectArmed = (_selecting = false);
            Capture = false;
            if (!HasSelection)
            {
                _selAnchor = (_selEnd = null);
            }

            if (selecting)
            {
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    private void FollowLink(PdfLink link)
    {
        PdfLinkEventArgs e = new PdfLinkEventArgs(link);
        LinkClicked?.Invoke(this, e);
        if (e.Cancel)
        {
            return;
        }

        if (link.Uri != null)
        {
            if (!Uri.TryCreate(link.Uri, UriKind.Absolute, out Uri result))
            {
                return;
            }

            string scheme = result.Scheme;
            if (scheme == "http" || scheme == "https" || scheme == "mailto")
            {
                try
                {
                    Process.Start(new ProcessStartInfo(result.AbsoluteUri)
                    {
                        UseShellExecute = true
                    });
                }
                catch (Win32Exception)
                {
                }
            }
        }
        else
        {
            GoToTarget(link.Page, link.Top);
        }
    }

    private void GoToTarget(int page, float? top)
    {
        if (page < 0 || page >= _layout.Count)
        {
            return;
        }

        GoToPage(page);
        if (top.HasValue)
        {
            float valueOrDefault = top.GetValueOrDefault();
            if (_rotation == 0)
            {
                float num = _layout[page].Height / DisplaySize(page).Height;
                _scrollY = (int)(_layout[page].Top + valueOrDefault * num - (float)Gap);
                UpdateScroll();
                Invalidate();
            }
        }
    }

    private bool TextKeyDown(KeyEventArgs e)
    {
        switch (e.KeyData)
        {
            case Keys.F | Keys.Control:
                ShowFindBar();
                return true;
            case Keys.F3:
                FindNext();
                return true;
            case Keys.F3 | Keys.Shift:
                FindPrevious();
                return true;
            case Keys.A | Keys.Control:
                SelectAll();
                return true;
            case Keys.Insert | Keys.Control:
            case Keys.C | Keys.Control:
                CopyAsync();
                return true;
            case Keys.Escape:
                if (HasSelection)
                {
                    ClearSelection();
                    return true;
                }

                if (!_findOpen)
                {
                    break;
                }

                CloseFindBar();
                return true;
        }

        return false;
    }

    private Rectangle SideTab(int i)
    {
        int num = (ThumbW - S(26)) / 2;
        return new Rectangle(S(8) + i * (num + S(4)), ToolbarH + S(6), num, S(28));
    }

    private void FlattenOutline()
    {
        _outlineRows.Clear();
        Walk(_outline, 0);
        void Walk(IEnumerable<PdfOutlineItem> items, int level)
        {
            foreach (PdfOutlineItem item in items)
            {
                _outlineRows.Add((item, level));
                if (item.Children.Count > 0 && _expanded.Contains(item))
                {
                    Walk(item.Children, level + 1);
                }
            }
        }
    }

    private bool PaintSideHeader(Graphics g, XTheme t)
    {
        if (SideHeaderH == 0)
        {
            return false;
        }

        for (int i = 0; i < 2; i++)
        {
            Rectangle rectangle = SideTab(i);
            bool flag = i == 1 == _outlineMode;
            if (flag)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 55), rectangle, S(4f), CornerShape);
            }
            else if (_hotButton == $"side{i}")
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 16), rectangle, S(4f), CornerShape);
            }

            TextRenderer.DrawText(
                g,
                (i == 0) ? "Pages" : "Outline",
                Font,
                rectangle,
                flag ? t.Text : t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        if (!_outlineMode)
        {
            return false;
        }

        FlattenOutline();
        Rectangle clip = new Rectangle(0, OutlineTop, ThumbW - S(10), Height - OutlineTop);
        GraphicsState gstate = g.Save();
        g.SetClip(clip);
        int num = clip.Top + S(4) - _outlineScroll;
        int num2 = 0;
        while (num2 < _outlineRows.Count)
        {
            if (num + OutlineRowH >= clip.Top)
            {
                if (num > clip.Bottom)
                {
                    break;
                }

                (PdfOutlineItem Item, int Level) tuple = _outlineRows[num2];
                PdfOutlineItem item = tuple.Item;
                int item2 = tuple.Level;
                Rectangle rectangle2 = new Rectangle(S(4), num, clip.Width - S(6), OutlineRowH);
                bool flag2 = item.Page == _currentPage;
                if (num2 == _hotOutline)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 16), rectangle2, S(4f), CornerShape);
                }

                int num3 = S(6) + item2 * S(12);
                if (item.Children.Count > 0)
                {
                    Painter.Chevron(
                        g,
                        t.TextMuted,
                        new RectangleF(rectangle2.Left + num3, rectangle2.Top, S(14f), rectangle2.Height),
                        S(6f),
                        _expanded.Contains(item) ? ArrowDirection.Down : ArrowDirection.Right,
                        S(1.3f));
                }

                Graphics dc = g;
                string title = item.Title;
                Font font = Font;
                Rectangle bounds = Rectangle.FromLTRB(
                    rectangle2.Left + num3 + S(16),
                    rectangle2.Top,
                    rectangle2.Right - S(4),
                    rectangle2.Bottom);
                Color foreColor;
                if (item.Page < 0)
                {
                    foreColor = t.TextMuted;
                }
                else
                {
                    foreColor = (flag2 ? t.Text : ColorUtil.Blend(t.Text, t.TextMuted, 0.3f));
                }

                TextRenderer.DrawText(
                    dc,
                    title,
                    font,
                    bounds,
                    foreColor,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
                if (flag2)
                {
                    Painter.FillShape(
                        g,
                        t.Accent,
                        new RectangleF(
                            rectangle2.Left,
                            (float)rectangle2.Top + (float)rectangle2.Height * 0.25f,
                            S(3f),
                            (float)rectangle2.Height * 0.5f),
                        S(1.5f),
                        CornerShape);
                }
            }

            num2++;
            num += OutlineRowH;
        }

        g.Restore(gstate);
        return true;
    }

    private int OutlineRowAt(Point p)
    {
        if (!_outlineMode || p.X >= ThumbW - S(10) || p.Y < OutlineTop)
        {
            return -1;
        }

        int num = (p.Y - OutlineTop - S(4) + _outlineScroll) / OutlineRowH;
        return (num >= 0 && num < _outlineRows.Count) ? num : (-1);
    }

    private bool SidePaneMouseDown(MouseEventArgs e)
    {
        if (ThumbW == 0 || e.X >= ThumbW)
        {
            return false;
        }

        if (SideHeaderH > 0)
        {
            for (int i = 0; i < 2; i++)
            {
                if (SideTab(i).Contains(e.Location))
                {
                    _outlineMode = i == 1;
                    Invalidate();
                    return true;
                }
            }
        }

        int num = OutlineRowAt(e.Location);
        if (num < 0)
        {
            return _outlineMode;
        }

        (PdfOutlineItem Item, int Level) tuple = _outlineRows[num];
        PdfOutlineItem item = tuple.Item;
        int item2 = tuple.Level;
        int num2 = S(10) + item2 * S(12);
        if (item.Children.Count > 0 && (e.X < num2 + S(16) || item.Page < 0 || e.Clicks >= 2))
        {
            if (!_expanded.Remove(item))
            {
                _expanded.Add(item);
            }

            Invalidate();
            if (e.X < num2 + S(16) || item.Page < 0)
            {
                return true;
            }
        }

        GoToTarget(item.Page, item.Top);
        return true;
    }

    private bool SidePaneMouseMove(MouseEventArgs e)
    {
        string text = ((SideHeaderH > 0) ? (from i in Enumerable.Range(0, 2)
                                            where SideTab(i).Contains(e.Location)
                                            select $"side{i}").FirstOrDefault() : null);
        int num = OutlineRowAt(e.Location);
        if (num != _hotOutline || (text != null && _hotButton != text))
        {
            _hotOutline = num;
            if (text != null)
            {
                _hotButton = text;
            }

            Invalidate(new Rectangle(0, ToolbarH, ThumbW, Height));
        }

        if (num >= 0 || text != null)
        {
            Cursor = Cursors.Hand;
            return true;
        }

        return false;
    }

    private bool SidePaneWheel(MouseEventArgs e)
    {
        if (!_outlineMode || ThumbW == 0 || e.X >= ThumbW)
        {
            return false;
        }

        FlattenOutline();
        int max = Math.Max(0, _outlineRows.Count * OutlineRowH + S(8) - (Height - OutlineTop));
        _outlineScroll = Math.Clamp(_outlineScroll - Math.Sign(e.Delta) * OutlineRowH * 3, 0, max);
        Invalidate();
        return true;
    }
}
