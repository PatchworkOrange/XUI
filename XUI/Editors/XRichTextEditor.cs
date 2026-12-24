using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using XUI.Controls;
using XUI.Drawing;

namespace XUI.Editors;

/// <summary>
/// Word-style rich text editor: a formatting toolbar (font, size, bold / italic / underline / strikethrough, text and
/// highlight colors, alignment incl. justify, bullets and numbering, indent, images, clear formatting) over the
/// Windows RichEdit 8 engine, with a status bar (words, characters, zoom). Works with <see cref="XSpellChecker"/>.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(TextChanged)), DefaultProperty(nameof(Rtf))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(ShowToolbar), nameof(ShowStatusBar), nameof(ReadOnly), nameof(WordWrap), nameof(DetectUrls), nameof(PastePlainText), nameof(SpellChecker), nameof(TableBorderColor))]
[Description("Rich text editor with a formatting toolbar, lists, images and status bar.")]
public partial class XRichTextEditor : XControl, ISpellCheckTarget
{
    private readonly EditorBox _box;
    private readonly XToolStrip _toolbar;
    private readonly XStatusStrip _status;
    private readonly ToolStripStatusLabel _counts;
    private readonly ToolStripStatusLabel _zoomLabel;
    private readonly XFontEdit _fontEdit;
    private readonly XToolStripComboBox _size;
    private XSpellChecker? _spell;
    private XSpellChecker? _ownSpell;
    private readonly Dictionary<string, ToolStripItem> _items = [];
    private Color _textColor = Color.FromArgb(0xC0, 0, 0);
    private Color _highlight = Color.Yellow;
    private bool _showToolbar = true;
    private bool _showStatus = true;
    private bool _pastePlain;
    private bool _syncing;
    private int _radius = 4;

