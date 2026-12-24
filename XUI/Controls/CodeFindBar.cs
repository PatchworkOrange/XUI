namespace XUI.Controls;

/// <summary>
/// Inline find / replace / go-to bar shown at the top-right of the editor.
/// </summary>
internal sealed class CodeFindBar : XPanel
{
    private readonly XCodeEditor _editor;

    private readonly XTextBox _find = new()
    {
        PlaceholderText = "Find",
        Width = 220,
        Height = 30
    };

    private readonly XTextBox _replace = new()
    {
        PlaceholderText = "Replace",
        Width = 220,
        Height = 30
    };

    private readonly XButton _case = Toggle("Aa", "Match case");
    private readonly XButton _word = Toggle("ab", "Whole word");
    private readonly XButton _regex = Toggle(".*", "Regular expression");
    private readonly XButton _prev = Small("↑", "Previous (Shift+F3)");
    private readonly XButton _next = Small("↓", "Next (F3)");
    private readonly XButton _close = Small("✕", "Close (Esc)");
    private readonly XButton _replaceOne = Small("Replace", "Replace next");
    private readonly XButton _replaceAll = Small("All", "Replace all");

    private readonly XLabel _count = new()
    {
        AutoSize = false,
        Width = 74,
        Height = 30,
        TextAlign = ContentAlignment.MiddleLeft,
        Style = LabelStyle.Caption
    };

    private readonly XToolTip _tips = new();
    private CodeFindBarMode _mode;

    public CodeFindBar(XCodeEditor editor)
    {
        _editor = editor;
        CornerRadius = 6;
        Padding = new Padding(6);
        Controls.AddRange([_find, _case, _word, _regex, _count, _prev, _next, _close, _replace, _replaceOne, _replaceAll]);
        foreach (var b in new[] { _case, _word, _regex, _prev, _next, _close, _replaceOne, _replaceAll })
        {
            _tips.SetToolTip(b, (string)b.Tag!);
        }

        _find.TextChanged += (_, _) => Apply();
        foreach (var b in new[] { _case, _word, _regex })
        {
            b.CheckedChanged += (_, _) => Apply();
        }

        _next.Click += (_, _) => _editor.FindNext(true);
        _prev.Click += (_, _) => _editor.FindNext(false);
        _close.Click += (_, _) => _editor.CloseFind();
        _replaceOne.Click += (_, _) =>
        {
            _editor.ReplaceNext(_replace.Text);
            RefreshCount();
        };
        _replaceAll.Click += (_, _) =>
        {
            int n = _editor.ReplaceAll(_replace.Text);
            _count.Text = $"{n} replaced";
        };
        _find.KeyDown += OnFindKey;
        _replace.KeyDown += OnFindKey;
    }

    public string Query => _find.Text;

    private static XButton Toggle(string text, string tip) => new()
    {
        Text = text,
        IsToggle = true,
        Style = ButtonStyle.Subtle,
        Size = new Size(30, 30),
        Tag = tip,
        BorderWidth = 0
    };

    private static XButton Small(string text, string tip) => new()
    {
        Text = text,
        Style = ButtonStyle.Subtle,
        Size = new Size(text.Length > 2 ? 64 : 30, 30),
        Tag = tip,
        BorderWidth = 0
    };

    public void Open(CodeFindBarMode mode, string seed)
    {
        _mode = mode;
        _find.PlaceholderText = mode == CodeFindBarMode.GoTo ? $"Go to line (1-{_editor.LineCount})" : "Find";
        bool find = mode != CodeFindBarMode.GoTo;
        _case.Visible = _word.Visible = _regex.Visible = _count.Visible = _prev.Visible = _next.Visible = find;
        _replace.Visible = _replaceOne.Visible = _replaceAll.Visible = mode == CodeFindBarMode.Replace;
        if (!string.IsNullOrEmpty(seed))
        {
            _find.Text = seed;
        }

        LayoutChildren();
        Visible = true;
        BringToFront();
        _find.Focus();
        _find.SelectAll();
        Apply();
    }

    private int Sc(int v) => (int)Math.Round(v * DeviceDpi / 96f);

    public override Size GetPreferredSize(Size proposedSize)
    {
        int w = Sc(6) + Sc(220) + Sc(4) + (_mode == CodeFindBarMode.GoTo ? Sc(30) : Sc(30) * 3 + Sc(74) + Sc(30) * 3) + Sc(10);
        int h = Sc(6) + Sc(30) + (_mode == CodeFindBarMode.Replace ? Sc(34) : 0) + Sc(6);
        return new Size(w, h);
    }

    private void LayoutChildren()
    {
        int x = Sc(6);
        int y = Sc(6);
        int h = Sc(30);
        _find.SetBounds(x, y, Sc(220), h);
        x += Sc(224);
        if (_mode != CodeFindBarMode.GoTo)
        {
            foreach (var c in new Control[] { _case, _word, _regex })
            {
                c.SetBounds(x, y, Sc(30), h);
                x += Sc(30);
            }

            _count.SetBounds(x + Sc(4), y, Sc(70), h);
            x += Sc(74);
            _prev.SetBounds(x, y, Sc(30), h);
            x += Sc(30);
            _next.SetBounds(x, y, Sc(30), h);
            x += Sc(30);
        }

        _close.SetBounds(x, y, Sc(30), h);
        if (_mode == CodeFindBarMode.Replace)
        {
            y += Sc(34);
            _replace.SetBounds(Sc(6), y, Sc(220), h);
            _replaceOne.SetBounds(Sc(230), y, Sc(64), h);
            _replaceAll.SetBounds(Sc(296), y, Sc(64), h);
        }
    }

    private void Apply()
    {
        if (_mode == CodeFindBarMode.GoTo)
        {
            _count.Text = "";
            return;
        }

        _editor.SetSearch(_find.Text, _case.Checked, _word.Checked, _regex.Checked);
        RefreshCount();
    }

    public void RefreshCount()
    {
        if (!Visible || _mode == CodeFindBarMode.GoTo)
        {
            return;
        }

        if (string.IsNullOrEmpty(_find.Text))
        {
            _count.Text = "";
            return;
        }

        int n = _editor.CountMatches();
        _count.Text = n == 0 ? "No results" : $"{n:N0} found";
    }

    private void OnFindKey(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Enter when _mode == CodeFindBarMode.GoTo:
                if (int.TryParse(_find.Text, out int line))
                {
                    _editor.GoToLine(line);
                    _editor.CloseFind();
                }

                break;
            case Keys.Enter when sender == _replace:
                _editor.ReplaceNext(_replace.Text);
                RefreshCount();
                break;
            case Keys.Enter:
                _editor.FindNext(!e.Shift);
                break;
            case Keys.F3:
                _editor.FindNext(!e.Shift);
                break;
            case Keys.Escape:
                _editor.CloseFind();
                break;
            default:
                return;
        }

        e.Handled = e.SuppressKeyPress = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tips.Dispose();
        }

        base.Dispose(disposing);
    }
}
