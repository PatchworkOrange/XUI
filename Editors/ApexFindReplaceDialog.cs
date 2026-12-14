using System.ComponentModel;
using XUI.Controls;
using XUI.Forms;

namespace XUI.Editors;

/// <summary>
/// Themed, modeless Find and Replace window for text boxes, rich text boxes, <see cref="XTextBox"/> and
/// <see cref="XRichTextEditor"/> (or anything implementing <see cref="ITextSearchTarget"/>): match case, whole word,
/// regular expressions (with $1 in replacements), search up, wrap, a "3 of 12" count and Replace All.
/// </summary>
[ToolboxItem(false)]
public sealed partial class XFindReplaceDialog : XForm
{
    private static readonly Dictionary<Form, XFindReplaceDialog> s_open = [];
    private ITextSearchTarget _target = null!;
    private bool _replaceMode;

    // Designed (Replace mode) positions; Find-only mode moves rows up from these.
    private readonly Dictionary<Control, Point> _designed = [];

    public XFindReplaceDialog()
    {
        InitializeComponent();
        foreach (Control c in _content.Controls)
        {
            _designed[c] = c.Location;
        }
    }

    public XFindReplaceDialog(ITextSearchTarget target, bool replace)
        : this()
    {
        _target = target;
        Font = target.Control.FindForm()?.Font ?? Font;
        var last = TextSearch.Last;
        _case.Checked = last.MatchCase;
        _word.Checked = last.WholeWord;
        _regex.Checked = last.UseRegex;
        _up.Checked = last.SearchUp;
        _wrap.Checked = last.Wrap;
        _replace.Text = last.Replace;

        // seed with the selected word (single line), else the last search
        var sel = SelectedText();
        _find.Text = sel.Length is > 0 and < 120 && !sel.Contains('\n') && !sel.Contains('\r') ? sel : last.Find;
        ReplaceMode = replace;
    }

    private void NextButton_Click(object? sender, EventArgs e)
    {
        FindNext();
    }

    private void ReplaceOneButton_Click(object? sender, EventArgs e)
    {
        ReplaceOne();
    }

    private void ReplaceAllButton_Click(object? sender, EventArgs e)
    {
        ReplaceAll();
    }

    private void ToggleButton_Click(object? sender, EventArgs e)
    {
        ReplaceMode = !ReplaceMode;
    }

    private void CloseButton_Click(object? sender, EventArgs e)
    {
        Close();
    }

    private void Option_Changed(object? sender, EventArgs e)
    {
        if (_target != null)
        {
            UpdateCount();
        }
    }

    /// <summary>
    /// Replace row and buttons shown (else just Find).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ReplaceMode
    {
        get => _replaceMode;
        set
        {
            _replaceMode = value;
            Text = value ? "Find and Replace" : "Find";
            LayoutContent();
        }
    }

    /// <summary>
    /// The text being searched (switch it while the window stays open).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ITextSearchTarget Target
    {
        get => _target;
        set
        {
            _target = value;
            UpdateCount();
        }
    }

    /// <summary>
    /// The current settings (the dialog copies them into <see cref="TextSearch.Last"/> on each search).
    /// </summary>
    public TextSearchOptions Options => new()
    {
        Find = _find.Text,
        Replace = _replace.Text,
        MatchCase = _case.Checked,
        WholeWord = _word.Checked,
        UseRegex = _regex.Checked,
        SearchUp = _up.Checked,
        Wrap = _wrap.Checked,
    };

    private int L(int v) => LogicalToDeviceUnits(v);

    private string SelectedText()
    {
        int s = _target.SelectionStart;
        int n = _target.SelectionLength;
        var text = _target.SearchText;
        return n > 0 && s + n <= text.Length ? text.Substring(s, n) : "";
    }

    /// <summary>
    /// Shows or hides the Replace row and buttons. The designer holds the Replace layout; Find-only moves the
    /// option rows up by the Replace row and the lower buttons up into the hidden buttons' places.
    /// </summary>
    private void LayoutContent()
    {
        int shift = _replaceMode ? 0 : _designed[_replace].Y - _designed[_find].Y;
        _replace.Visible = _replaceMode;
        _replaceOne.Visible = _replaceMode;
        _replaceAll.Visible = _replaceMode;
        foreach (var c in new Control[] { _case, _word, _regex, _up, _wrap, _status })
        {
            c.Location = new Point(_designed[c].X, _designed[c].Y - shift);
        }

        _toggle.Location = _replaceMode ? _designed[_toggle] : _designed[_replaceOne];
        _close.Location = _replaceMode ? _designed[_close] : _designed[_replaceAll];
        _toggle.Text = _replaceMode ? "Find only" : "Replace…";
        int height = Math.Max(_status.Bottom + L(14), _close.Bottom + L(16));
        SetDialogContentSize(new Size(_designed[_next].X + _next.Width + L(16), height));
    }

