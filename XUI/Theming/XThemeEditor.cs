using System.ComponentModel;
using XUI.Controls;
using XUI.Editors;
using XUI.Forms;

namespace XUI.Theming;

/// <summary>
/// Theme editor: every theme color in a grouped list with live contrast badges, a color picker for the selected
/// color with its contrast pairs, a clickable live preview, a WCAG audit with one-click auto-fix, "new from colors"
/// (a whole theme from a background and an accent), undo / redo, JSON open / save, C# export, "try in app" and
/// register. Host it in your own settings page, or use <see cref="XThemeEditorForm"/>.
/// </summary>
[ToolboxItem(true)]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(ShowToolbar), nameof(AllowTryInApp))]
[Description("Edit, generate, contrast-check, preview and save XUI themes.")]
public class XThemeEditor : XControl
{
    private XTheme _theme = ThemeSlots.DeepClone(XThemes.VisualStudio2026Dark, "My Theme");
    private XTheme _base = XThemes.VisualStudio2026Dark;
    private readonly List<string> _undo = [];
    private readonly List<string> _redo = [];
    private bool _showToolbar = true;
    private bool _allowTry = true;
    private bool _trying;
    private bool _loading;
    private XTheme? _themeBeforeTry;

    private readonly FlowLayoutPanel _toolbar = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        WrapContents = true,
        BackColor = Color.Transparent,
        Padding = new Padding(4, 4, 4, 2)
    };

    private readonly XComboBox _baseCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly XTextBox _name = new() { PlaceholderText = "Theme name" };

    private readonly XCheckBox _dark = new()
    {
        Text = "Dark",
        AutoSize = true
    };

    private readonly XButton _tryBtn = new()
    {
        Text = "Try in app",
        Style = ButtonStyle.Subtle
    };

    private readonly XButton _undoBtn = new()
    {
        Text = "Undo",
        Style = ButtonStyle.Subtle
    };

    private readonly XButton _redoBtn = new()
    {
        Text = "Redo",
        Style = ButtonStyle.Subtle
    };

    private readonly Panel _left = new()
    {
        Dock = DockStyle.Left,
        BackColor = Color.Transparent,
        Padding = new Padding(8, 4, 8, 8)
    };

    private readonly XTextBox _search = new()
    {
        PlaceholderText = "Find a color…",
        ShowClearButton = true,
        Dock = DockStyle.Top
    };

    private readonly ThemeSlotList _list = new() { Dock = DockStyle.Fill };

    private readonly Panel _details = new()
    {
        Dock = DockStyle.Bottom,
        BackColor = Color.Transparent
    };

    private readonly XLabel _slotTitle = new() { AutoSize = false };

    private readonly XLabel _slotDesc = new()
    {
        AutoSize = false,
        Style = LabelStyle.Muted,
        AutoEllipsis = true
    };

    private readonly XColorPicker _picker = new() { AllowAlpha = false };

    private readonly XButton _lighter = new()
    {
        Text = "Lighter",
        Style = ButtonStyle.Subtle
    };

    private readonly XButton _darker = new()
    {
        Text = "Darker",
        Style = ButtonStyle.Subtle
    };

    private readonly XButton _reset = new()
    {
        Text = "Reset",
        Style = ButtonStyle.Subtle
    };

    private readonly XLabel _pairs = new() { AutoSize = false };

    private readonly XButton _fixSlot = new()
    {
        Text = "Fix this color",
        Style = ButtonStyle.Outline
    };

    private readonly Panel _right = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Color.Transparent,
        Padding = new Padding(4, 4, 8, 8)
    };

    private readonly XThemePreview _preview = new() { Dock = DockStyle.Fill };

    private readonly Panel _auditBar = new()
    {
        Dock = DockStyle.Bottom,
        BackColor = Color.Transparent
    };

    private readonly XLabel _auditText = new() { AutoSize = false };

    private readonly XButton _fixAll = new()
    {
        Text = "Auto-fix contrast",
        Style = ButtonStyle.Primary
    };

    public XThemeEditor()
    {
        AnimationDuration = 0;
        BuildToolbar();
        _left.Controls.Add(_list);
        _left.Controls.Add(new Panel
        {
            Dock = DockStyle.Top,
            Height = 6,
            BackColor = Color.Transparent
        });
        _left.Controls.Add(_search);
        _details.Controls.AddRange([_slotTitle, _slotDesc, _picker, _lighter, _darker, _reset, _pairs, _fixSlot]);
        _right.Controls.Add(_preview);
        _right.Controls.Add(_details);
        _right.Controls.Add(_auditBar);
        _auditBar.Controls.AddRange([_auditText, _fixAll]);
        Controls.Add(_right);
        Controls.Add(_left);
        Controls.Add(_toolbar);

        _search.TextChanged += (_, _) => _list.Filter = _search.Text;
        _list.SelectedChanged += (_, _) => ShowSlot();
        _list.SlotActivated += (_, _) => _picker.ShowDropDown();
        _preview.SlotClicked += (_, key) => _list.Select(key);
        _picker.ColorChanged += (_, _) =>
        {
            if (!_loading && _list.Selected is { } s && s.Get(_theme).ToArgb() != _picker.Color.ToArgb())
            {
                Edit(t => s.Set(t, _picker.Color));
            }
        };
        _lighter.Click += (_, _) => Nudge(+1);
        _darker.Click += (_, _) => Nudge(-1);
        _reset.Click += (_, _) =>
        {
            if (_list.Selected is { } s)
            {
                Edit(t => s.Set(t, s.Get(_base)));
            }
        };
        _fixSlot.Click += (_, _) => FixSelected();
        _fixAll.Click += (_, _) => AutoFix();
        _details.Resize += (_, _) => LayoutDetails();
        _auditBar.Resize += (_, _) => LayoutAudit();
        Load(_theme, _base, record: false);
        _list.Select("Accent");
    }

    protected override Size DefaultSize => new(980, 640);

    /// <summary>
    /// Raised after every edit (and after loading a theme).
    /// </summary>
    public event EventHandler? ThemeEdited;

    [Category("Appearance"), DefaultValue(true), Description("Show the toolbar (start from, name, open / save, undo, try in app).")]
    public bool ShowToolbar
    {
        get => _showToolbar;
        set
        {
            _showToolbar = value;
            _toolbar.Visible = value;
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Offer \"Try in app\", which applies the edited theme to the whole application while it is on.")]
    public bool AllowTryInApp
    {
        get => _allowTry;
        set
        {
            _allowTry = value;
            _tryBtn.Visible = value;
            if (!value)
            {
                StopTrying();
            }
        }
    }

    /// <summary>
    /// The theme being edited (a private copy; changes show up here live).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XTheme EditedTheme => _theme;

    /// <summary>
    /// The slot selected in the list ("Accent", "Syntax.Keyword"…).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedSlot
    {
        get => _list.Selected?.Key;
        set
        {
            if (value != null)
            {
                _list.Select(value);
            }
        }
    }

    /// <summary>
    /// Starts editing a copy of <paramref name="theme"/> (Reset goes back to its colors).
    /// </summary>
    public void LoadTheme(XTheme theme, string? newName = null) => Load(
        ThemeSlots.DeepClone(theme, newName ?? theme.Name),
        theme,
        record: true);

    /// <summary>
    /// A finished copy of the edited theme, independent of the editor.
    /// </summary>
    public XTheme GetTheme() => ThemeSlots.DeepClone(_theme);

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Undo()
    {
        if (_undo.Count == 0)
        {
            return;
        }

        _redo.Add(XThemeJson.ToJson(_theme));
        var json = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        Restore(json);
    }

    public void Redo()
    {
        if (_redo.Count == 0)
        {
            return;
        }

        _undo.Add(XThemeJson.ToJson(_theme));
        var json = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        Restore(json);
    }

    /// <summary>
    /// Applies an edit with undo support.
    /// </summary>
    public void Edit(Action<XTheme> change)
    {
        _undo.Add(XThemeJson.ToJson(_theme));
        if (_undo.Count > 200)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        change(_theme);
        Changed();
    }

    /// <summary>
    /// Repairs every failing contrast check; returns the slots that changed.
    /// </summary>
    public IReadOnlyList<string> AutoFix()
    {
        List<string> keys = [];
        Edit(t => keys = ThemeContrast.AutoFix(t));
        if (keys.Count == 0 && _undo.Count > 0)
        {
            _undo.RemoveAt(_undo.Count - 1);
        }

        return keys;
    }

    /// <summary>
    /// Replaces the edited theme with one generated from a few colors (see <see cref="ThemeGenerator"/>).
    /// </summary>
    public void Generate(
        string name,
        Color background,
        Color accent,
        Color? text = null,
        Color? accentEnd = null,
        bool accentTitleBar = false)
    {
        var g = ThemeGenerator.Generate(name, background, accent, text, accentEnd, accentTitleBar);
        Load(g, g, record: true);
    }

    public string ExportJson() => XThemeJson.ToJson(_theme);
    public string ExportCSharp() => ThemeCodeExport.ToCSharp(_theme);

    /// <summary>
    /// Loads a theme from JSON text (throws FormatException on bad input).
    /// </summary>
    public void ImportJson(string json)
    {
        var t = XThemeJson.FromJson(json);
        Load(t, ThemeSlots.DeepClone(t), record: true);
    }

    /// <summary>
    /// Adds (or replaces, by name) a copy of the edited theme in <see cref="ThemeManager.Themes"/>.
    /// </summary>
    public XTheme RegisterTheme()
    {
        var copy = GetTheme();
        ThemeManager.Register(copy);
        RefreshBaseCombo();
        return copy;
    }

    #region Internals

    private void Load(XTheme theme, XTheme baseTheme, bool record)
    {
        if (record)
        {
            _undo.Add(XThemeJson.ToJson(_theme));
            _redo.Clear();
        }

        _theme = theme;
        _base = baseTheme;
        Changed();
    }

    private void Restore(string json)
    {
        var t = XThemeJson.FromJson(json);
        _theme = t;
        Changed();
    }

    private void Changed()
    {
        _loading = true;
        try
        {
            _name.Text = _theme.Name;
            _dark.Checked = _theme.IsDark;
            _list.EditedTheme = _theme;
            _preview.PreviewTheme = _theme;
            _preview.Invalidate();
            ShowSlot();
            UpdateAudit();
            _undoBtn.Enabled = CanUndo;
            _redoBtn.Enabled = CanRedo;
        }
        finally
        {
            _loading = false;
        }

        if (_trying)
        {
            ThemeManager.Current = ThemeSlots.DeepClone(_theme);
        }

        ThemeEdited?.Invoke(this, EventArgs.Empty);
    }

    private void ShowSlot()
    {
        var s = _list.Selected;
        _preview.HighlightKey = s?.Key;
        bool had = _loading;
        _loading = true;
        try
        {
            if (s == null)
            {
                _slotTitle.Text = "";
                _slotDesc.Text = "";
                _pairs.Text = "";
                return;
            }

            _slotTitle.Text = s.Display;
            _slotDesc.Text = s.Description;
            _picker.AllowAlpha = s.AllowsAlpha;
            _picker.AllowEmpty = s.Optional;
            var c = s.Get(_theme);
            _picker.Color = c;
            var checks = ThemeContrast.AuditSlot(_theme, s.Key);
            // failing pairs first; three lines fit beside the picker
            var shown = checks.OrderBy(x => x.Passes).ThenBy(x => x.Ratio / x.Required).ToList();
            _pairs.Text = checks.Count == 0
                ? "No contrast requirements."
                : string.Join(
                    "\n",
                    shown
                        .Take(3)
                        .Select(x => $"{(x.Passes ? "✓" : "✗")}  {x.Description}: {x.Ratio:F1}:1 (needs {x.Required}:1)")) + (checks.Count > 3
                            ? $"\n…{checks.Count - 3} more ({checks.Count(x => !x.Passes)} failing in all)"
                            : "");
            _fixSlot.Enabled = checks.Any(x => !x.Passes);
            _lighter.Enabled = _darker.Enabled = !c.IsEmpty;
        }
        finally
        {
            _loading = had;
        }

        LayoutDetails();
    }

    private void UpdateAudit()
    {
        var all = ThemeContrast.Audit(_theme);
        int fail = all.Count(c => !c.Passes);
        _auditText.Text = fail == 0
            ? $"All {all.Count} contrast checks pass (WCAG: text 4.5:1, UI 3:1)."
            : $"{fail} of {all.Count} contrast checks fail: " + string.Join(
                ", ",
                all.Where(c => !c.Passes).Take(3).Select(c => $"{c.Description} {c.Ratio:F1}:1")) + (fail > 3 ? "…" : "");
        _auditText.ForeColor = fail == 0 ? Color.Empty : Theme.Danger;
        _fixAll.Enabled = fail > 0;
    }

    private void Nudge(int dir)
    {
        if (_list.Selected is not { } s)
        {
            return;
        }

        var c = s.Get(_theme);
        if (c.IsEmpty)
        {
            return;
        }

        var (l, a, b) = ThemeContrast.ToOklab(c);
        var n = Color.FromArgb(c.A, ThemeContrast.FromOklab(Math.Clamp(l + dir * 0.04, 0, 1), a, b));
        Edit(t => s.Set(t, n));
    }

    private void FixSelected()
    {
        if (_list.Selected is not { } s)
        {
            return;
        }

        Edit(t =>
        {
            foreach (var c in ThemeContrast.AuditSlot(t, s.Key).Where(c => !c.Passes))
            {
                // move the selected color itself, whichever side of the pair it is on
                bool isFg = c.ForegroundKey == s.Key;
                var mine = isFg ? c.Foreground : c.Background;
                var other = isFg ? c.Background : c.Foreground;
                s.Set(t, Color.FromArgb(mine.A, ThemeContrast.FixForeground(mine, other, c.Required)));
            }
        });
    }

    private void BuildToolbar()
    {
        XButton B(string text, EventHandler click, ButtonStyle style = ButtonStyle.Subtle)
        {
            var b = new XButton
            {
                Text = text,
                Style = style,
                AutoSize = false,
                Margin = new Padding(0, 0, 4, 0)
            };
            b.Click += click;
            return b;
        }

        RefreshBaseCombo();
        _baseCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_loading || _baseCombo.SelectedItem is not XTheme t)
            {
                return;
            }

            LoadTheme(t, t.Name + " (custom)");
            BeginInvoke(() =>
            {
                _loading = true;
                try
                {
                    _baseCombo.SelectedIndex = 0;
                }
                finally
                {
                    _loading = false;
                }
            });
        };
        _name.TextChanged += (_, _) =>
        {
            if (!_loading && _name.Text.Trim().Length > 0 && _name.Text != _theme.Name)
            {
                Edit(t => t.Name = _name.Text.Trim());
            }
        };
        _dark.CheckedChanged += (_, _) =>
        {
            if (!_loading && _dark.Checked != _theme.IsDark)
            {
                Edit(t => t.IsDark = _dark.Checked);
            }
        };
        _undoBtn.Click += (_, _) => Undo();
        _redoBtn.Click += (_, _) => Redo();
        _tryBtn.Click += (_, _) =>
        {
            if (_trying)
            {
                StopTrying();
            }
            else
            {
                StartTrying();
            }
        };
        _toolbar.Controls.AddRange(
        [
            _baseCombo, _name, _dark,
            B("New from colors…", (_, _) => ShowGeneratorDialog()),
            B("Open…", (_, _) => OpenFile()),
            B("Save…", (_, _) => SaveFile()),
            B("Copy C#", (_, _) => { Clipboard.SetText(ExportCSharp()); }),
            _undoBtn, _redoBtn, _tryBtn,
            B("Register", (_, _) => RegisterTheme()),
        ]);
    }

    private void RefreshBaseCombo()
    {
        _loading = true;
        try
        {
            _baseCombo.Items.Clear();
            _baseCombo.Items.Add("Start from a theme…");
            foreach (var t in ThemeManager.Themes)
            {
                _baseCombo.Items.Add(t);
            }

            _baseCombo.SelectedIndex = 0;
        }
        finally
        {
            _loading = false;
        }
    }

    private void StartTrying()
    {
        if (!_allowTry || _trying)
        {
            return;
        }

        _themeBeforeTry = ThemeManager.Current;
        _trying = true;
        _tryBtn.Text = "Stop trying";
        ThemeManager.Current = ThemeSlots.DeepClone(_theme);
    }

    /// <summary>
    /// Restores the application theme that was active before "Try in app".
    /// </summary>
    public void StopTrying()
    {
        if (!_trying)
        {
            return;
        }

        _trying = false;
        _tryBtn.Text = "Try in app";
        if (_themeBeforeTry != null)
        {
            ThemeManager.Current = _themeBeforeTry;
        }

        _themeBeforeTry = null;
    }

    private void OpenFile()
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "XUI theme (*.json)|*.json|All files|*.*",
            Title = "Open theme"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ImportJson(File.ReadAllText(dlg.FileName));
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
        {
            XMessageBox.Show(FindForm(), ex.Message, "Open theme", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveFile()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "XUI theme (*.json)|*.json",
            FileName = _theme.Name + ".json",
            Title = "Save theme"
        };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
        {
            return;
        }

        try
        {
            XThemeJson.Save(_theme, dlg.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            XMessageBox.Show(FindForm(), ex.Message, "Save theme", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Opens "New theme from colors"; on Create the generated theme replaces the edited one (undoable).
    /// </summary>
    public void ShowGeneratorDialog()
    {
        using var dlg = new ThemeGeneratorDialog(_theme);
        if (dlg.ShowDialog(FindForm()) == DialogResult.OK && dlg.Result is { } t)
        {
            Load(t, t, record: true);
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        _left.Width = Math.Max(S(300), Math.Min(S(420), Width * 2 / 5));
        _details.Height = S(108);
        _slotTitle.Font = new Font(Font, FontStyle.Bold);
        _auditBar.Height = S(44);
        _baseCombo.Width = S(180);
        _name.Width = S(160);
        foreach (Control c in _toolbar.Controls)
        {
            if (c is XButton b)
            {
                b.Height = S(32);
                b.Width = TextRenderer.MeasureText(b.Text, Font).Width + S(16);
                b.Margin = new Padding(0, 0, S(2), 0);
            }
        }

        _baseCombo.Margin = _name.Margin = new Padding(0, S(2), S(6), 0);
        _name.Height = S(32);
        _dark.Margin = new Padding(0, S(8), S(10), 0);
        base.OnLayout(e);
        LayoutDetails();
        LayoutAudit();
    }

    /// <summary>
    /// A strip under the preview. Left: the color's name and description on one line, then the picker with Lighter /
    /// Darker / Reset / Fix. Right: its contrast pairs (below the controls when the strip is narrow).
    /// </summary>
    private void LayoutDetails()
    {
        int w = _details.Width;
        int y = S(8);
        int titleW = TextRenderer.MeasureText(_slotTitle.Text, _slotTitle.Font).Width + S(8);
        _slotTitle.SetBounds(0, y, Math.Min(titleW, w), Font.Height + S(6));
        _slotDesc.SetBounds(Math.Min(titleW, w), y, Math.Max(0, w - titleW), Font.Height + S(6));
        y += Font.Height + S(14);
        _picker.SetBounds(0, y, S(170), S(32));
        int bx = S(176);
        foreach (var b in new XButton[] { _lighter, _darker, _reset, _fixSlot })
        {
            int bw = TextRenderer.MeasureText(b.Text, Font).Width + S(b == _fixSlot ? 24 : 16);
            b.SetBounds(bx, y, bw, S(32));
            bx += bw + S(4);
        }

        int px = bx + S(12);
        if (w - px >= S(240))
        {
            _pairs.SetBounds(px, y - S(6), w - px, _details.Height - y);
        }
        else
        {
            _pairs.SetBounds(0, y + S(36), w, Math.Max(0, _details.Height - y - S(36)));
        }
    }

    private void LayoutAudit()
    {
        int bw = TextRenderer.MeasureText(_fixAll.Text, Font).Width + S(32);
        _fixAll.SetBounds(_auditBar.Width - bw, S(6), bw, S(32));
        _auditText.SetBounds(0, S(6), Math.Max(0, _auditBar.Width - bw - S(10)), S(32));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z) && !(ActiveChildIsText()))
        {
            Undo();
            return true;
        }

        if (keyData is (Keys.Control | Keys.Y) or (Keys.Control | Keys.Shift | Keys.Z) && !ActiveChildIsText())
        {
            Redo();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private bool ActiveChildIsText()
    {
        var f = FindForm()?.ActiveControl;
        while (f is ContainerControl cc && cc.ActiveControl != null)
        {
            f = cc.ActiveControl;
        }

        return f is TextBoxBase;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        using var b = new SolidBrush(Theme.Window);
        e.Graphics.FillRectangle(b, ClientRectangle);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopTrying();
        }

        base.Dispose(disposing);
    }

    #endregion
}