    public XRichTextEditor()
    {
        _box = new EditorBox(this)
        {
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            HideSelection = false,
            AcceptsTab = true,
            DetectUrls = true,
            ShortcutsEnabled = true
        };
        _box.SelectionChanged += (_, _) =>
        {
            if (_fixing)
            {
                return;
            }

            SyncToolbar();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        };
        _box.TextChanged += (_, _) =>
        {
            UpdateCounts();
            OnTextChanged(EventArgs.Empty);
        };
        _box.ModifiedChanged += (_, _) => ModifiedChanged?.Invoke(this, EventArgs.Empty);
        _box.LinkClicked += (_, e) => LinkClicked?.Invoke(this, e);
        _box.GotFocus += (_, _) => Invalidate();
        _box.LostFocus += (_, _) => Invalidate();

        _toolbar = new XToolStrip
        {
            Dock = DockStyle.Top,
            ImageScalingSize = new Size(16, 16),
            CanOverflow = true
        };
        _fontEdit = new XFontEdit
        {
            FontName = "Segoe UI",
            Size = new Size(170, 28),
            MaxRecentFonts = 5,
            BorderWidth = 1
        };
        _fontEdit.FontNameChanged += (_, _) =>
        {
            if (!_syncing && _fontEdit.FontName.Length > 0)
            {
                SetFontFace(_fontEdit.FontName);
                _box.Focus();
            }
        };
        // a themed combo box (the size list fits whole, so it never needs a scroll bar)
        _size = new XToolStripComboBox
        {
            Width = 64,
            ToolTipText = "Font size"
        };
        _size.Items.AddRange(["8", "9", "10", "11", "12", "14", "16", "18", "20", "24", "28", "32", "36", "48", "72"]);
        _size.ComboBox.MaxDropDownItems = _size.Items.Count;
        _size.ComboBox.IntegralHeight = true;
        _size.SelectedIndexChanged += (_, _) =>
        {
            if (!_syncing)
            {
                ApplySizeText();
            }
        };
        _box.HandleCreated += (_, _) => ApplyNativeTheme();
        _size.ComboBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                ApplySizeText();
                e.SuppressKeyPress = true;
            }
        };
        _box.ContextMenuStrip = BuildContextMenu();

        BuildToolbar();

        _status = new XStatusStrip { Dock = DockStyle.Bottom };
        _counts = new ToolStripStatusLabel("0 words")
        {
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _zoomLabel = new ToolStripStatusLabel("100%") { ToolTipText = "Ctrl+wheel to zoom; click to reset" };
        _zoomLabel.Click += (_, _) => Zoom = 1f;
        _status.Items.AddRange([_counts, _zoomLabel]);

        Controls.Add(_box);
        XUI.Controls.ThemedScrollBars.Attach(_box);
        Controls.Add(_status);
        Controls.Add(_toolbar);
        Padding = new Padding(1);
        ApplyTheme();
    }

    protected override Size DefaultSize => new(520, 320);

    public event EventHandler? SelectionChanged;
    public event EventHandler? ModifiedChanged;
    public event LinkClickedEventHandler? LinkClicked;

    #region Properties

    /// <summary>
    /// The inner RichTextBox, for anything not surfaced here.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RichTextBox InnerRichTextBox => _box;

    TextBoxBase ISpellCheckTarget.SpellCheckBox => _box;

    [Category("Appearance"), Localizable(true), Description("The document as RTF.")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public string Rtf
    {
        get => _box.Rtf ?? "";
        set
        {
            _box.Rtf = string.IsNullOrEmpty(value) ? "" : value;
            AfterLoad();
        }
    }

    private bool ShouldSerializeRtf() => _box.TextLength > 0;
    private void ResetRtf() => _box.Clear();

    // editable in the Properties window; what gets saved is Rtf (which typing here updates), so the two never fight on load
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden), Category("Appearance"), Description("The plain text (setting it replaces the formatted document). Rtf is what is saved.")]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _box.Text;
        set
        {
            _box.Text = value ?? "";
            AfterLoad();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowToolbar
    {
        get => _showToolbar;
        set
        {
            _showToolbar = value;
            _toolbar.Visible = value;
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowStatusBar
    {
        get => _showStatus;
        set
        {
            _showStatus = value;
            _status.Visible = value;
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    public override int CornerRadius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _box.ReadOnly;
        set
        {
            _box.ReadOnly = value;
            _toolbar.Enabled = !value;
            ApplyTheme();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool WordWrap
    {
        get => _box.WordWrap;
        set => _box.WordWrap = value;
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool DetectUrls
    {
        get => _box.DetectUrls;
        set => _box.DetectUrls = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("Ctrl+V pastes text without formatting (keeps the document's look).")]
    public bool PastePlainText
    {
        get => _pastePlain;
        set => _pastePlain = value;
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AcceptsTab
    {
        get => _box.AcceptsTab;
        set => _box.AcceptsTab = value;
    }

    [Category("Behavior"), DefaultValue(1f), Description("Zoom factor (Ctrl+wheel).")]
    public float Zoom
    {
        get => _box.ZoomFactor;
        set
        {
            _box.ZoomFactor = Math.Clamp(value, 0.25f, 5f);
            UpdateZoom();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Modified
    {
        get => _box.Modified;
        set => _box.Modified = value;
    }

    [Browsable(false)]
    public int WordCount => CountWords(_box.Text);

    #endregion

    #region Formatting API

    public void ToggleBold() => ToggleEffect(CFM_BOLD);

    public void ToggleItalic() => ToggleEffect(CFM_ITALIC);
    public void ToggleUnderline() => ToggleEffect(CFM_UNDERLINE);
    public void ToggleStrikethrough() => ToggleEffect(CFM_STRIKEOUT);
    public void ToggleSubscript() => ToggleEffect(CFM_SUBSCRIPT, CFE_SUBSCRIPT);
    public void ToggleSuperscript() => ToggleEffect(CFM_SUPERSCRIPT, CFE_SUPERSCRIPT);

    /// <summary>
    /// Is the effect on for the whole selection?
    /// </summary>
    public bool IsBold => HasEffect(CFM_BOLD);

    public bool IsItalic => HasEffect(CFM_ITALIC);
    public bool IsUnderline => HasEffect(CFM_UNDERLINE);
    public bool IsStrikethrough => HasEffect(CFM_STRIKEOUT);

    /// <summary>
    /// Font family for the selection (keeps sizes and styles of mixed selections).
    /// </summary>
    public void SetFontFace(string family)
    {
        var cf = NewCharFormat();
        cf.dwMask = CFM_FACE;
        SetFace(ref cf, family);
        SetCharFormat(ref cf);
    }

    /// <summary>
    /// Font size in points for the selection (keeps families and styles).
    /// </summary>
    public void SetFontSize(float points)
    {
        var cf = NewCharFormat();
        cf.dwMask = CFM_SIZE;
        cf.yHeight = (int)Math.Round(Math.Clamp(points, 1, 1638) * 20);
        SetCharFormat(ref cf);
    }

    /// <summary>
    /// Grows (+1) or shrinks (-1) the font one step, keeping relative sizes.
    /// </summary>
    public void StepFontSize(int direction)
    {
        SendMessageW(_box.Handle, EM_SETFONTSIZE, direction, 0);
        SyncToolbar();
    }

    public void SetTextColor(Color color)
    {
        _box.SelectionColor = color.IsEmpty ? (_appliedText.IsEmpty ? Theme.Text : _appliedText) : color;
        if (!color.IsEmpty)
        {
            _textColor = color;
        }

        RefreshColorIcons();
    }

    public void SetHighlight(Color color)
    {
        if (color.IsEmpty)
        {
            var cf = NewCharFormat();
            cf.dwMask = CFM_BACKCOLOR;
            cf.dwEffects = CFE_AUTOBACKCOLOR;
            SetCharFormat(ref cf);
        }
        else
        {
            _box.SelectionBackColor = color;
            _highlight = color;
        }

        RefreshColorIcons();
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RichTextAlignment Alignment
    {
        get
        {
            var pf = GetParaFormat();
            return pf.wAlignment switch
            {
                2 => RichTextAlignment.Right,
                3 => RichTextAlignment.Center,
                4 => RichTextAlignment.Justify,
                _ => RichTextAlignment.Left
            };
        }
        set
        {
            var pf = NewParaFormat();
            pf.dwMask = PFM_ALIGNMENT;
            pf.wAlignment = value switch
            {
                RichTextAlignment.Right => (ushort)2,
                RichTextAlignment.Center => (ushort)3,
                RichTextAlignment.Justify => (ushort)4,
                _ => (ushort)1
            };
            SetParaFormat(ref pf);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RichTextList ListStyle
    {
        get
        {
            var pf = GetParaFormat();
            return pf.wNumbering switch
            {
                1 => RichTextList.Bullets,
                2 => RichTextList.Numbers,
                3 or 4 => RichTextList.Letters,
                5 or 6 => RichTextList.Roman,
                _ => RichTextList.None
            };
        }
        set
        {
            var pf = NewParaFormat();
            pf.dwMask = PFM_NUMBERING | PFM_NUMBERINGSTYLE | PFM_NUMBERINGSTART | PFM_NUMBERINGTAB | PFM_OFFSET | PFM_STARTINDENT;
            pf.wNumbering = value switch
            {
                RichTextList.Bullets => (ushort)1,
                RichTextList.Numbers => (ushort)2,
                RichTextList.Letters => (ushort)3,
                RichTextList.Roman => (ushort)5,
                _ => (ushort)0
            };
            pf.wNumberingStyle = 0x200; // "1."
            pf.wNumberingStart = 1;
            pf.wNumberingTab = value == RichTextList.None ? (ushort)0 : (ushort)360;
            pf.dxOffset = value == RichTextList.None ? 0 : 360;
            pf.dxStartIndent = value == RichTextList.None ? 0 : 360;
            SetParaFormat(ref pf);
        }
    }

    public void Indent(int direction)
    {
        var cur = GetParaFormat();
        var pf = NewParaFormat();
        pf.dwMask = PFM_STARTINDENT;
        pf.dxStartIndent = Math.Max(0, cur.dxStartIndent + direction * 720); // half inch
        SetParaFormat(ref pf);
    }

    /// <summary>
    /// Removes character formatting (font, size, colors, effects) from the selection.
    /// </summary>
    public void ClearFormatting()
    {
        var cf = NewCharFormat();
        cf.dwMask = CFM_BOLD
            | CFM_ITALIC
            | CFM_UNDERLINE
            | CFM_STRIKEOUT
            | CFM_FACE
            | CFM_SIZE
            | CFM_COLOR
            | CFM_BACKCOLOR
            | CFM_SUBSCRIPT
            | CFM_SUPERSCRIPT;
        cf.dwEffects = CFE_AUTOBACKCOLOR;
        cf.crTextColor = ColorRef(_appliedText.IsEmpty ? Theme.Text : _appliedText);
        SetFace(ref cf, Font.FontFamily.Name);
        cf.yHeight = (int)Math.Round(Font.SizeInPoints * 20);
        SetCharFormat(ref cf);
        SyncToolbar();
    }

    /// <summary>
    /// Inserts an image at the caret (embedded as PNG, alpha kept).
    /// </summary>
    public void InsertImage(Image image, Size? displaySize = null)
    {
        using var ms = new MemoryStream();
        image.Save(ms, ImageFormat.Png);
        var size = displaySize ?? image.Size;
        float dpiX = image.HorizontalResolution > 0 ? image.HorizontalResolution : 96;
        float dpiY = image.VerticalResolution > 0 ? image.VerticalResolution : 96;
        var sb = new StringBuilder(@"{\rtf1{\pict\pngblip");
        sb.Append(@"\picw").Append((int)(image.Width * 2540 / dpiX)).Append(@"\pich").Append((int)(image.Height * 2540 / dpiY));
        sb.Append(@"\picwgoal").Append(size.Width * 15).Append(@"\pichgoal").Append(size.Height * 15).Append(' ');
        foreach (var b in ms.ToArray())
        {
            sb.Append(b.ToString("x2"));
        }

        sb.Append("}}");
        _box.SelectedRtf = sb.ToString();
    }

    /// <summary>
    /// Prompts for an image file and inserts it.
    /// </summary>
    public void InsertImageFromFile()
    {
        using var d = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.ico;*.webp|All files|*.*" };
        if (d.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var file = Imaging.XImageLoader.Load(d.FileName);
            var img = file.Frames[0];
            int maxW = Math.Max(64, _box.ClientSize.Width - 40);
            var size = img.Width > maxW ? new Size(maxW, img.Height * maxW / img.Width) : img.Size;
            InsertImage(img, size);
            (file as IDisposable)?.Dispose();
        }
        catch (Exception ex) when (ex is IOException
            or ArgumentException
            or NotSupportedException
            or UnauthorizedAccessException
            or ExternalException)
        {
            Forms.XMessageBox.Show(FindForm(), ex.Message, "Insert Image", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public void LoadFile(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".rtf")
        {
            _box.LoadFile(path, RichTextBoxStreamType.RichText);
        }
        else
        {
            _box.Text = File.ReadAllText(path);
        }

        AfterLoad();
        _box.Modified = false;
    }

    public void SaveFile(string path)
    {
        if (Path.GetExtension(path).Equals(".rtf", StringComparison.OrdinalIgnoreCase))
        {
            _box.SaveFile(path, RichTextBoxStreamType.RichText);
        }
        else
        {
            File.WriteAllText(path, _box.Text);
        }

        _box.Modified = false;
    }

    public void Clear() => _box.Clear();
    public void Undo() => _box.Undo();
    public void Redo() => _box.Redo();

    #endregion

    #region Toolbar

    private void BuildToolbar()
    {
        ToolStripButton Btn(string key, string tip, Action click, bool check = false)
        {
            var b = new ToolStripButton
            {
                ToolTipText = tip,
                DisplayStyle = ToolStripItemDisplayStyle.Image,
                CheckOnClick = false,
                Tag = key
            };
            b.Click += (_, _) =>
            {
                if (!_box.ReadOnly)
                {
                    click();
                    _box.Focus();
                    SyncToolbar();
                }
            };
            _items[key] = b;
            return b;
        }

        ToolStripSplitButton ColorBtn(string key, string tip, Action apply, bool allowEmpty, Func<Color> current, Action<Color> pick)
        {
            var b = new ToolStripSplitButton
            {
                ToolTipText = tip,
                DisplayStyle = ToolStripItemDisplayStyle.Image,
                Tag = key
            };
            b.ButtonClick += (_, _) =>
            {
                apply();
                _box.Focus();
            };
            b.DropDown = new ToolStripDropDown(); // replaced with a fresh color panel each time it opens
            b.DropDownOpening += (_, _) =>
            {
                var old = b.DropDown;
                var panel = new ColorPickerPanel(current(), false, allowEmpty);
                var host = new XEditBase.PopupHost(panel);
                panel.Picked += (_, pe) =>
                {
                    pick(pe.Color);
                    if (pe.Close)
                    {
                        host.Close();
                    }
                };
                host.Closed += (_, _) => _box.Focus();
                b.DropDown = host;
                BeginInvoke(() => old?.Dispose());
            };
            _items[key] = b;
            return b;
        }

        _toolbar.Items.AddRange(
        [
            Btn("undo", "Undo (Ctrl+Z)", Undo),
            Btn("redo", "Redo (Ctrl+Y)", Redo),
            new ToolStripSeparator(),
            new ToolStripControlHost(_fontEdit) { AutoSize = false,
Size = new Size(170, 28),
Margin = new Padding(2, 1, 2, 1),
ToolTipText = "Font" },
            _size,
            Btn("grow", "Grow font (Ctrl+])", () => StepFontSize(1)),
            Btn("shrink", "Shrink font (Ctrl+[)", () => StepFontSize(-1)),
            new ToolStripSeparator(),
            Btn("bold", "Bold (Ctrl+B)", ToggleBold),
            Btn("italic", "Italic (Ctrl+I)", ToggleItalic),
            Btn("underline", "Underline (Ctrl+U)", ToggleUnderline),
            Btn("strike", "Strikethrough", ToggleStrikethrough),
            ColorBtn("color", "Text color", () => SetTextColor(_textColor), true, () => _textColor, c => SetTextColor(c)),
            ColorBtn("highlight", "Highlight", () => SetHighlight(_highlight), true, () => _highlight, c => SetHighlight(c)),
            new ToolStripSeparator(),
            Btn("left", "Align left (Ctrl+L)", () => Alignment = RichTextAlignment.Left),
            Btn("center", "Center (Ctrl+E)", () => Alignment = RichTextAlignment.Center),
            Btn("right", "Align right (Ctrl+R)", () => Alignment = RichTextAlignment.Right),
            Btn("justify", "Justify (Ctrl+J)", () => Alignment = RichTextAlignment.Justify),
            new ToolStripSeparator(),
            Btn(
                "bullets",
                "Bullets (Ctrl+Shift+L)",
                () => ListStyle = ListStyle == RichTextList.Bullets ? RichTextList.None : RichTextList.Bullets),
            Btn("numbers", "Numbering", () => ListStyle = ListStyle == RichTextList.Numbers ? RichTextList.None : RichTextList.Numbers),
            Btn("outdent", "Decrease indent", () => Indent(-1)),
            Btn("indent", "Increase indent", () => Indent(1)),
            new ToolStripSeparator(),
            Btn("image", "Insert image", InsertImageFromFile),
            TableButton(),
            Btn("clear", "Clear formatting (Ctrl+Space)", ClearFormatting),
            new ToolStripSeparator(),
            Btn("find", "Find and replace (Ctrl+F, Ctrl+H)", () => ShowFind(false)),
            Btn("spelling", "Spelling (F7)", () => CheckSpelling()),
        ]);
    }

    private ToolStripDropDownButton TableButton()
    {
        var b = new ToolStripDropDownButton
        {
            ToolTipText = "Table",
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            Tag = "table",
            ShowDropDownArrow = true
        };
        b.DropDown = new ToolStripDropDown();
        b.DropDownOpening += (_, _) =>
        {
            var old = b.DropDown;
            b.DropDown = BuildTableMenu(b);
            b.DropDown.Closed += (_, _) => _box.Focus();
            BeginInvoke(() => old?.Dispose());
        };
        _items["table"] = b;
        return b;
    }

    /// <summary>
    /// The editor's right-click menu: clipboard, find, spelling and the table commands.
    /// </summary>
    private Controls.XContextMenuStrip BuildContextMenu()
    {
        var menu = new Controls.XContextMenuStrip();
        menu.Opening += (_, _) =>
        {
            foreach (ToolStripItem i in menu.Items.Cast<ToolStripItem>().ToList())
            {
                menu.Items.Remove(i);
                i.Dispose();
            }

            bool sel = _box.SelectionLength > 0;
            bool ro = _box.ReadOnly;
            menu.Items.Add(new ToolStripMenuItem("Cut", null, (_, _) => _box.Cut())
            {
                Enabled = sel && !ro,
                ShortcutKeyDisplayString = "Ctrl+X"
            });
            menu.Items.Add(new ToolStripMenuItem("Copy", null, (_, _) => _box.Copy())
            {
                Enabled = sel,
                ShortcutKeyDisplayString = "Ctrl+C"
            });
            menu.Items.Add(new ToolStripMenuItem("Paste", null, (_, _) =>
            {
                int from = _box.SelectionStart;
                _box.Paste();
                FixColors(from, _box.SelectionStart, null);
            })
            {
                Enabled = !ro && Clipboard.ContainsData(DataFormats.Rtf) | Clipboard.ContainsText() | Clipboard.ContainsImage(),
                ShortcutKeyDisplayString = "Ctrl+V"
            });
            menu.Items.Add(new ToolStripMenuItem("Select All", null, (_, _) => _box.SelectAll()) { ShortcutKeyDisplayString = "Ctrl+A" });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Find…", null, (_, _) => ShowFind(false)) { ShortcutKeyDisplayString = "Ctrl+F" });
            menu.Items.Add(new ToolStripMenuItem("Replace…", null, (_, _) => ShowFind(true))
            {
                Enabled = !ro,
                ShortcutKeyDisplayString = "Ctrl+H"
            });
            menu.Items.Add(new ToolStripMenuItem("Spelling…", null, (_, _) => CheckSpelling())
            {
                Enabled = !ro,
                ShortcutKeyDisplayString = "F7"
            });
            var table = new ToolStripMenuItem("Table") { Enabled = !ro };
            table.DropDownItems.Add(new ToolStripMenuItem("Insert table (3 × 3)", null, (_, _) => InsertTable(3, 3)));
            table.DropDownItems.Add(new ToolStripSeparator());
            AddTableCommands(table.DropDownItems);
            menu.Items.Add(table);
        };
        return menu;
    }

    /// <summary>
    /// Opens the themed Find (or Find and Replace) window for this editor.
    /// </summary>
    public XFindReplaceDialog? ShowFind(bool replace) => XFindReplaceDialog.ShowFor(this, replace && !_box.ReadOnly);

    /// <summary>
    /// Repeats the last search (F3, or Shift+F3 upward); returns false when nothing was found.
    /// </summary>
    public bool FindNext(bool up = false)
    {
        var o = TextSearch.Last.Clone();
        if (o.Find.Length == 0)
        {
            ShowFind(false);
            return false;
        }

        o.SearchUp = up;
        bool ok = TextSearch.FindNext(TextSearch.For(this)!, o);
        if (!ok)
        {
            System.Media.SystemSounds.Beep.Play();
        }

        return ok;
    }

    /// <summary>
    /// The spell checker whose engine, language and rules the spelling dialog (F7) uses; it can also underline as you
    /// type when its SpellCheck is set for this editor. Empty = a built-in Windows spell checker.
    /// </summary>
    [Category("Behavior"), DefaultValue(null), Description("Spell checker for the spelling dialog (F7). Empty = the Windows spell checker in the current language.")]
    public XSpellChecker? SpellChecker
    {
        get => _spell;
        set => _spell = value;
    }

    /// <summary>
    /// Runs the spelling dialog from the caret (F7); returns the number of changes, or -1 when it couldn't run.
    /// </summary>
    public int CheckSpelling()
    {
        if (_box.ReadOnly)
        {
            return -1;
        }

        var checker = _spell ?? (_ownSpell ??= new XSpellChecker());
        return XSpellingDialog.Check(checker, this);
    }

    private void RefreshIcons()
    {
        var t = Theme;
        int px = (int)Math.Round(16 * DeviceDpi / 96f);
        _toolbar.ImageScalingSize = new Size(px, px);
        foreach (var (key, item) in _items)
        {
            var old = item.Image;
            item.Image = RichIcons.Draw(key, px, t.Text, key == "color" ? _textColor : key == "highlight" ? _highlight : t.Accent);
            old?.Dispose();
        }
    }

    private void RefreshColorIcons()
    {
        int px = _toolbar.ImageScalingSize.Width;
        foreach (var key in new[] { "color", "highlight" })
        {
            var item = _items[key];
            var old = item.Image;
            item.Image = RichIcons.Draw(key, px, Theme.Text, key == "color" ? _textColor : _highlight);
            old?.Dispose();
        }
    }

    private void SyncToolbar()
    {
        if (!_box.IsHandleCreated)
        {
            return;
        }

        _syncing = true;
        try
        {
            var cf = GetCharFormat();
            bool Has(uint m) => (cf.dwMask & m) != 0 && (cf.dwEffects & m) != 0;
            Check("bold", Has(CFM_BOLD));
            Check("italic", Has(CFM_ITALIC));
            Check("underline", Has(CFM_UNDERLINE));
            Check("strike", Has(CFM_STRIKEOUT));
            var face = (cf.dwMask & CFM_FACE) != 0 ? GetFace(ref cf) : "";
            if (face.Length > 0 && _fontEdit.FontName != face)
            {
                _fontEdit.FontName = face;
            }

            _size.Text = (cf.dwMask & CFM_SIZE) != 0 ? (cf.yHeight / 20f).ToString("0.#") : "";
            var align = Alignment;
            Check("left", align == RichTextAlignment.Left);
            Check("center", align == RichTextAlignment.Center);
            Check("right", align == RichTextAlignment.Right);
            Check("justify", align == RichTextAlignment.Justify);
            var list = ListStyle;
            Check("bullets", list == RichTextList.Bullets);
            Check("numbers", list == RichTextList.Numbers);
            if (_items["undo"] is ToolStripButton u)
            {
                u.Enabled = _box.CanUndo;
            }

            if (_items["redo"] is ToolStripButton r)
            {
                r.Enabled = _box.CanRedo;
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private void Check(string key, bool on)
    {
        if (_items[key] is ToolStripButton b && b.Checked != on)
        {
            b.Checked = on;
        }
    }

    private void ApplySizeText()
    {
        if (float.TryParse(_size.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out var pt)
            && pt >= 1)
        {
            SetFontSize(pt);
            _box.Focus();
        }
    }

    private void UpdateCounts()
    {
        if (!_showStatus)
        {
            return;
        }

        var text = _box.Text;
        int words = CountWords(text);
        _counts.Text = $"{words:N0} word{(words == 1 ? "" : "s")} · {text.Length:N0} characters";
    }

    private void UpdateZoom() => _zoomLabel.Text = $"{Math.Round(_box.ZoomFactor * 100)}%";

    /// <summary>
    /// Counts words the way the status bar does.
    /// </summary>
    public static int CountWords(string text)
    {
        int count = 0;
        bool inWord = false;
        foreach (var ch in text)
        {
            bool w = char.IsLetterOrDigit(ch) || ch is '\'' or '’' or '-' && inWord;
            if (w && !inWord)
            {
                count++;
            }

            inWord = w;
        }

        return count;
    }

    #endregion

    #region Theme, layout, paint

    private void ApplyTheme()
    {
        var t = Theme;
        _box.BackColor = t.InputBack;
        var text = Enabled ? t.Text : t.TextDisabled;
        if (_box.TextLength == 0 || !_box.IsHandleCreated)
        {
            _box.ForeColor = text;
            _appliedText = text;
        }
        else if (text != _appliedText)
        {
            var old = _appliedText;
            _appliedText = text;
            FixColors(0, _box.TextLength, old);
            _box.ClearUndo();
        }

        ApplyNativeTheme();
        RefreshIcons();
        Invalidate();
    }

    private void ApplyNativeTheme()
    {
        // dark scroll bars on the RichEdit and a dark size combo
        if (_box.IsHandleCreated)
        {
            Native.NativeMethods.SetWindowTheme(_box.Handle, Theme.IsDark ? "DarkMode_Explorer" : "Explorer", null);
        }
    }

    protected override void OnThemeChanged()
    {
        ApplyTheme();
        base.OnThemeChanged();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        ApplyTheme();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        RefreshIcons();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SendMessageW(_box.Handle, EM_SETTYPOGRAPHYOPTIONS, TO_ADVANCEDTYPOGRAPHY, TO_ADVANCEDTYPOGRAPHY); // needed for justify
        if (_appliedText.IsEmpty || _box.TextLength > 0)
        {
            AfterLoad();
        }

        ApplyNativeTheme();
        RefreshIcons();
        SyncToolbar();
        UpdateCounts();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        _box.Font = Font;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var r = new RectangleF(0, 0, Width, Height);
        using (var b = new SolidBrush(Parent?.BackColor ?? t.Window))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        Painter.FillShape(g, t.InputBack, r, S((float)_radius), CornerShape);
        Painter.DrawShape(g, _box.Focused ? t.BorderFocused : t.InputBorder, S(1f), r, S((float)_radius), CornerShape);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_box.Focused)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.F:
                    ShowFind(false);
                    return true;
                case Keys.Control | Keys.H:
                    ShowFind(true);
                    return true;
                case Keys.F3:
                    FindNext();
                    return true;
                case Keys.Shift | Keys.F3:
                    FindNext(up: true);
                    return true;
                case Keys.F7:
                    CheckSpelling();
                    return true;
            }
        }

        if (_box.Focused && !_box.ReadOnly)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.B:
                    ToggleBold();
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.I:
                    ToggleItalic();
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.U:
                    ToggleUnderline();
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.L:
                    Alignment = RichTextAlignment.Left;
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.E:
                    Alignment = RichTextAlignment.Center;
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.R:
                    Alignment = RichTextAlignment.Right;
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.J:
                    Alignment = RichTextAlignment.Justify;
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.Shift | Keys.L:
                    ListStyle = ListStyle == RichTextList.Bullets ? RichTextList.None : RichTextList.Bullets;
                    SyncToolbar();
                    return true;
                case Keys.Control | Keys.OemCloseBrackets:
                    StepFontSize(1);
                    return true;
                case Keys.Control | Keys.OemOpenBrackets:
                    StepFontSize(-1);
                    return true;
                case Keys.Control | Keys.Space:
                    ClearFormatting();
                    return true;
                case Keys.Control | Keys.Y:
                    Redo();
                    return true;
                case Keys.Control | Keys.V or Keys.Shift | Keys.Insert when _pastePlain:
                    if (Clipboard.ContainsText())
                    {
                        _box.SelectedText = Clipboard.GetText();
                    }

                    return true;
                case Keys.Control | Keys.V or Keys.Shift | Keys.Insert:
                    int from = _box.SelectionStart;
                    _box.Paste();
                    FixColors(from, _box.SelectionStart, null); // pasted "automatic" text would be black on dark themes
                    return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    #endregion

    #region Automatic text color

    private Color _appliedText = Color.Empty;

    private bool _fixing;

    /// <summary>
    /// After new content arrives: "automatic" colored text gets the theme's text color, undo starts fresh.
    /// </summary>
    private void AfterLoad()
    {
        if (_appliedText.IsEmpty)
        {
            _appliedText = Enabled ? Theme.Text : Theme.TextDisabled;
        }

        FixColors(0, _box.TextLength, null);
        _box.ClearUndo();
        UpdateCounts();
        SyncToolbar();
    }

    private static int ColorRef(Color c) => c.R | c.G << 8 | c.B << 16;

    private unsafe CHARFORMAT2 FormatOf(int a, int b)
    {
        _box.Select(a, b - a);
        return GetCharFormat();
    }

    /// <summary>
    /// RichEdit draws "automatic" color with the system window-text color (black), which vanishes on dark themes.
    /// Walks the color runs in [start, end) and gives automatic runs (and runs in <paramref name="from"/>) the theme text color.
    /// </summary>
    private void FixColors(int start, int end, Color? from)
    {
        if (!_box.IsHandleCreated || end <= start || _appliedText.IsEmpty)
        {
            return;
        }

        int to = ColorRef(_appliedText);
        int fromRef = from is { IsEmpty: false } f ? ColorRef(f) : -1;
        int selStart = _box.SelectionStart;
        int selLen = _box.SelectionLength;
        bool modified = _box.Modified;
        _fixing = true;
        SendMessageW(_box.Handle, EM_HIDESELECTION, 1, 0);
        try
        {
            bool Uniform(int a, int b) => (FormatOf(a, b).dwMask & CFM_COLOR) != 0;
            int pos = start;
            while (pos < end)
            {
                int good = pos + 1;
                int step = 1;
                while (good < end)
                {
                    int probe = Math.Min(end, good + step);
                    if (!Uniform(pos, probe))
                    {
                        int lo = good;
                        int hi = probe; // lo uniform, hi not
                        while (hi - lo > 1)
                        {
                            int mid = (lo + hi) / 2;
                            if (Uniform(pos, mid))
                            {
                                lo = mid;
                            }
                            else
                            {
                                hi = mid;
                            }
                        }

                        good = lo;
                        break;
                    }

                    good = probe;
                    step *= 2;
                }

                var cf = FormatOf(pos, good);
                bool auto = (cf.dwEffects & CFE_AUTOCOLOR) != 0;
                if (auto || (cf.crTextColor & 0xFFFFFF) == fromRef)
                {
                    var set = NewCharFormat();
                    set.dwMask = CFM_COLOR;
                    set.crTextColor = to;
                    SetCharFormat(ref set);
                }

                pos = good;
            }
        }
        finally
        {
            _box.Select(selStart, selLen);
            SendMessageW(_box.Handle, EM_HIDESELECTION, 0, 0);
            _fixing = false;
            _box.Modified = modified;
        }
    }

    #endregion

    #region RichEdit interop

    private const int WM_USER = 0x400;

    private const int EM_GETCHARFORMAT = WM_USER + 58;
    private const int EM_SETCHARFORMAT = WM_USER + 68;
    private const int EM_GETPARAFORMAT = WM_USER + 61;
    private const int EM_SETPARAFORMAT = WM_USER + 71;
    private const int EM_HIDESELECTION = WM_USER + 63;
    private const int EM_SETFONTSIZE = WM_USER + 223;
    private const int EM_SETTYPOGRAPHYOPTIONS = WM_USER + 202;
    private const int TO_ADVANCEDTYPOGRAPHY = 1;
    private const int SCF_SELECTION = 1;
    private const uint CFM_BOLD = 1;
    private const uint CFM_ITALIC = 2;
    private const uint CFM_UNDERLINE = 4;
    private const uint CFM_STRIKEOUT = 8;
    private const uint CFM_COLOR = 0x40000000;
    private const uint CFM_FACE = 0x20000000;
    private const uint CFM_SIZE = 0x80000000;
    private const uint CFM_BACKCOLOR = 0x04000000;
    private const uint CFM_SUBSCRIPT = 0x00030000;
    private const uint CFM_SUPERSCRIPT = 0x00030000;
    private const uint CFE_SUBSCRIPT = 0x00010000;
    private const uint CFE_SUPERSCRIPT = 0x00020000;
    private const uint CFE_AUTOCOLOR = 0x40000000;
    private const uint CFE_AUTOBACKCOLOR = 0x04000000;
    private const uint PFM_STARTINDENT = 1;
    private const uint PFM_OFFSET = 4;
    private const uint PFM_ALIGNMENT = 8;
    private const uint PFM_NUMBERING = 0x20;
    private const uint PFM_NUMBERINGSTYLE = 0x2000;
    private const uint PFM_NUMBERINGTAB = 0x4000;
    private const uint PFM_NUMBERINGSTART = 0x8000;

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessageW(nint hWnd, int msg, nint wParam, nint lParam);

    private static unsafe CHARFORMAT2 NewCharFormat() => new() { cbSize = sizeof(CHARFORMAT2) };
    private static unsafe PARAFORMAT2 NewParaFormat() => new() { cbSize = sizeof(PARAFORMAT2) };

    private unsafe CHARFORMAT2 GetCharFormat()
    {
        var cf = NewCharFormat();
        SendMessageW(_box.Handle, EM_GETCHARFORMAT, SCF_SELECTION, (nint)(&cf));
        return cf;
    }

    private unsafe void SetCharFormat(ref CHARFORMAT2 cf)
    {
        fixed (CHARFORMAT2* p = &cf)
        {
            SendMessageW(_box.Handle, EM_SETCHARFORMAT, SCF_SELECTION, (nint)p);
        }
    }

    private unsafe PARAFORMAT2 GetParaFormat()
    {
        var pf = NewParaFormat();
        if (_box.IsHandleCreated)
        {
            SendMessageW(_box.Handle, EM_GETPARAFORMAT, 0, (nint)(&pf));
        }

        return pf;
    }

    private unsafe void SetParaFormat(ref PARAFORMAT2 pf)
    {
        fixed (PARAFORMAT2* p = &pf)
        {
            SendMessageW(_box.Handle, EM_SETPARAFORMAT, 0, (nint)p);
        }
    }

    private static unsafe void SetFace(ref CHARFORMAT2 cf, string face)
    {
        fixed (char* d = cf.szFaceName)
        {
            int n = Math.Min(face.Length, 31);
            for (int i = 0; i < n; i++)
            {
                d[i] = face[i];
            }

            d[n] = '\0';
        }
    }

    private static unsafe string GetFace(ref CHARFORMAT2 cf)
    {
        fixed (char* d = cf.szFaceName)
        {
            return new string(d);
        }
    }

    private bool HasEffect(uint mask)
    {
        var cf = GetCharFormat();
        return (cf.dwMask & mask) != 0 && (cf.dwEffects & mask) != 0;
    }

    private void ToggleEffect(uint mask, uint effect = 0)
    {
        if (effect == 0)
        {
            effect = mask;
        }

        var cur = GetCharFormat();
        bool on = (cur.dwMask & mask) == mask && (cur.dwEffects & effect) == effect;
        var cf = NewCharFormat();
        cf.dwMask = mask;
        cf.dwEffects = on ? 0 : effect;
        SetCharFormat(ref cf);
    }

    #endregion
}