    private void Remember()
    {
        var o = Options;
        var l = TextSearch.Last;
        l.Find = o.Find;
        l.Replace = o.Replace;
        l.MatchCase = o.MatchCase;
        l.WholeWord = o.WholeWord;
        l.UseRegex = o.UseRegex;
        l.SearchUp = o.SearchUp;
        l.Wrap = o.Wrap;
    }

    private void UpdateCount()
    {
        var o = Options;
        if (o.Find.Length == 0)
        {
            _status.Text = "";
            return;
        }

        if (o.ToRegex() == null)
        {
            _status.Text = "Invalid regular expression";
            return;
        }

        var all = TextSearch.Matches(_target.SearchText, o);
        int s = _target.SelectionStart;
        int at = all.FindIndex(m => m.Index == s && m.Length == _target.SelectionLength);
        _status.Text = all.Count == 0
            ? $"No matches for \"{o.Find}\""
            : at >= 0 ? $"Match {at + 1} of {all.Count}" : $"{all.Count} match{(all.Count == 1 ? "" : "es")}";
    }

    /// <summary>
    /// Finds the next match (as the Find Next button does).
    /// </summary>
    public bool FindNext()
    {
        Remember();
        bool ok = TextSearch.FindNext(_target, Options);
        if (!ok)
        {
            _status.Text = $"Can't find \"{_find.Text}\"";
            System.Media.SystemSounds.Beep.Play();
        }
        else
        {
            UpdateCount();
        }

        return ok;
    }

    public void ReplaceOne()
    {
        Remember();
        if (_target.ReadOnly)
        {
            _status.Text = "The text is read-only";
            return;
        }

        if (!TextSearch.Replace(_target, Options))
        {
            _status.Text = $"No more matches for \"{_find.Text}\"";
        }
        else
        {
            UpdateCount();
        }
    }

    public int ReplaceAll()
    {
        Remember();
        int n = TextSearch.ReplaceAll(_target, Options);
        _status.Text = n == 0 ? $"Can't find \"{_find.Text}\"" : $"Replaced {n} occurrence{(n == 1 ? "" : "s")}";
        return n;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _find.Focus();
        UpdateCount();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.F3)
        {
            _up.Checked = e.Shift;
            FindNext();
            e.Handled = true;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        foreach (var k in s_open.Where(p => p.Value == this).Select(p => p.Key).ToList())
        {
            s_open.Remove(k);
        }

        if (_target.Control is { IsDisposed: false } c)
        {
            c.Focus();
        }

        base.OnFormClosed(e);
    }

    /// <summary>
    /// Opens (or brings back) the Find / Replace window for a text control, near its top-right corner. One window per
    /// form; it follows whichever control it was last opened for.
    /// </summary>
    public static XFindReplaceDialog? ShowFor(Control control, bool replace)
    {
        if (TextSearch.For(control) is not { } target)
        {
            return null;
        }

        var form = control.FindForm();
        if (form != null && s_open.TryGetValue(form, out var open) && !open.IsDisposed)
        {
            open.Target = target;
            open.ReplaceMode = replace || open.ReplaceMode && replace;
            var sel = open.SelectedText();
            if (sel.Length is > 0 and < 120 && !sel.Contains('\r') && !sel.Contains('\n'))
            {
                open._find.Text = sel;
            }

            open.Activate();
            open._find.Focus();
            return open;
        }

        var dlg = new XFindReplaceDialog(target, replace);
        var anchor = control.PointToScreen(new Point(control.Width, 0));
        dlg.Location = new Point(Math.Max(0, anchor.X - dlg.Width - dlg.LogicalToDeviceUnits(16)), anchor.Y + dlg.LogicalToDeviceUnits(40));
        if (form != null)
        {
            s_open[form] = dlg;
            dlg.Show(form);
        }
        else
        {
            dlg.Show();
        }

        return dlg;
    }
}
